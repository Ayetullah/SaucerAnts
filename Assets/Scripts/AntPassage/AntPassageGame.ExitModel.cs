using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const int ExitArtSize = 112;
        private const float ExitMouthOffsetY = -.077f;
        private const float ExitMouthRadius = .57f;
        private const float ExitMouthHeight = .23f;
        private const float ExitModelOffsetY = .025f;
        private const int ExitCoverFrames = 17;
        private const int ExitCoverFrameSize = 64;
        private static readonly Quaternion ExitTilt = Quaternion.Euler(-34, 0, 0);
        private readonly Dictionary<char, Texture2D> exitForegrounds = new();
        private readonly float[] exitCoverLevels = new float[AntColors.Length];
        private Texture2D exitCoverAtlas;

        private void AdvanceExitCovers(float delta)
        {
            int sending = 0;
            foreach (DispatchMotion flight in flights)
                if (flight.Elapsed < flight.RunsEnd) sending |= 1 << flight.Exit;

            for (int exit = 0; exit < ExitCount; exit++)
            {
                float target = (sending & (1 << exit)) != 0 || puzzle.CanSend(exit) ? 0 : 1;
                float current = exitCoverLevels[exit];
                float duration = target > current ? .23f : .17f;
                exitCoverLevels[exit] = float.IsNaN(current) ? target : Mathf.MoveTowards(current, target, delta / duration);
            }
        }

        private void DrawExitCover(int exit, Rect art, Color color, bool open)
        {
            float level = exitCoverLevels[exit];
            int frame = float.IsNaN(level) ? (open ? 0 : ExitCoverFrames - 1)
                : Mathf.RoundToInt(Ease(level) * (ExitCoverFrames - 1));
            if (frame == 0) return;

            int atlasHeight = ExitCoverFrames * ExitCoverFrameSize;
            if (exitCoverAtlas == null) exitCoverAtlas = MakeTexture(ExitCoverFrameSize, atlasHeight, SampleExitCover);
            Rect uv = new(0, (float)frame / ExitCoverFrames, 1, 1f / ExitCoverFrames);
            Color previous = GUI.color;
            GUI.color = Color.Lerp(color, Color.white, .11f);
            GUI.DrawTextureWithTexCoords(art, exitCoverAtlas, uv);
            GUI.color = previous;
        }

        private static Color SampleExitCover(float u, float v)
        {
            float frameY = v * ExitCoverFrames;
            float raised = Mathf.Floor(frameY) / (ExitCoverFrames - 1);
            if (raised == 0) return Color.clear;
            float x = u * 2 - 1;
            float y = Mathf.Repeat(frameY, 1) * 2 - 1;
            float mouthY = -2 * ExitMouthOffsetY;
            float radiusY = (ExitTilt * Vector3.up).y * ExitMouthRadius;
            float mouth = new Vector2(x / ExitMouthRadius, (y - mouthY) / radiusY).magnitude;
            float aperture = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.94f, 1, mouth));
            if (aperture <= 0) return Color.clear;

            // The beveled plug rises along the shaft and is visible only through the mouth.
            float lidY = mouthY - 2.06f * radiusY * (1 - raised);
            float capX = x / (ExitMouthRadius * .95f);
            float capY = (y - lidY) / (radiusY * .95f);
            float top = new Vector2(capX, capY).magnitude;
            float wall = new Vector2(capX, capY + .16f).magnitude;
            float surface = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.94f, 1.02f, top));
            float silhouette = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.94f, 1.02f, Mathf.Min(top, wall)));
            float bevel = Mathf.InverseLerp(.77f, .97f, top);
            float light = Mathf.Clamp01(.79f - capX * .13f + capY * .10f);
            light = Mathf.Lerp(light, capY > 0 ? .98f : .59f, bevel);
            light = Mathf.Lerp(.47f, light, surface) * Mathf.Lerp(.68f, 1, raised);
            return new Color(light, light, light, aperture * silhouette);
        }

        private void PrepareExitArt()
        {
            Material material = Resources.Load<Material>(InterfaceArtPath + "Toony/SandCharacter");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || material == null || !material.shader.isSupported)
            {
                Texture2D oldArt = LoadInterfaceTexture("nest", readable: true);
                foreach (char color in DisplayAntColors)
                    exits[color] = MatchTint(oldArt, Ink(color), 1.34f, .36f);
                Release(oldArt);
                return;
            }

            var geometry = new ExitGeometry();
            for (int index = 0; index < DisplayAntColors.Length; index++)
                geometry.AddExit(index * 2, Ink(DisplayAntColors[index]));
            geometry.AddExit(DisplayAntColors.Length * 2, Hex(0xB0B0B0));

            int columns = DisplayAntColors.Length + 1;
            int atlasWidth = ExitArtSize * columns;
            Matrix4x4 projection = Matrix4x4.Ortho(-1, columns * 2 - 1, -1, 1, .1f, 8);
            Color32[] atlas = ToonMeshRenderer.Render(geometry.BuildMesh("Exit and collection hole geometry"),
                material, atlasWidth, ExitArtSize, projection, Application.IsPlaying(gameObject));
            var full = new Color32[ExitArtSize * ExitArtSize];
            var front = new Color32[full.Length];
            for (int index = 0; index < columns; index++)
            {
                for (int y = 0; y < ExitArtSize; y++)
                    Array.Copy(atlas, y * atlasWidth + index * ExitArtSize, full, y * ExitArtSize, ExitArtSize);
                bool isCollectionHole = index == DisplayAntColors.Length;
                if (isCollectionHole) MakeNeutral(full);
                MaskExitLip(full, front);
                Texture2D body = Upload(ExitArtSize, ExitArtSize, full);
                Texture2D lip = Upload(ExitArtSize, ExitArtSize, front);
                if (isCollectionHole)
                {
                    collectionHole = body;
                    collectionHoleLip = lip;
                }
                else
                {
                    char color = DisplayAntColors[index];
                    exits[color] = body;
                    exitForegrounds[color] = lip;
                }
            }
        }

        private static void MakeNeutral(Color32[] pixels)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 color = pixels[i];
                byte gray = (byte)Mathf.RoundToInt(((Color)color).grayscale * 255);
                pixels[i] = new Color32(gray, gray, gray, color.a);
            }
        }

        private static void MaskExitLip(Color32[] full, Color32[] front)
        {
            float center = -2 * ExitMouthOffsetY;
            float radiusY = (ExitTilt * Vector3.up).y * ExitMouthRadius;
            float step = 2f / ExitArtSize;
            for (int x = 0; x < ExitArtSize; x++)
            {
                float radialX = (step * (x + .5f) - 1) / ExitMouthRadius;
                float innerEdge = center - radiusY * Mathf.Sqrt(Mathf.Max(0, 1 - radialX * radialX));
                for (int y = 0; y < ExitArtSize; y++)
                {
                    int pixel = y * ExitArtSize + x;
                    Color32 color = full[pixel];
                    float height = step * (y + .5f) - 1;
                    // Keep the part of the modeled rim closest to the camera above a falling ant.
                    color.a = (byte)Mathf.RoundToInt(color.a * Mathf.Clamp01((innerEdge - height) / step + .5f));
                    front[pixel] = color;
                }
            }
        }

        private void ReleaseExitArt()
        {
            foreach (Texture2D art in exits.Values) Release(art);
            foreach (Texture2D art in exitForegrounds.Values) Release(art);
            Release(exitCoverAtlas);
            exitCoverAtlas = null;
            exits.Clear();
            exitForegrounds.Clear();
        }

        private sealed class ExitGeometry : ToonGeometry
        {
            internal void AddExit(float x, Color ink)
            {
                Color baseShade = Color.Lerp(ink, Hex(0x453025), .50f);
                Color rim = Color.Lerp(ink, Hex(0xFFF0CB), .23f);
                Color wall = WithAlpha(Color.Lerp(ink, Hex(0x29242D), .62f), .10f);
                Color depth = WithAlpha(Color.Lerp(Hex(0x161A22), ink, .05f), 0);
                // Radial profile from the buried foot, over the rounded rim and down the hollow shaft.
                (float Radius, float Height, Color Paint)[] rings =
                {
                    (.75f, -.235f, baseShade),
                    (.85f, -.198f, baseShade),
                    (.915f, -.118f, Color.Lerp(baseShade, ink, .50f)),
                    (.923f, .012f, ink),
                    (.897f, .130f, ink),
                    (.863f, .205f, rim),
                    (.812f, .248f, rim),
                    (.719f, .257f, rim),
                    (.637f, .249f, ink),
                    (ExitMouthRadius, ExitMouthHeight, wall),
                    (.546f, .164f, wall),
                    (.523f, .044f, Color.Lerp(wall, depth, .80f)),
                    (.455f, -.136f, depth),
                    (.335f, -.257f, depth),
                    (0, -.286f, depth)
                };
                const int sides = 48;
                int first = VertexCount;
                Vector3 position = new(x, ExitModelOffsetY, 0);
                for (int ring = 0; ring < rings.Length; ring++)
                {
                    var sample = rings[ring];
                    var before = rings[Mathf.Max(0, ring - 1)];
                    var after = rings[Mathf.Min(rings.Length - 1, ring + 1)];
                    Vector2 normal = new Vector2(after.Height - before.Height, before.Radius - after.Radius).normalized;
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = side * (2 * Mathf.PI / sides);
                        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                        var point = new Vector3(cos * sample.Radius, sin * sample.Radius, sample.Height);
                        var direction = new Vector3(cos * normal.x, sin * normal.x, normal.y);
                        AddVertex(position + ExitTilt * point, ExitTilt * direction, sample.Paint);
                        if (ring == rings.Length - 1) continue;
                        int a = first + ring * sides + side;
                        int b = first + ring * sides + (side + 1) % sides;
                        // The shaft floor ends in one triangle per side. Keep its per-side normal for shading.
                        if (rings[ring + 1].Radius == 0) AddTriangle(a, a + sides, b);
                        else AddQuad(a, b, a + sides, b + sides);
                    }
                }
            }
        }
    }
}
