using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaucerAnts
{
    public sealed partial class SaucerAntsGame
    {
        private readonly List<Material> generatedMaterials = new();

        private void BuildWorld()
        {
            world = Group("Rescue field", transform, Vector3.zero);
            Material rim = Paint(0x202B35);
            Material soil = Paint(0x34463E);
            Material lightSoil = Paint(0x3B5347);
            Material rock = Paint(0x617068);
            Material foliage = Paint(0x62836C);
            Material foliageTip = Paint(0x8BA478);
            Material navy = Paint(0x172630, 0.33f);
            Material silver = Paint(0xBCCBB9, 0.45f);
            Material teal = Paint(0x52DFC1, 0.24f, 0.32f);
            Material gold = Paint(0xFFA34C, 0.20f, 0.24f);
            Material amber = Paint(0xE47446, 0.22f);
            Material aubergine = Paint(0x774857);
            Material red = Paint(0xFF665D, 0.3f, 0.48f);

            Cube("Field base", world, new Vector3(0f, -0.62f, 0f), new Vector3(34.8f, 1.05f, 22.8f), rim);
            Cube("Open meadow", world, new Vector3(0f, -0.19f, 0f), new Vector3(34f, 0.38f, 22f), soil);
            for (int i = 0; i <= 32; i++)
            {
                float x = i - 16f;
                Cube("Edge marker", world, new Vector3(x, 0.008f, -10.45f), new Vector3(0.32f, 0.018f, 0.045f), foliage);
                Cube("Edge marker", world, new Vector3(x, 0.008f, 10.45f), new Vector3(0.32f, 0.018f, 0.045f), foliage);
            }

            var random = new System.Random(443);
            foreach (Vector3 patch in Patches)
            {
                Transform cluster = Group("Ant colony", world, patch);
                Disc("Moss bed", cluster, 2.35f, 0.031f, 0.012f, lightSoil);
                Ring("Colony markers", cluster, 2.25f, 0.026f, 16, 0.07f, foliage);
                for (int i = 0; i < 8; i++)
                {
                    int index = ants.Count;
                    Transform ant = Group("Ant " + (index + 1), world, Vector3.zero);
                    Sphere("Abdomen", ant, new Vector3(0f, 0.24f, -0.17f), new Vector3(0.34f, 0.26f, 0.39f), amber);
                    Sphere("Thorax", ant, new Vector3(0f, 0.23f, 0.065f), new Vector3(0.23f, 0.23f, 0.24f), gold);
                    Sphere("Head", ant, new Vector3(0f, 0.26f, 0.24f), new Vector3(0.30f, 0.25f, 0.27f), gold);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int leg = -1; leg <= 1; leg++)
                            Bar("Leg", ant, new Vector3(side * 0.08f, 0.18f, leg * 0.12f),
                                new Vector3(side * 0.28f, 0.06f, leg * 0.21f), 0.034f, amber);
                        Bar("Antenna", ant, new Vector3(side * 0.08f, 0.31f, 0.30f),
                            new Vector3(side * 0.17f, 0.39f, 0.44f), 0.028f, amber);
                    }
                    ants.Add(new Ant { Body = ant, Seed = index * 2.39996f });
                }
            }

            for (int i = 0; i < 58; i++)
            {
                float x = Range(random, -16.5f, 16.5f);
                float z = Range(random, -10.2f, 10.2f);
                Vector3 p = new(x, 0f, z);
                if ((p - Nest).sqrMagnitude < 13f || System.Array.Exists(Patches, patch => (patch - p).sqrMagnitude < 8f))
                    continue;
                if (i % 3 == 0)
                {
                    float size = Range(random, 0.23f, 0.61f);
                    Transform stone = Sphere("Meadow stone", world, p + Vector3.up * size * 0.21f,
                        new Vector3(size * 1.5f, size * 0.8f, size), rock);
                    stone.rotation = Quaternion.Euler(12f, Range(random, 0f, 360f), 14f);
                }
                else
                {
                    Transform tuft = Group("Grass tuft", world, p);
                    tuft.rotation = Quaternion.Euler(0f, Range(random, 0f, 360f), 0f);
                    for (int stem = -1; stem <= 1; stem++)
                    {
                        float height = Range(random, 0.25f, 0.62f);
                        Bar("Blade", tuft, new Vector3(stem * 0.04f, 0f, 0f),
                            new Vector3(stem * 0.16f, height, stem * 0.06f), 0.045f,
                            stem == 0 ? foliageTip : foliage);
                    }
                }
            }

            Transform pad = Group("Sanctuary", world, Nest);
            Disc("Landing deck", pad, 2.32f, 0.07f, 0.065f, navy);
            Disc("Deck surface", pad, 1.90f, 0.14f, 0.01f, rim);
            padLights = Group("Sanctuary beacons", pad, Vector3.zero);
            Ring("Landing markers", padLights, 2.08f, 0.17f, 20, 0.11f, teal);
            Cube("H crossbar", pad, new Vector3(0f, 0.158f, 0f), new Vector3(1.07f, 0.021f, 0.13f), teal);
            for (int side = -1; side <= 1; side += 2)
                Cube("H upright", pad, new Vector3(side * 0.53f, 0.158f, 0f), new Vector3(0.13f, 0.021f, 1.33f), teal);

            saucer = Group("Rescue saucer", world, Nest);
            Disc("Saucer shadow", saucer, 1.03f, 0.023f, 0.016f, rim);
            saucerHull = Group("Saucer body", saucer, Vector3.up * 1.55f);
            Sphere("Lower hull", saucerHull, Vector3.down * 0.10f, new Vector3(1.68f, 0.47f, 1.68f), navy);
            Sphere("Satin hull", saucerHull, Vector3.zero, new Vector3(2.19f, 0.35f, 2.19f), silver);
            Sphere("Canopy gasket", saucerHull, Vector3.up * 0.15f, new Vector3(1.17f, 0.32f, 1.17f), navy);
            Sphere("Canopy", saucerHull, Vector3.up * 0.29f, new Vector3(0.92f, 0.49f, 0.92f), teal);
            Ring("Navigation lamps", saucerHull, 0.94f, 0.09f, 9, 0.09f, teal);

            beam = Group("Tractor light", saucer, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                Vector3 direction = new(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Bar("Light ray", beam, direction * 0.43f + Vector3.up * 1.41f,
                    direction * 1.53f + Vector3.up * 0.06f, 0.025f, teal, false);
            }
            beamRing = Group("Tractor boundary", saucer, Vector3.zero);
            Ring("Tractor boundary lights", beamRing, 1.68f, 0.075f, 18, 0.075f, teal);

            for (int i = 0; i < sentries.Length; i++)
            {
                Transform sentry = Group("Sentry " + (i + 1), world, Vector3.zero);
                sentries[i] = sentry;
                Ring("Warning perimeter", sentry, 1.53f, 0.04f, 12, 0.085f, red);
                Sphere("Sentry shell", sentry, Vector3.up * 0.66f, new Vector3(1.45f, 0.56f, 0.98f), aubergine);
                for (int side = -1; side <= 1; side += 2)
                    Sphere("Scanner pod", sentry, new Vector3(side * 0.67f, 0.71f, 0f), new Vector3(0.35f, 0.3f, 0.63f), red);
                Sphere("Eye", sentry, new Vector3(0f, 0.72f, 0.45f), new Vector3(0.39f, 0.18f, 0.16f), red);
            }
        }

        private Material Paint(int hex, float smooth = 0.12f, float glow = 0f)
        {
            Color color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            Material material = new(baseMaterial) { color = color };
            generatedMaterials.Add(material);
            material.SetFloat("_Glossiness", smooth);
            if (glow > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * glow);
            }
            return material;
        }

        private static Transform Group(string title, Transform parent, Vector3 position)
        {
            Transform group = new GameObject(title).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        private static Transform Shape(string title, PrimitiveType type, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool shadow = true)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = title;
            Transform node = shape.transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            node.localScale = scale;
            Destroy(shape.GetComponent<Collider>());
            Renderer renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return node;
        }

        private static Transform Cube(string title, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            return Shape(title, PrimitiveType.Cube, parent, position, scale, material);
        }

        private static Transform Sphere(string title, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            return Shape(title, PrimitiveType.Sphere, parent, position, scale, material);
        }

        private static void Disc(string title, Transform parent, float radius, float y, float halfHeight, Material material)
        {
            Shape(title, PrimitiveType.Cylinder, parent, Vector3.up * y, new Vector3(radius * 2f, halfHeight, radius * 2f), material);
        }

        private static void Ring(string title, Transform parent, float radius, float y, int count, float width, Material material)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = 360f * i / count;
                Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                Vector3 position = rotation * Vector3.forward * radius + Vector3.up * y;
                Transform marker = Shape(title, PrimitiveType.Cube, parent, position, new Vector3(width * 2.5f, 0.03f, width), material, false);
                marker.localRotation = rotation;
            }
        }

        private static void Bar(string title, Transform parent, Vector3 from, Vector3 to, float width, Material material, bool shadow = true)
        {
            Vector3 direction = to - from;
            Transform bar = Shape(title, PrimitiveType.Cube, parent, (from + to) * 0.5f,
                new Vector3(width, direction.magnitude, width), material, shadow);
            bar.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
        }

        private static float Range(System.Random random, float min, float max)
        {
            return Mathf.Lerp(min, max, (float)random.NextDouble());
        }
    }
}
