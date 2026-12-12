using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private Color[] RenderAnimalModel(int specimen, out Vector2[] eyes)
        {
            eyes = null;
            Material material = Resources.Load<Material>(InterfaceArtPath + "Toony/SandCharacter");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || material == null || !material.shader.isSupported)
                return null;

            var model = new AnimalModel();
            if (specimen < 20) model.BuildEarly(specimen);
            else model.BuildLate(specimen);
            Mesh mesh = model.BuildMesh("Picture character " + specimen);
            Bounds bounds = mesh.bounds;
            float half = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.12f;
            Vector3 center = bounds.center;
            Matrix4x4 projection = Matrix4x4.Ortho(center.x - half, center.x + half, center.y - half,
                center.y + half, .1f, 8f);
            Color32[] pixels = ToonMeshRenderer.Render(mesh, material, ArtSize, ArtSize, projection, Application.IsPlaying(gameObject));
            eyes = new Vector2[model.Eyes.Count];
            Vector2 lowerLeft = new(center.x - half, center.y - half);
            for (int i = 0; i < eyes.Length; i++)
                eyes[i] = (model.Eyes[i] - lowerLeft) * (ArtSize / (2 * half));
            return Array.ConvertAll(pixels, pixel => (Color)pixel);
        }

        private sealed partial class AnimalModel : ToonGeometry
        {
            internal readonly List<Vector2> Eyes = new();
            private static readonly Color EyeWhite = new(1, .97f, .89f, .55f);
            private static readonly Color EyeIris = new(.11f, .075f, .053f, .45f);
            private static readonly Color EyePupil = new(.036f, .027f, .022f, .1f);
            private static readonly Color EyeCatchlight = new(1, 1, 1, .2f);

            private void Oval(float x, float y, float z, float rx, float ry, float rz, Color ink, float tilt = 0)
            {
                AddEllipsoid(new Vector3(x, y, z), new Vector3(rx, ry, rz), Quaternion.Euler(0, 0, tilt), ink, 20, 12);
            }

            private void Limb(Vector3 start, Vector3 end, float startRadius, float endRadius, Color ink)
            {
                Vector3 direction = end - start;
                float radius = (startRadius + endRadius) * .5f;
                float taper = (endRadius - startRadius) / (endRadius + startRadius);
                AddEllipsoid((start + end) * .5f, new Vector3(radius, direction.magnitude * .5f + radius * .68f, radius),
                    Quaternion.FromToRotation(Vector3.up, direction), ink, 12, 8, taper);
            }

            private void Tube(Color ink, float radius, params Vector3[] points)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    Limb(points[i - 1], points[i], radius, radius, ink);
                    if (i + 1 < points.Length)
                        AddEllipsoid(points[i], Vector3.one * radius * .83f, Quaternion.identity, ink, 12, 8);
                }
            }

            private void Eye(float x, float y, float z, float size)
            {
                Eyes.Add(new Vector2(x + size * .08f, y - size * .025f));
                Oval(x, y, z + size * .10f, size * .82f, size, size * .59f, EyeWhite);
                Oval(x + size * .06f, y, z + size * .61f, size * .5f, size * .59f, size * .22f, EyeIris);
                Oval(x + size * .08f, y - size * .025f, z + size * .80f, size * .34f, size * .42f, size * .09f, EyePupil);
                Oval(x - size * .10f, y + size * .22f, z + size * .875f, size * .16f, size * .165f, size * .065f, EyeCatchlight);
            }
        }
    }
}
