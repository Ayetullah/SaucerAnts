using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private readonly struct PixelCell
        {
            internal readonly RectInt Frame;
            internal readonly int Load;

            internal PixelCell(RectInt frame, int load)
            {
                Frame = frame;
                Load = load;
            }
        }

        private sealed class PixelGrid
        {
            internal readonly int Size, Left, Bottom, Width, Height;
            internal readonly bool[] Filled;

            internal PixelGrid(int size, int left, int bottom)
            {
                const int margin = 2;
                Size = size;
                Left = left;
                Bottom = bottom;
                Width = (ArtSize - margin - left) / size;
                Height = (ArtSize - margin - bottom) / size;
                Filled = new bool[Width * Height];
            }

            internal RectInt Frame(int cell) => new(Left + cell % Width * Size,
                Bottom + cell / Width * Size, Size, Size);

            internal int Neighbor(int cell, int direction)
            {
                int x = cell % Width;
                return direction switch
                {
                    0 => x > 0 ? cell - 1 : -1,
                    1 => x < Width - 1 ? cell + 1 : -1,
                    2 => cell >= Width ? cell - Width : -1,
                    _ => cell < Filled.Length - Width ? cell + Width : -1
                };
            }
        }

        private static PixelCell[] BuildPixelLayout(List<int> silhouette,
            AntPassageLevels.Definition definition, AntPassageLevels.Outline _, out int[] owners)
        {
            var inside = new bool[PixelCount];
            foreach (int index in silhouette) inside[index] = true;
            PixelGrid grid = FitDensePixelGrid(inside, silhouette.Count, definition.TotalGrains);
            int[] loads = PartitionPixelLoads(grid, definition);
            var cells = new List<PixelCell>(silhouette.Count / (grid.Size * grid.Size));
            owners = new int[PixelCount];
            Array.Fill(owners, -1);
            for (int cell = 0; cell < loads.Length; cell++)
            {
                int load = loads[cell];
                if (load < 0) continue;
                RectInt frame = grid.Frame(cell);
                cells.Add(new PixelCell(frame, load));
                for (int y = frame.yMin; y < frame.yMax; y++)
                    Array.Fill(owners, load, y * ArtSize + frame.xMin, frame.width);
            }
            return cells.ToArray();
        }

        private static PixelCell[] BuildFlagPixelLayout(AntPassageLevels.Definition definition, out int[] owners)
        {
            if (definition.Theme == AntPassageLevels.FigureTheme.UnitedStates)
                return BuildUsFlagPixelLayout(definition, out owners);

            const int pitch = 4;
            bool horizontal = definition.Theme == AntPassageLevels.FigureTheme.Germany;
            int columns = horizontal ? 25 : 30;
            const int rows = 15;
            int left = (ArtSize - columns * pitch) / 2, bottom = (ArtSize - rows * pitch) / 2;
            int bandWidth = horizontal ? rows / 3 : columns / 3;
            int run = horizontal ? columns : rows;
            int tilesPerBand = bandWidth * run;
            var cells = new PixelCell[columns * rows];
            owners = new int[PixelCount];
            Array.Fill(owners, -1);
            int written = 0;
            for (int color = 0; color < 3; color++)
            {
                int count = definition.ColorCapacity[color];
                int start = definition.ColorOffsets[color];
                if (count < 1 || count > tilesPerBand)
                    throw new InvalidOperationException("The flag band cannot fit the ants assigned to it.");
                for (int tile = 0; tile < tilesPerBand; tile++)
                {
                    int lane = tile / run;
                    int along = tile % run;
                    if (lane % 2 != 0) along = run - 1 - along;
                    int band = color * bandWidth + lane;
                    int x = horizontal ? along : band;
                    int y = horizontal ? rows - 1 - band : along;
                    int load = start + tile * count / tilesPerBand;
                    AddFlagCell(cells, ref written, owners, left + x * pitch, bottom + y * pitch, pitch, load);
                }
            }
            return cells;
        }

        private const int UsFlagPitch = 2, UsFlagColumns = 49, UsFlagRows = 26;
        private const int UsCantonColumns = 20, UsCantonRows = 14;
        private const int UsFlagLeft = (ArtSize - UsFlagColumns * UsFlagPitch) / 2;
        private const int UsFlagBottom = (ArtSize - UsFlagRows * UsFlagPitch) / 2;

        private static PixelCell[] BuildUsFlagPixelLayout(AntPassageLevels.Definition definition, out int[] owners)
        {
            var cells = new PixelCell[UsFlagColumns * UsFlagRows];
            owners = new int[PixelCount];
            Array.Fill(owners, -1);
            int written = 0;
            for (int stripe = 0; stripe < 13; stripe++)
            {
                int color = stripe % 2;
                int stripeCount = 7 - color;
                int loads = definition.ColorCapacity[color];
                if (loads < stripeCount) throw new InvalidOperationException("Each flag stripe must have a load.");
                int start = definition.ColorOffsets[color] + stripe / 2 * loads / stripeCount;
                int end = definition.ColorOffsets[color] + (stripe / 2 + 1) * loads / stripeCount;
                int left = stripe < UsCantonRows / 2 ? UsCantonColumns : 0;
                int width = UsFlagColumns - left;
                for (int tile = 0; tile < width * 2; tile++)
                {
                    int row = tile / width, along = tile % width;
                    int x = left + (row == 0 ? along : width - 1 - along);
                    int y = UsFlagRows - 1 - (stripe * 2 + row);
                    int load = start + tile * (end - start) / (width * 2);
                    AddFlagCell(cells, ref written, owners, UsFlagLeft + x * UsFlagPitch,
                        UsFlagBottom + y * UsFlagPitch, UsFlagPitch, load);
                }
            }

            // Stars are details on the blue tiles, so every load remains contiguous.
            int cantonTiles = UsCantonColumns * UsCantonRows;
            for (int tile = 0; tile < cantonTiles; tile++)
            {
                int row = tile / UsCantonColumns, along = tile % UsCantonColumns;
                int x = row % 2 == 0 ? along : UsCantonColumns - 1 - along;
                int y = UsFlagRows - 1 - row;
                int load = definition.ColorOffsets[2] + tile * definition.ColorCapacity[2] / cantonTiles;
                AddFlagCell(cells, ref written, owners, UsFlagLeft + x * UsFlagPitch,
                    UsFlagBottom + y * UsFlagPitch, UsFlagPitch, load);
            }
            return cells;
        }

        private static void AddFlagCell(PixelCell[] cells, ref int written, int[] owners,
            int x, int y, int pitch, int load)
        {
            cells[written++] = new PixelCell(new RectInt(x, y, pitch, pitch), load);
            for (int py = y; py < y + pitch; py++) Array.Fill(owners, load, py * ArtSize + x, pitch);
        }

        private static bool IsUsFlagStar(int px, int py)
        {
            float x = (px + .5f) / PictureScale - UsFlagLeft;
            float y = UsFlagRows * UsFlagPitch - ((py + .5f) / PictureScale - UsFlagBottom);
            const float width = UsCantonColumns * UsFlagPitch, height = UsCantonRows * UsFlagPitch;
            if (x < 0 || x >= width || y < 0 || y >= height) return false;
            float row = y * 9 / height;
            float column = x * 6 / width + ((int)row % 2 == 0 ? 0 : .5f);
            if (column >= 6 || ((int)row % 2 != 0 && column < 1)) return false;
            return Mathf.Abs(Mathf.Repeat(row, 1) - .5f) + Mathf.Abs(Mathf.Repeat(column, 1) - .5f) < .33f;
        }

        private static PixelGrid FitDensePixelGrid(bool[] inside, int silhouetteSize, int minimumTiles)
        {
            // A four-pixel pitch preserves the ears, tail and facial features at board scale.
            // Narrow silhouettes can use a finer pitch so there is still a square for every ant.
            PixelGrid best = null;
            for (int size = 4; size >= 2; size--)
            {
                float bestScore = float.NegativeInfinity;
                for (int bottom = 2; bottom < size + 2; bottom++)
                    for (int left = 2; left < size + 2; left++)
                    {
                        var grid = new PixelGrid(size, left, bottom);
                        int count = 0, overlap = 0;
                        for (int i = 0; i < grid.Filled.Length; i++)
                        {
                            RectInt frame = grid.Frame(i);
                            int coverage = 0;
                            for (int y = frame.yMin; y < frame.yMax; y++)
                                for (int x = frame.xMin; x < frame.xMax; x++)
                                    if (inside[y * ArtSize + x]) coverage++;
                            // Keep slender features in the playable layout. Use the denser core
                            // to score alignment, so a thin tail cannot shift the entire grid.
                            grid.Filled[i] = coverage >= 2;
                            if (coverage * 2 < size * size) continue;
                            count++;
                            overlap += coverage;
                        }
                        if (count < minimumTiles) continue;
                        float score = (float)overlap / (silhouetteSize + count * size * size - overlap);
                        if (score <= bestScore) continue;
                        best = grid;
                        bestScore = score;
                    }
                if (best != null) return best;
            }
            throw new InvalidOperationException("The animal silhouette cannot fit a pixel for every ant.");
        }

        private static int[] PartitionPixelLoads(PixelGrid grid, AntPassageLevels.Definition definition)
        {
            var loadOrder = new List<int>(definition.TotalGrains);
            foreach (char ink in definition.LayerOrder)
            {
                int color = AntColors.IndexOf(ink);
                int first = definition.ColorOffsets[color], last = first + definition.ColorCapacity[color];
                for (int load = first; load < last; load++) loadOrder.Add(load);
            }

            var loads = new int[grid.Filled.Length];
            Array.Fill(loads, -1);
            int[] depth = PixelGridDepth(grid);
            int[] component = PixelComponents(grid, out int componentCount);
            var started = new bool[componentCount];
            var pending = new List<int>();
            var queued = new bool[loads.Length];
            int left = 0;
            foreach (bool filled in grid.Filled)
                if (filled) left++;

            // Each new load starts at the part of the silhouette exposed by earlier loads.
            // Growing through direct neighbors keeps all the pixels a single ant takes connected.
            for (int order = 0; order < loadOrder.Count; order++)
            {
                bool[] exterior = PixelExterior(grid, loads);
                int seed = PickPixelSeed(grid, loads, exterior, depth, component, started);
                started[component[seed]] = true;
                int target = Mathf.Max(1, left / (loadOrder.Count - order));
                pending.Clear();
                Array.Clear(queued, 0, queued.Length);
                pending.Add(seed);
                queued[seed] = true;
                for (int used = 0; used < target && pending.Count > 0; used++)
                {
                    int next = TakeLocalPixel(pending, seed, grid.Width, depth);
                    loads[next] = loadOrder[order];
                    left--;
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int neighbor = grid.Neighbor(next, direction);
                        if (neighbor < 0 || queued[neighbor] || !grid.Filled[neighbor] || loads[neighbor] >= 0) continue;
                        queued[neighbor] = true;
                        pending.Add(neighbor);
                    }
                }
            }

            // Narrow features can leave short branches at the end of the peel. Extend a
            // neighboring load over each branch instead of dropping a visible pixel.
            pending.Clear();
            for (int cell = 0; cell < loads.Length; cell++)
                if (loads[cell] >= 0) pending.Add(cell);
            for (int i = 0; i < pending.Count; i++)
            {
                int cell = pending[i];
                if (loads[cell] < 0) continue;
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = grid.Neighbor(cell, direction);
                    if (next < 0 || !grid.Filled[next] || loads[next] >= 0) continue;
                    loads[next] = loads[cell];
                    pending.Add(next);
                }
            }
            return loads;
        }

        private static int PickPixelSeed(PixelGrid grid, int[] loads, bool[] exterior, int[] depth,
            int[] component, bool[] started)
        {
            int seed = -1, best = int.MaxValue;
            for (int cell = 0; cell < loads.Length; cell++)
            {
                if (!grid.Filled[cell] || loads[cell] >= 0 || !exterior[cell]) continue;
                int score = depth[cell] + (started[component[cell]] ? 4 * ArtSize : 0);
                if (score >= best) continue;
                seed = cell;
                best = score;
            }
            if (seed < 0) throw new InvalidOperationException("The next pixel load has no exterior route.");
            return seed;
        }

        private static int TakeLocalPixel(List<int> frontier, int seed, int width, int[] depth)
        {
            int best = 0, bestDistance = int.MaxValue;
            for (int i = 0; i < frontier.Count; i++)
            {
                int cell = frontier[i];
                int distance = Math.Abs(cell % width - seed % width) + Math.Abs(cell / width - seed / width);
                int score = depth[cell] * 3 + distance * 2;
                if (score >= bestDistance) continue;
                best = i;
                bestDistance = score;
            }
            int selected = frontier[best];
            frontier.RemoveAt(best);
            return selected;
        }

        private static int[] PixelComponents(PixelGrid grid, out int count)
        {
            var components = new int[grid.Filled.Length];
            Array.Fill(components, -1);
            var queue = new Queue<int>();
            count = 0;
            for (int cell = 0; cell < components.Length; cell++)
            {
                if (!grid.Filled[cell] || components[cell] >= 0) continue;
                components[cell] = count;
                queue.Enqueue(cell);
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int next = grid.Neighbor(current, direction);
                        if (next < 0 || !grid.Filled[next] || components[next] >= 0) continue;
                        components[next] = count;
                        queue.Enqueue(next);
                    }
                }
                count++;
            }
            return components;
        }

        private static bool[] PixelExterior(PixelGrid grid, int[] loads)
        {
            var outside = new bool[grid.Filled.Length];
            var seen = new bool[outside.Length];
            var queue = new Queue<int>();
            for (int cell = 0; cell < outside.Length; cell++)
            {
                int x = cell % grid.Width;
                if (x == 0 || x == grid.Width - 1 || cell < grid.Width || cell >= outside.Length - grid.Width)
                    Visit(cell);
            }
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = grid.Neighbor(current, direction);
                    if (next >= 0) Visit(next);
                }
            }
            return outside;

            void Visit(int cell)
            {
                if (seen[cell]) return;
                seen[cell] = true;
                if (grid.Filled[cell] && loads[cell] < 0) outside[cell] = true;
                else queue.Enqueue(cell);
            }
        }

        private static int[] PixelGridDepth(PixelGrid grid)
        {
            var loads = new int[grid.Filled.Length];
            Array.Fill(loads, -1);
            bool[] exterior = PixelExterior(grid, loads);
            var queue = new Queue<int>();
            var depth = new int[exterior.Length];
            for (int i = 0; i < depth.Length; i++)
            {
                if (!exterior[i]) continue;
                depth[i] = 1;
                queue.Enqueue(i);
            }
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = grid.Neighbor(current, direction);
                    if (next < 0 || !grid.Filled[next] || depth[next] > 0) continue;
                    depth[next] = depth[current] + 1;
                    queue.Enqueue(next);
                }
            }
            return depth;
        }

    }
}
