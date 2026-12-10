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
            internal readonly Color Ink;

            internal PixelLoad(PictureTile[] tiles, Color ink)
            {
                Tiles = tiles;
                Ink = ink;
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
        private const int PictureScale = 2, PictureResolution = ArtSize * PictureScale;
        private const int ShrewSpecimen = 9;
        private const float MaxPictureSize = 270;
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
        private Rect[] animalPictureFrames;
        private Texture2D[] animalPreviews, mutedAnimalPreviews;
        private PreviewReveal[] animalPreviewReveals;
        private Texture2D activePicture, animalRevealTexture, specimenSource;
        private string specimenResource;
        private Color32[] activePicturePixels;
        private int activePictureLevel = -1;
        private int animalRevealLevel = -1, animalRevealOutline, animalRevealFilled;
        private float animalRevealProgress;
        private const float PreviewOutlineEnd = .20f;
        private ulong activePictureRemaining;
        private readonly int[] activePictureBites = new int[TotalHealth];
        private const float GrainRevealTime = .46f;
        private readonly float[] grainRevealedUntil = new float[TotalHealth];

        private void MarkRevealedGrains(ulong newlyExposed)
        {
            for (int grain = 0; grain < TotalHealth; grain++)
                if ((newlyExposed & (1UL << grain)) != 0)
                    grainRevealedUntil[grain] = animationTime + GrainRevealTime;
        }

        private void DrawAnimalTiles(ulong remaining, ulong previewTiles, float previewStrength = 1)
        {
            EnsureFigure(puzzle.Level);
            Rect frame = animalPictureFrames[puzzle.Level];
            Texture2D picture = VisiblePicture(puzzle.Level, remaining);
            Rect shadow = frame;
            shadow.position += new Vector2(1, 2.5f);
            GUI.DrawTexture(shadow, picture, ScaleMode.StretchToFill, true, 0, WithAlpha(Hex(0x4B3A2C), .20f), 0, 0);
            Texture(frame, picture);
            PixelLoad[] loads = animalGrains[puzzle.Level];
            for (int index = 0; index < loads.Length; index++)
            {
                ulong bit = 1UL << index;
                bool partiallyEaten = activePictureLevel == puzzle.Level && activePictureBites[index] > 0;
                if ((remaining & bit) == 0 || partiallyEaten) continue;
                float reveal = Mathf.Clamp01((grainRevealedUntil[index] - animationTime) / GrainRevealTime);
                float glint = Mathf.Min(1, (1 - reveal) * 11) * reveal * reveal;
                if ((previewTiles & bit) != 0)
                    glint = Mathf.Max(glint, previewStrength * (.78f + .17f * Mathf.Sin(animationTime * 8)));
                if (glint <= 0) continue;
                Color highlight = WithAlpha(Color.Lerp(loads[index].Ink, Hex(0xFFF7DF), .52f), glint);
                foreach (PictureTile tile in loads[index].Tiles)
                {
                    float size = frame.width * tile.Bounds.width;
                    Stroke(Centered(tile.Point, size - .6f, size - .6f), highlight, 1);
                }
            }
        }

        private Texture2D VisiblePicture(int level, ulong remaining)
        {
            ulong full = AntPassageLevels.Get(level).FullFigure;
            Texture2D preview = animalPreviews[level];
            bool showBites = puzzle?.Level == level && walks.Count > 0;
            if (remaining == full && (!showBites || !walks.Exists(walk => walk.BitesEaten > 0)))
            {
                ResetPictureProgress();
                return preview;
            }

            activePicture ??= MakePictureTexture();
            bool dirty = activePictureLevel != level || (remaining & ~activePictureRemaining) != 0;
            if (dirty)
            {
                activePictureLevel = level;
                activePictureRemaining = full;
                activePicturePixels ??= new Color32[PictureResolution * PictureResolution];
                preview.GetRawTextureData<Color32>().CopyTo(activePicturePixels);
                Array.Clear(activePictureBites, 0, activePictureBites.Length);
            }

            ulong removed = activePictureRemaining & ~remaining;
            PixelLoad[] loads = animalGrains[level];
            if (removed != 0)
            {
                for (int index = 0; index < loads.Length; index++)
                {
                    if ((removed & (1UL << index)) == 0) continue;
                    foreach (PictureTile tile in loads[index].Tiles) ErasePictureTile(tile);
                }
                dirty = true;
            }

            if (showBites)
                foreach (GrainWalk walk in walks)
                {
                    int index = walk.Contact.Grain;
                    if ((remaining & (1UL << index)) == 0 || walk.BitesEaten <= activePictureBites[index]) continue;
                    PictureTile[] tiles = loads[index].Tiles;
                    for (int bite = activePictureBites[index]; bite < walk.BitesEaten; bite++)
                        ErasePictureTile(tiles[walk.Bites[bite].TileIndex]);
                    activePictureBites[index] = walk.BitesEaten;
                    dirty = true;
                }

            if (dirty)
            {
                activePicture.SetPixels32(activePicturePixels);
                activePicture.Apply(false, false);
            }
            activePictureRemaining = remaining;
            return activePicture;
        }

        private void ResetPictureProgress() => activePictureLevel = -1;

        private void ErasePictureTile(PictureTile tile)
        {
            int x = Mathf.RoundToInt(tile.Bounds.x * PictureResolution);
            int y = Mathf.RoundToInt((1 - tile.Bounds.yMax) * PictureResolution);
            int size = Mathf.RoundToInt(tile.Bounds.width * PictureResolution);
            for (int row = y; row < y + size; row++)
                Array.Clear(activePicturePixels, row * PictureResolution + x, size);
        }

        private void DrawPictureBiteCue(int grainIndex, int tileIndex, float strength)
        {
            PixelLoad load = animalGrains[puzzle.Level][grainIndex];
            PictureTile tile = load.Tiles[tileIndex];
            float size = animalPictureFrames[puzzle.Level].width * tile.Bounds.width + 1.65f;
            Rect outline = Centered(tile.Point, size, size);
            Color shade = Color.Lerp(load.Ink, Hex(0x6C482B), .36f);
            Color shine = Color.Lerp(load.Ink, Hex(0xFFF1BD), .62f);
            Stroke(Centered(tile.Point, size + 1.7f, size + 1.7f), WithAlpha(shade, strength * .78f), 2);
            PanelRect(outline, WithAlpha(shine, strength * .29f), 1);
            Stroke(outline, WithAlpha(shine, strength), 1.5f);
        }

        private void DrawBittenTile(int grainIndex, int tileIndex, Vector2 mouth, float progress)
        {
            float pull = Ease(progress);
            if (pull >= 1) return;
            PictureTile tile = animalGrains[puzzle.Level][grainIndex].Tiles[tileIndex];
            float width = animalPictureFrames[puzzle.Level].width * tile.Bounds.width;
            float size = width * (1 - pull);
            Vector2 point = Vector2.Lerp(tile.Point, mouth, pull);
            Rect bounds = tile.Bounds;
            Rect uv = new(bounds.x, 1 - bounds.yMax, bounds.width, bounds.height);
            Color tint = GUI.color;
            GUI.color = WithAlpha(tint, tint.a * (1 - pull));
            GUI.DrawTextureWithTexCoords(Centered(point, size, size), tile.Art, uv);
            GUI.color = tint;
        }

        private void PrepareSandArt()
        {
            if (animalGrains != null) return;
            animalGrains = new PixelLoad[LevelCount][];
            animalLayers = new GrainLayers[LevelCount];
            animalPictureFrames = new Rect[LevelCount];
            animalPreviews = new Texture2D[LevelCount];
            mutedAnimalPreviews = new Texture2D[LevelCount];
            animalPreviewReveals = new PreviewReveal[LevelCount];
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

            var art = animalPreviews[level].GetRawTextureData<Color32>();
            int outline = Mathf.Min(reveal.OutlineCount, Mathf.FloorToInt(progress / PreviewOutlineEnd * reveal.OutlineCount));
            Color32 trace = new(171, 130, 75, 157);
            for (; animalRevealOutline < outline; animalRevealOutline++)
            {
                int offset = reveal.Tiles[animalRevealOutline].Offset;
                for (int y = 0; y < reveal.TileSize; y++)
                    for (int x = 0; x < reveal.TileSize; x++)
                    {
                        int pixel = offset + y * PictureResolution + x;
                        trace.a = (byte)((art[pixel].a * 157 + 127) / 255);
                        pixels[pixel] = trace;
                    }
                changed = true;
            }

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
            Color32[] painting = ReadSpecimenArt(definition.Specimen);
            List<int> silhouette = painting == null ? null : FindMainSilhouette(PaintingSilhouette(painting));
            Color[] fallback = null;
            if (silhouette == null || silhouette.Count < definition.TotalGrains)
            {
                fallback = RenderAnimalModel(definition.Specimen, out _);
                silhouette = fallback == null ? null : FindMainSilhouette(fallback);
                painting = null;
            }
            if (silhouette == null || silhouette.Count < definition.TotalGrains)
                throw new InvalidOperationException($"The animal for level {level + 1} has no usable illustration.");
            animalGrains[level] = BuildFigure(painting, fallback, silhouette, definition, AntPassageLevels.AnimalOutline(level),
                out animalLayers[level], out animalPreviews[level], out animalPictureFrames[level]);
        }

        private Color32[] ReadSpecimenArt(int tile)
        {
            if (tile == ShrewSpecimen)
            {
                Texture2D shrew = SpecimenSource("painted-shrew");
                if (shrew != null) return ReadFigure(shrew, 0, 1, 1, cutout: true);
            }
            int index = 0;
            while (tile >= SpecimenAtlases[index].Count)
            {
                tile -= SpecimenAtlases[index].Count;
                index++;
            }
            SpecimenAtlas atlas = SpecimenAtlases[index];
            Texture2D source = SpecimenSource(atlas.Resource);
            return source == null ? null : ReadFigure(source, tile, atlas.Columns, atlas.Rows, cutout: false);
        }

        private Texture2D SpecimenSource(string resource)
        {
            if (resource == specimenResource) return specimenSource;
            Release(specimenSource);
            specimenResource = resource;
            specimenSource = LoadInterfaceTexture(resource, readable: true);
            return specimenSource;
        }

        private void ReleaseSandArt()
        {
            if (animalGrains == null) return;
            foreach (Texture2D preview in animalPreviews) Release(preview);
            foreach (Texture2D preview in mutedAnimalPreviews) Release(preview);
            Release(activePicture);
            Release(animalRevealTexture);
            Release(specimenSource);
            activePicture = null;
            animalRevealTexture = null;
            animalRevealLevel = -1;
            activePicturePixels = null;
            activePictureLevel = -1;
            specimenSource = null;
            specimenResource = null;
            animalGrains = null;
            animalLayers = null;
            animalPictureFrames = null;
            animalPreviews = null;
            mutedAnimalPreviews = null;
            animalPreviewReveals = null;
        }

        private static PixelLoad[] BuildFigure(Color32[] painting, Color[] fallback, List<int> silhouette,
            AntPassageLevels.Definition definition, AntPassageLevels.Outline outline, out GrainLayers layers,
            out Texture2D preview, out Rect pictureFrame)
        {
            PixelCell[] cells = BuildPixelLayout(silhouette, definition, outline, out int[] owners);
            pictureFrame = FitPictureFrame(cells);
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

            var atlasPixels = new Color32[PictureResolution * PictureResolution];
            float tint = definition.Specimen == ShrewSpecimen ? .31f
                : Mathf.Lerp(.46f, .67f, Mathf.InverseLerp(3, AntColors.Length, definition.ColorCapacity.Length));
            preview = MakePictureTexture();
            for (int i = 0; i < cells.Length; i++)
            {
                PixelCell cell = cells[i];
                PaintTile(cell.Frame, ink[cell.Load], tint, painting, fallback, atlasPixels);
                const float unit = 1f / ArtSize;
                RectInt frame = cell.Frame;
                Rect bounds = new(frame.x * unit, (ArtSize - frame.yMax) * unit, frame.width * unit, frame.height * unit);
                Vector2 center = pictureFrame.position + bounds.center * pictureFrame.width;
                byLoad[cell.Load].Add(new PictureTile(center, preview, bounds));
            }
            preview.SetPixels32(atlasPixels);
            preview.Apply(false, false);

            var figure = new PixelLoad[byLoad.Length];
            for (int i = 0; i < byLoad.Length; i++) figure[i] = new PixelLoad(byLoad[i].ToArray(), ink[i]);
            layers = new GrainLayers(owners, ArtSize, definition);
            return figure;
        }

        private static Rect FitPictureFrame(PixelCell[] cells)
        {
            RectInt first = cells[0].Frame;
            int left = first.xMin, right = first.xMax, bottom = first.yMin, top = first.yMax;
            foreach (PixelCell cell in cells)
            {
                left = Mathf.Min(left, cell.Frame.xMin);
                right = Mathf.Max(right, cell.Frame.xMax);
                bottom = Mathf.Min(bottom, cell.Frame.yMin);
                top = Mathf.Max(top, cell.Frame.yMax);
            }

            // Leave room for the label above and the ant's run-up to the hole below.
            float halfHeight = Mathf.Min(SandCenter.y - (ArenaTop + 34), CollectionHoleFrame.yMin - 20 - SandCenter.y);
            float size = Mathf.Min(MaxPictureSize, halfHeight * 2 * ArtSize / (top - bottom));
            Vector2 centerInArt = new((left + right) * .5f / ArtSize, 1 - (bottom + top) * .5f / ArtSize);
            return new Rect(SandCenter - centerInArt * size, Vector2.one * size);
        }

        private static Texture2D MakePictureTexture() => new(PictureResolution, PictureResolution, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        private static void PaintTile(RectInt frame, Color ink, float tint, Color32[] painting, Color[] fallback, Color32[] atlasPixels)
        {
            Color cream = Hex(0xFFF3D9);
            Color dark = Color.Lerp(ink, Hex(0x261E20), .90f);
            int size = frame.width * PictureScale;
            int left = frame.x * PictureScale, bottom = frame.y * PictureScale;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int px = left + x, py = bottom + y;
                    int index = py * PictureResolution + px;
                    Color source = painting == null ? fallback[py / PictureScale * ArtSize + px / PictureScale] : (Color)painting[index];
                    if (source.a <= 0) continue;

                    // Keep the painting's local value and fine detail within the assigned collection color.
                    float light = Mathf.Lerp(source.grayscale, source.maxColorComponent, .18f);
                    Color tone = Color.Lerp(dark, ink, Mathf.InverseLerp(.015f, .72f, light));
                    tone = Color.Lerp(tone, cream, Mathf.InverseLerp(.60f, 1, light) * .62f);
                    float colorAmount = tint * Mathf.Lerp(.35f, 1, Mathf.InverseLerp(.10f, .32f, light));
                    Color surface = Color.Lerp(source, tone, colorAmount);
                    if (x == 0 || y == size - 1) surface = Color.Lerp(surface, cream, .10f);
                    surface.a = source.a;
                    atlasPixels[index] = surface;
                }
        }

        private static Color32[] ReadFigure(Texture2D source, int tile, int columns, int rows, bool cutout)
        {
            var pixels = new Color32[PictureResolution * PictureResolution];
            const int inset = 3 * PictureScale;
            float size = PictureResolution - inset * 2f;
            for (int y = inset; y < PictureResolution - inset; y++)
                for (int x = inset; x < PictureResolution - inset; x++)
                {
                    float column = Mathf.Lerp(.004f, .996f, (x - inset + .5f) / size);
                    float row = (y - inset + .5f) / size;
                    pixels[y * PictureResolution + x] = source.GetPixelBilinear((tile % columns + column) / columns,
                        (rows - 1 - tile / columns + row) / rows);
                }
            if (!cutout) RemoveExteriorMatte(pixels);
            return pixels;
        }

        private static void RemoveExteriorMatte(Color32[] pixels)
        {
            // Walk in from the paper edge. Pale features inside the silhouette keep their original color and alpha.
            var seen = new bool[pixels.Length];
            var outside = new Queue<int>();
            Visit(0);
            while (outside.Count > 0)
            {
                int pixel = outside.Dequeue();
                int x = pixel % PictureResolution;
                if (x > 0) Visit(pixel - 1);
                if (x < PictureResolution - 1) Visit(pixel + 1);
                if (pixel >= PictureResolution) Visit(pixel - PictureResolution);
                if (pixel < pixels.Length - PictureResolution) Visit(pixel + PictureResolution);
            }

            void Visit(int index)
            {
                if (seen[index]) return;
                seen[index] = true;
                Color32 pixel = pixels[index];
                if (pixel.a == 0)
                {
                    outside.Enqueue(index);
                    return;
                }
                int low = Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
                int high = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                float ink = Mathf.Clamp01(Mathf.InverseLerp(250, 210, low) + Mathf.InverseLerp(12, 37, high - low));
                float alpha = ink * pixel.a;
                pixel.a = (byte)Mathf.RoundToInt(alpha);
                pixels[index] = pixel;
                if (alpha < .60f * 255) outside.Enqueue(index);
            }
        }

        private static Color[] PaintingSilhouette(Color32[] painting)
        {
            var samples = new Color[PixelCount];
            for (int y = 0; y < ArtSize; y++)
                for (int x = 0; x < ArtSize; x++)
                {
                    int p = (y * PictureResolution + x) * PictureScale;
                    float alpha = (painting[p].a + painting[p + 1].a +
                        painting[p + PictureResolution].a + painting[p + PictureResolution + 1].a) / (4f * 255);
                    samples[y * ArtSize + x].a = alpha;
                }
            return samples;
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

        private static Vector2 FigurePoint(int pixel, Rect frame) => frame.position + new Vector2(pixel % ArtSize + .5f,
            ArtSize - pixel / ArtSize - .5f) * (frame.width / ArtSize);
    }
}
