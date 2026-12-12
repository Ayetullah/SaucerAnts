using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private static readonly int PoseTintId = Shader.PropertyToID("_PoseTint");

        private Color32[] RenderToonMesh(Mesh mesh, Material material, int width, int height, Matrix4x4 projection,
            Color[] rowTints = null)
        {
            var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4 };
            descriptor.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
            RenderTexture target = RenderTexture.GetTemporary(descriptor);
            RenderTexture previous = RenderTexture.active;
            var atlas = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                using var commands = new CommandBuffer { name = "Render Ant Passage models" };
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0, 0, -4)), projection);
                if (rowTints == null) commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
                else
                {
                    var properties = new MaterialPropertyBlock();
                    for (int row = 0; row < rowTints.Length; row++)
                    {
                        // Vertex RGB is already in the project's authoring space.
                        Color tint = rowTints[row];
                        properties.SetVector(PoseTintId, new Vector4(tint.r, tint.g, tint.b, 1));
                        Vector3 offset = new(0, rowTints.Length - row - 1, 0);
                        commands.DrawMesh(mesh, Matrix4x4.Translate(offset), material, 0, 0, properties);
                    }
                }
                Graphics.ExecuteCommandBuffer(commands);

                RenderTexture.active = target;
                atlas.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                Color32[] pixels = atlas.GetPixels32();
                // The multisample resolve blends model color with clear at the silhouette.
                // GUI sprites expect straight alpha when composited over the board.
                if (descriptor.msaaSamples > 1)
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        Color32 pixel = pixels[i];
                        if (pixel.a == 0 || pixel.a == 255) continue;
                        Color straight = (Color)pixel;
                        pixels[i] = new Color(straight.r / straight.a, straight.g / straight.a, straight.b / straight.a, straight.a);
                    }
                return pixels;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Release(atlas);
                if (Application.IsPlaying(gameObject)) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
        }

        private class ToonGeometry
        {
            private readonly List<Vector3> vertices = new(), normals = new();
            private readonly List<Color> colors = new();
            private readonly List<int> triangles = new();

            protected int VertexCount => vertices.Count;

            internal Mesh BuildMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName, hideFlags = HideFlags.HideAndDontSave,
                    indexFormat = vertices.Count <= ushort.MaxValue ? IndexFormat.UInt16 : IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                return mesh;
            }

            protected void AddVertex(Vector3 point, Vector3 normal, Color color)
            {
                vertices.Add(point);
                normals.Add(normal);
                colors.Add(color);
            }

            protected void AddQuad(int first, int next, int lower, int lowerNext)
            {
                AddTriangle(first, lower, next);
                AddTriangle(next, lower, lowerNext);
            }

            protected void AddTriangle(int first, int second, int third)
            {
                triangles.Add(first);
                triangles.Add(second);
                triangles.Add(third);
            }

            protected void AddEllipsoid(Vector3 center, Vector3 radius, Quaternion rotation, Color color, int sides, int rings,
                float taper = 0)
            {
                int first = vertices.Count;
                for (int ring = 1; ring < rings; ring++)
                {
                    float latitude = Mathf.PI * ring / rings;
                    float slice = Mathf.Sin(latitude), y = Mathf.Cos(latitude);
                    float radial = 1 + taper * y;
                    for (int side = 0; side < sides; side++)
                    {
                        float longitude = side * (2 * Mathf.PI / sides);
                        Vector3 sphere = new(slice * Mathf.Cos(longitude), y, slice * Mathf.Sin(longitude));
                        Vector3 shape = new(sphere.x * radial, y, sphere.z * radial);
                        Vector3 normal = new(sphere.x / (radius.x * radial),
                            (y - taper * slice * slice / radial) / radius.y, sphere.z / (radius.z * radial));
                        AddVertex(center + rotation * Vector3.Scale(shape, radius), rotation * normal.normalized, color);
                        if (ring == rings - 1) continue;
                        int a = first + (ring - 1) * sides + side;
                        int b = first + (ring - 1) * sides + (side + 1) % sides;
                        AddQuad(a, b, a + sides, b + sides);
                    }
                }
                int top = VertexCount;
                AddVertex(center + rotation * new Vector3(0, radius.y, 0), rotation * Vector3.up, color);
                int bottom = VertexCount;
                AddVertex(center + rotation * new Vector3(0, -radius.y, 0), rotation * Vector3.down, color);
                int lastRing = first + (rings - 2) * sides;
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    AddTriangle(top, first + side, first + next);
                    AddTriangle(lastRing + side, bottom, lastRing + next);
                }
            }
        }
    }
}
