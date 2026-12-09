using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private readonly struct PixelCell
        {
            internal readonly RectInt Frame;
            internal readonly Color Sample;
            internal readonly float Detail;
            internal readonly int Load;

            internal PixelCell(RectInt frame, Color sample, float detail, int load)
            {
                Frame = frame;
                Sample = sample;
                Detail = detail;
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

        private static PixelCell[] BuildPixelLayout(Color[] samples, List<int> silhouette,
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
                cells.Add(SamplePixelCell(frame, samples, inside, load));
                for (int y = frame.yMin; y < frame.yMax; y++)
                    Array.Fill(owners, load, y * ArtSize + frame.xMin, frame.width);
            }
            return cells.ToArray();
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
                            if (coverage * 2 < size * size) continue;
                            grid.Filled[i] = true;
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

        private static PixelCell SamplePixelCell(RectInt frame, Color[] samples, bool[] inside, int load)
        {
            Color sum = Color.clear;
            int count = 0, dark = 0, light = 0;
            for (int y = frame.yMin; y < frame.yMax; y++)
                for (int x = frame.xMin; x < frame.xMax; x++)
                {
                    int index = y * ArtSize + x;
                    if (!inside[index]) continue;
                    Color source = samples[index];
                    sum += source;
                    count++;
                    if (source.maxColorComponent < .17f) dark++;
                    if (Mathf.Min(source.r, Mathf.Min(source.g, source.b)) > .74f) light++;
                }
            Color sample = count == 0 ? new Color(.48f, .48f, .48f) : sum / count;
            float detail = count == 0 ? 0 : Mathf.Clamp(3f * (light - dark) / count, -1, 1);
            return new PixelCell(frame, sample, detail, load);
        }
    }
}
