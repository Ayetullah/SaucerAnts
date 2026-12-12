using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaucerAnts
{
    internal abstract class ToonGeometry
    {
        private static readonly Dictionary<(int Sides, int Rings), Vector3[]> sphereSamples = new();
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
            Vector3[] samples = SphereSamples(sides, rings);
            int first = vertices.Count;
            for (int ring = 1; ring < rings; ring++)
            {
                int row = (ring - 1) * sides;
                float y = samples[row].y, slice = samples[row].x;
                float radial = 1 + taper * y;
                for (int side = 0; side < sides; side++)
                {
                    Vector3 sphere = samples[row + side];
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

        private static Vector3[] SphereSamples(int sides, int rings)
        {
            var key = (sides, rings);
            if (sphereSamples.TryGetValue(key, out Vector3[] samples)) return samples;
            samples = new Vector3[sides * (rings - 1)];
            for (int ring = 1; ring < rings; ring++)
            {
                float latitude = Mathf.PI * ring / rings;
                float slice = Mathf.Sin(latitude), y = Mathf.Cos(latitude);
                for (int side = 0; side < sides; side++)
                {
                    float longitude = side * (2 * Mathf.PI / sides);
                    samples[(ring - 1) * sides + side] =
                        new Vector3(slice * Mathf.Cos(longitude), y, slice * Mathf.Sin(longitude));
                }
            }
            sphereSamples.Add(key, samples);
            return samples;
        }
    }
}
