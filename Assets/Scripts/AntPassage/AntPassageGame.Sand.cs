using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private readonly struct PictureTile
        {
            internal readonly Vector2 Point;
            internal readonly Texture2D Art;
            internal readonly Rect Bounds;

            internal PictureTile(Vector2 point, Texture2D art, Rect bounds)
            {
                Point = point;
                Art = art;
                Bounds = bounds;
            }
        }

        private readonly struct PixelLoad
        {
            internal readonly Vector2 Point;
            internal readonly PictureTile[] Tiles;

            internal PixelLoad(PictureTile[] tiles)
            {
                Tiles = tiles;
                Vector2 center = Vector2.zero;
                foreach (PictureTile tile in tiles) center += tile.Point;
                Point = center / tiles.Length;
            }
        }

        private readonly struct PreviewRevealTile
        {
            internal readonly int Offset;
            internal readonly float FillAt;

            internal PreviewRevealTile(int offset, float fillAt)
            {
                Offset = offset;
                FillAt = fillAt;
            }
        }

        private sealed class PreviewReveal
        {
            internal readonly int TileSize, OutlineCount;
            internal readonly PreviewRevealTile[] Tiles;

            internal PreviewReveal(int tileSize, int outlineCount, PreviewRevealTile[] tiles)
            {
                TileSize = tileSize;
                OutlineCount = outlineCount;
                Tiles = tiles;
            }
        }

        private readonly struct SpecimenAtlas
        {
            internal readonly string Resource;
            internal readonly int Columns, Rows;
            internal int Count => Columns * Rows;

            internal SpecimenAtlas(string resource, int columns, int rows)
            {
                Resource = resource;
                Columns = columns;
                Rows = rows;
            }
        }

        private const int ArtSize = 128, PixelCount = ArtSize * ArtSize;
        private const int PictureResolution = ArtSize * 2;
        private const float SandDisplaySize = 168;
        private static readonly Vector2 SandCenter = new(195, 186 + BoardTopShift);
        private static readonly int[] Adjacent = { -1, 1, -ArtSize, ArtSize, -ArtSize - 1, -ArtSize + 1, ArtSize - 1, ArtSize + 1 };
        private static readonly SpecimenAtlas[] SpecimenAtlases =
        {
            new("sand-animals", 3, 1),
            new("garden-animals", 3, 3),
            new("insect-specimens", 3, 3),
            new("ground-specimens", 3, 3),
            new("field-specimens", 3, 3),
            new("pangolin", 1, 1)
        };
        private PixelLoad[][] animalGrains;
        private GrainLayers[] animalLayers;
        private Texture2D[] animalPreviews, mutedAnimalPreviews, specimenSources;
        private PreviewReveal[] animalPreviewReveals;
        private Texture2D activePicture, animalRevealTexture;
        private Color32[] activePicturePixels;
        private int activePictureLevel = -1;
        private int animalRevealLevel = -1, animalRevealOutline, animalRevealFilled;
        private float animalRevealProgress;
        private const float PreviewOutlineEnd = .20f;
        private ulong activePictureRemaining;
        private const float GrainRevealTime = .46f;
        private readonly float[] grainRevealedUntil = new float[TotalHealth];

        private void MarkRevealedGrains(ulong newlyExposed)
        {
            for (int grain = 0; grain < TotalHealth; grain++)
                if ((newlyExposed & (1UL << grain)) != 0)
                    grainRevealedUntil[grain] = animationTime + GrainRevealTime;
        }

        private void DrawAnimalTiles(ulong remaining, ulong previewTiles)
        {
            EnsureFigure(puzzle.Level);
            Texture(Centered(SandCenter, SandDisplaySize, SandDisplaySize), VisiblePicture(puzzle.Level, remaining));
            PixelLoad[] loads = animalGrains[puzzle.Level];
            for (int index = 0; index < loads.Length; index++)
            {
                ulong bit = 1UL << index;
                if ((remaining & bit) == 0) continue;
                float reveal = Mathf.Clamp01((grainRevealedUntil[index] - animationTime) / GrainRevealTime);
                float glint = Mathf.Min(1, (1 - reveal) * 11) * reveal * reveal;
                if ((previewTiles & bit) != 0) glint = Mathf.Max(glint, .78f + .17f * Mathf.Sin(animationTime * 8));
                if (glint <= 0) continue;
                Color highlight = WithAlpha(Hex(0xFFF2CB), glint);
                foreach (PictureTile tile in loads[index].Tiles)
                {
                    float size = SandDisplaySize * tile.Bounds.width;
                    Stroke(Centered(tile.Point, size - .6f, size - .6f), highlight, 1);
                }
            }
        }

        private Texture2D VisiblePicture(int level, ulong remaining)
        {
            ulong full = AntPassageLevels.Get(level).FullFigure;
            Texture2D preview = animalPreviews[level];
            if (remaining == full) return preview;
            if (activePicture == null) activePicture = MakePictureTexture();
            bool restart = (remaining & ~activePictureRemaining) != 0;
            if (activePictureLevel != level || restart)
            {
                activePictureLevel = level;
                activePictureRemaining = full;
                activePicturePixels = preview.GetPixels32();
            }

            ulong removed = activePictureRemaining & ~remaining;
            if (removed == 0) return activePicture;
            PixelLoad[] loads = animalGrains[level];
            for (int index = 0; index < loads.Length; index++)
            {
                if ((removed & (1UL << index)) == 0) continue;
                foreach (PictureTile tile in loads[index].Tiles)
                {
                    int x = Mathf.RoundToInt(tile.Bounds.x * PictureResolution);
                    int y = Mathf.RoundToInt((1 - tile.Bounds.yMax) * PictureResolution);
                    int size = Mathf.RoundToInt(tile.Bounds.width * PictureResolution);
                    for (int row = y; row < y + size; row++)
                        Array.Clear(activePicturePixels, row * PictureResolution + x, size);
                }
            }
            activePicture.SetPixels32(activePicturePixels);
            activePicture.Apply(false, false);
            activePictureRemaining = remaining;
            return activePicture;
        }

        private void DrawCarriedPixels(int loadIndex, Vector2 mouth, float progress, float alpha,
            float bottomClip = float.PositiveInfinity, float brightness = 1, float depthScale = 1)
        {
            if (alpha <= 0) return;
            PictureTile[] tiles = animalGrains[puzzle.Level][loadIndex].Tiles;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(tiles.Length));
            int rows = (tiles.Length + columns - 1) / columns;
            float width = SandDisplaySize * tiles[0].Bounds.width;
            float carryScale = Mathf.Min(.79f, 9.2f / (columns * width)) * depthScale;
            float spacing = width * carryScale * .78f;
            Color tint = GUI.color;
            GUI.color = new Color(brightness, brightness, brightness, alpha);
            for (int i = 0; i < tiles.Length; i++)
            {
                PictureTile tile = tiles[i];
                Vector2 offset = new((i % columns - (columns - 1) * .5f) * spacing,
                    (i / columns - (rows - 1) * .5f) * spacing);
                float delay = Mathf.Clamp01(Vector2.Distance(tile.Point, mouth) / (width * 4)) * .38f;
                float pull = Ease(Mathf.InverseLerp(delay, 1, progress));
                Vector2 point = Vector2.Lerp(tile.Point, mouth + offset, pull);
                point.y -= 4 * Mathf.Sin(pull * Mathf.PI);
                float size = width * Mathf.Lerp(1, carryScale, pull);
                Rect bounds = tile.Bounds;
                Rect uv = new(bounds.x, 1 - bounds.yMax, bounds.width, bounds.height);
                Rect frame = Centered(point, size, size);
                float visibleHeight = Mathf.Min(frame.height, bottomClip - frame.y);
                if (visibleHeight <= 0) continue;
                float hidden = 1 - visibleHeight / frame.height;
                uv.y += uv.height * hidden;
                uv.height *= 1 - hidden;
                frame.height = visibleHeight;
                GUI.DrawTextureWithTexCoords(frame, tile.Art, uv);
            }
            GUI.color = tint;
        }

        private void PrepareSandArt()
        {
            if (animalGrains != null) return;
            animalGrains = new PixelLoad[LevelCount][];
            animalLayers = new GrainLayers[LevelCount];
            animalPreviews = new Texture2D[LevelCount];
            mutedAnimalPreviews = new Texture2D[LevelCount];
            animalPreviewReveals = new PreviewReveal[LevelCount];
            specimenSources = new Texture2D[SpecimenAtlases.Length];
        }

        private void DrawMutedAnimalPreview(int level, Vector2 center, float size, float alpha)
        {
            if (alpha <= 0) return;
            EnsureFigure(level);
            Texture2D preview = mutedAnimalPreviews[level];
            if (preview == null)
            {
                Color32[] pixels = animalPreviews[level].GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    byte gray = (byte)((54 * pixel.r + 183 * pixel.g + 19 * pixel.b + 128) / 256);
                    pixels[i] = new Color32(gray, gray, gray, pixel.a);
                }
                preview = MakePictureTexture();
                preview.SetPixels32(pixels);
                preview.Apply(false, true);
                mutedAnimalPreviews[level] = preview;
            }
            Texture(Centered(center, size, size), preview, alpha);
        }

        private void DrawAnimalPreviewReveal(int level, Vector2 center, float size, float progress, float alpha = 1)
        {
            if (alpha <= 0 || progress <= 0) return;
            if (progress >= 1)
            {
                DrawAnimalPreview(level, center, size, alpha);
                return;
            }

            EnsureFigure(level);
            PreviewReveal reveal = animalPreviewReveals[level] ??= PlanAnimalPreviewReveal(animalGrains[level]);
            animalRevealTexture ??= MakePictureTexture();
            var pixels = animalRevealTexture.GetRawTextureData<Color32>();
            bool changed = animalRevealLevel != level || progress < animalRevealProgress;
            if (changed)
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = default;
                animalRevealOutline = animalRevealFilled = 0;
                animalRevealLevel = level;
            }
            animalRevealProgress = progress;

            int outline = Mathf.Min(reveal.OutlineCount, Mathf.FloorToInt(progress / PreviewOutlineEnd * reveal.OutlineCount));
            Color32 trace = new(171, 130, 75, 157);
            for (; animalRevealOutline < outline; animalRevealOutline++)
            {
                int offset = reveal.Tiles[animalRevealOutline].Offset;
                for (int y = 0; y < reveal.TileSize; y++)
                    for (int x = 0; x < reveal.TileSize; x++)
                        pixels[offset + y * PictureResolution + x] = trace;
                changed = true;
            }

            var art = animalPreviews[level].GetRawTextureData<Color32>();
            for (; animalRevealFilled < reveal.Tiles.Length && reveal.Tiles[animalRevealFilled].FillAt <= progress; animalRevealFilled++)
            {
                int offset = reveal.Tiles[animalRevealFilled].Offset;
                for (int y = 0; y < reveal.TileSize; y++)
                    for (int x = 0; x < reveal.TileSize; x++)
                    {
                        int pixel = offset + y * PictureResolution + x;
                        pixels[pixel] = art[pixel];
                    }
                changed = true;
            }

            if (changed) animalRevealTexture.Apply(false, false);
            Texture(Centered(center, size, size), animalRevealTexture, alpha);
        }

        private static PreviewReveal PlanAnimalPreviewReveal(PixelLoad[] loads)
        {
            Rect first = loads[0].Tiles[0].Bounds;
            int pitch = Mathf.RoundToInt(first.width * ArtSize);
            int left = Mathf.RoundToInt(first.xMin * ArtSize) % pitch;
            int bottom = Mathf.RoundToInt((1 - first.yMax) * ArtSize) % pitch;
            var grid = new PixelGrid(pitch, left, bottom);
            int count = 0;
            foreach (PixelLoad load in loads)
                foreach (PictureTile tile in load.Tiles)
                {
                    int x = (Mathf.RoundToInt(tile.Bounds.xMin * ArtSize) - left) / pitch;
                    int y = (Mathf.RoundToInt((1 - tile.Bounds.yMax) * ArtSize) - bottom) / pitch;
                    grid.Filled[y * grid.Width + x] = true;
                    count++;
                }

            // Use the same exterior-distance calculation as the playable figure.
            int[] depth = PixelGridDepth(grid);
            int maxDepth = 1, outlineCount = 0;
            foreach (int layer in depth)
            {
                maxDepth = Mathf.Max(maxDepth, layer);
                if (layer == 1) outlineCount++;
            }

            var tiles = new PreviewRevealTile[count];
            const int textureScale = PictureResolution / ArtSize;
            for (int cell = 0, tile = 0; cell < grid.Filled.Length; cell++)
            {
                if (!grid.Filled[cell]) continue;
                RectInt bounds = grid.Frame(cell);
                int offset = (bounds.y * PictureResolution + bounds.x) * textureScale;
                float stagger = (cell * 37 + cell / grid.Width * 13) % 101 / 100f;
                float fillAt = depth[cell] > 0
                    ? Mathf.Lerp(PreviewOutlineEnd, .99f, (depth[cell] - 1 + .9f * stagger) / maxDepth)
                    : .99f;
                tiles[tile++] = new PreviewRevealTile(offset, fillAt);
            }
            Array.Sort(tiles, (a, b) => a.FillAt.CompareTo(b.FillAt));
            return new PreviewReveal(pitch * textureScale, outlineCount, tiles);
        }

        private void EnsureFigure(int level)
        {
            PrepareSandArt();
            if (animalGrains[level] != null) return;
            var definition = AntPassageLevels.Get(level);
            Color[] samples = RenderAnimalModel(definition.Specimen, out Vector2[] eyes);
            List<int> silhouette = samples == null ? null : FindMainSilhouette(samples);
            if (silhouette == null || silhouette.Count < definition.TotalGrains)
            {
                samples = ReadSpecimenArt(definition.Specimen);
                silhouette = FindMainSilhouette(samples);
                eyes = null;
            }
            animalGrains[level] = BuildFigure(samples, silhouette, eyes, definition, AntPassageLevels.AnimalOutline(level),
                out animalLayers[level], out animalPreviews[level]);
        }

        private Color[] ReadSpecimenArt(int tile)
        {
            int index = 0;
            while (tile >= SpecimenAtlases[index].Count)
            {
                tile -= SpecimenAtlases[index].Count;
                index++;
            }
            SpecimenAtlas atlas = SpecimenAtlases[index];
            Texture2D source = specimenSources[index] ??= LoadInterfaceTexture(atlas.Resource, readable: true);
            return ReadFigure(source, tile, atlas.Columns, atlas.Rows);
        }

        private void ReleaseSandArt()
        {
            if (animalGrains == null) return;
            foreach (Texture2D preview in animalPreviews) Release(preview);
            foreach (Texture2D preview in mutedAnimalPreviews) Release(preview);
            foreach (Texture2D source in specimenSources) Release(source);
            Release(activePicture);
            Release(animalRevealTexture);
            activePicture = null;
            animalRevealTexture = null;
            animalRevealLevel = -1;
            activePicturePixels = null;
            activePictureLevel = -1;
            specimenSources = null;
            animalGrains = null;
            animalLayers = null;
            animalPreviews = null;
            mutedAnimalPreviews = null;
            animalPreviewReveals = null;
        }

        private static PixelLoad[] BuildFigure(Color[] samples, List<int> silhouette, Vector2[] eyes, AntPassageLevels.Definition definition,
            AntPassageLevels.Outline outline, out GrainLayers layers, out Texture2D preview)
        {
            PixelCell[] cells = BuildPixelLayout(samples, silhouette, definition, outline, out int[] owners);
            var byLoad = new List<PictureTile>[definition.TotalGrains];
            var ink = new Color[definition.TotalGrains];
            for (int color = 0; color < definition.ColorCapacity.Length; color++)
            {
                int offset = definition.ColorOffsets[color], count = definition.ColorCapacity[color];
                for (int index = offset; index < offset + count; index++)
                {
                    byLoad[index] = new List<PictureTile>();
                    ink[index] = MatchColors[color];
                }
            }

            bool[] eyeTiles = MarkEyeTiles(eyes, cells);
            var atlasPixels = new Color32[PictureResolution * PictureResolution];
            preview = MakePictureTexture();
            for (int i = 0; i < cells.Length; i++)
            {
                PixelCell cell = cells[i];
                PaintSquare(cell, ink[cell.Load], eyeTiles[i], atlasPixels);
                const float unit = 1f / ArtSize;
                RectInt frame = cell.Frame;
                Rect bounds = new(frame.x * unit, (ArtSize - frame.yMax) * unit, frame.width * unit, frame.height * unit);
                Vector2 center = SandCenter + (bounds.center - new Vector2(.5f, .5f)) * SandDisplaySize;
                byLoad[cell.Load].Add(new PictureTile(center, preview, bounds));
            }
            preview.SetPixels32(atlasPixels);
            preview.Apply(false, false);

            var figure = new PixelLoad[byLoad.Length];
            for (int i = 0; i < byLoad.Length; i++) figure[i] = new PixelLoad(byLoad[i].ToArray());
            layers = new GrainLayers(owners, ArtSize, definition);
            return figure;
        }

        private static Texture2D MakePictureTexture() => new(PictureResolution, PictureResolution, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        private static bool[] MarkEyeTiles(Vector2[] eyes, PixelCell[] cells)
        {
            var marks = new bool[cells.Length];
            if (eyes == null) return marks;
            foreach (Vector2 eye in eyes)
            {
                int closest = -1;
                float distance = float.PositiveInfinity;
                for (int i = 0; i < cells.Length; i++)
                {
                    float candidate = (cells[i].Frame.center - eye).sqrMagnitude;
                    if (candidate >= distance) continue;
                    distance = candidate;
                    closest = i;
                }
                if (closest >= 0 && distance <= cells[closest].Frame.width * cells[closest].Frame.width) marks[closest] = true;
            }
            return marks;
        }

        private static void PaintSquare(PixelCell cell, Color ink, bool eye, Color32[] atlasPixels)
        {
            float light = Mathf.Lerp(cell.Sample.grayscale, cell.Sample.maxColorComponent, .25f);
            float shade = Mathf.Clamp01(Mathf.Lerp(.20f, 1, Mathf.InverseLerp(.04f, .83f, light)) + cell.Detail * .15f);
            Color darkest = Color.Lerp(ink, Hex(0x241A23), .75f);
            Color face = Color.Lerp(darkest, ink, shade);
            float highlight = Mathf.InverseLerp(.68f, .98f, light);
            Color cream = Hex(0xFFF3D9);
            face = Color.Lerp(face, cream, .40f * highlight);
            if (eye) face = Color.Lerp(face, Hex(0x201B27), .9f);
            Color lightEdge = Color.Lerp(face, cream, .25f);
            Color darkEdge = Color.Lerp(face, darkest, .53f);
            int scale = PictureResolution / ArtSize;
            int size = cell.Frame.width * scale;
            int left = cell.Frame.x * scale, bottom = cell.Frame.y * scale;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color surface = face;
                    if (x == size - 1 || y == 0) surface = darkEdge;
                    else if (x == 0 || y == size - 1) surface = lightEdge;
                    else if (x == 1 && y == size - 2) surface = Color.Lerp(lightEdge, cream, eye ? .60f : .30f);
                    surface.a = 1;
                    atlasPixels[(bottom + y) * PictureResolution + left + x] = surface;
                }
        }

        private static Color[] ReadFigure(Texture2D source, int tile, int columns, int rows)
        {
            var pixels = new Color[PixelCount];
            const int inset = 3;
            float size = ArtSize - inset * 2f;
            for (int y = inset; y < ArtSize - inset; y++)
                for (int x = inset; x < ArtSize - inset; x++)
                {
                    float column = Mathf.Lerp(.004f, .996f, (x - inset + .5f) / size);
                    float row = (y - inset + .5f) / size;
                    Color pixel = source.GetPixelBilinear((tile % columns + column) / columns,
                        (rows - 1 - tile / columns + row) / rows);
                    float low = Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
                    float high = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                    // The light matte around the specimens is outside the animal.
                    float matte = Mathf.InverseLerp(.98f, .85f, low) + Mathf.InverseLerp(.05f, .14f, high - low);
                    pixel.a *= Mathf.Clamp01(matte);
                    pixels[y * ArtSize + x] = pixel;
                }
            return pixels;
        }

        private static List<int> FindMainSilhouette(Color[] samples)
        {
            var seen = new bool[PixelCount];
            var frontier = new Queue<int>();
            var largest = new List<int>();
            for (int i = 0; i < samples.Length; i++)
            {
                if (samples[i].a < .42f || seen[i]) continue;
                var region = new List<int>();
                frontier.Enqueue(i);
                seen[i] = true;
                while (frontier.Count > 0)
                {
                    int pixel = frontier.Dequeue();
                    region.Add(pixel);
                    foreach (int step in Adjacent)
                    {
                        int next = pixel + step;
                        if (samples[next].a < .42f || seen[next]) continue;
                        seen[next] = true;
                        frontier.Enqueue(next);
                    }
                }
                if (region.Count > largest.Count) largest = region;
            }
            return largest;
        }

        private static Vector2 PixelPoint(int pixel) => new(pixel % ArtSize + .5f - ArtSize * .5f,
            ArtSize * .5f - pixel / ArtSize - .5f);

        private static Vector2 FigurePoint(int pixel) => SandCenter + PixelPoint(pixel) * (SandDisplaySize / ArtSize);

    }
}
