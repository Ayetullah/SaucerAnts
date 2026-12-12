using UnityEngine;
using static SaucerAnts.AntPassageLevels;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private static Color32[] ReadConceptArt(FigureTheme theme)
        {
            var pixels = new Color32[PictureResolution * PictureResolution];
            for (int y = 0; y < PictureResolution; y++)
                for (int x = 0; x < PictureResolution; x++)
                {
                    Vector2 p = new((x + .5f) / PictureResolution, (y + .5f) / PictureResolution);
                    pixels[y * PictureResolution + x] = ConceptAt(theme, p);
                }
            return pixels;
        }

        private static Color ConceptAt(FigureTheme theme, Vector2 p)
        {
            uint paint = theme switch
            {
                FigureTheme.Cottage => CottageAt(p),
                FigureTheme.Strawberry => StrawberryAt(p),
                FigureTheme.Lighthouse => LighthouseAt(p),
                FigureTheme.Pizza => PizzaAt(p),
                FigureTheme.Rocket => RocketAt(p),
                FigureTheme.Cupcake => CupcakeAt(p),
                FigureTheme.Gift => GiftAt(p),
                FigureTheme.Camera => CameraAt(p),
                FigureTheme.Sailboat => SailboatAt(p),
                FigureTheme.MushroomHouse => MushroomHouseAt(p),
                _ => 0
            };
            return paint == 0 ? Color.clear : Hex(paint);
        }

        private static uint CottageAt(Vector2 p)
        {
            if (BoxAt(p, .634f, .648f, .728f, .848f)) return 0xA46442u;
            if (TriangleAt(p, new(.122f, .584f), new(.500f, .889f), new(.878f, .584f)))
                return p.y < .622f ? 0xAD4C3Cu : p.x < .5f ? 0xE97C55u : 0xD86041u;
            if (BoxAt(p, .156f, .182f, .844f, .233f)) return 0x80654Bu;
            if (BoxAt(p, .428f, .226f, .574f, .474f))
                return OvalAt(p, .544f, .346f, .012f, .012f) ? 0xFADE8Fu : 0x7E4B35u;
            if (BoxAt(p, .255f, .378f, .393f, .514f) || BoxAt(p, .607f, .378f, .745f, .514f))
                return Mathf.Abs(p.x - (p.x < .5f ? .324f : .676f)) < .014f || Mathf.Abs(p.y - .445f) < .014f
                    ? 0x6D442Eu : 0xB7E5EEu;
            return BoxAt(p, .197f, .221f, .803f, .602f) ? 0xFBE1A9u : 0;
        }

        private static uint StrawberryAt(Vector2 p)
        {
            if (OvalAt(p, .49f, .80f, .056f, .105f) ||
                TriangleAt(p, new(.25f, .76f), new(.47f, .72f), new(.49f, .84f)) ||
                TriangleAt(p, new(.74f, .77f), new(.53f, .70f), new(.49f, .81f)))
                return p.x < .505f ? 0x569649u : 0x317247u;
            float radius = Mathf.Lerp(.075f, .28f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .62f, p.y)));
            if (!OvalAt(p, .5f, .511f, .31f, .35f) || Mathf.Abs(p.x - .5f) > radius) return 0;
            Vector2 seed = new(Mathf.Repeat(p.x * 10 + (Mathf.Floor(p.y * 11) % 2) * .5f, 1) - .5f,
                Mathf.Repeat(p.y * 11, 1) - .5f);
            if ((seed.x * 1.8f) * (seed.x * 1.8f) + seed.y * seed.y < .050f) return 0xFFE0A0u;
            return p.x < .49f ? 0xEF6C62u : 0xCE404Eu;
        }

        private static uint LighthouseAt(Vector2 p)
        {
            if (TriangleAt(p, new(.313f, .761f), new(.501f, .901f), new(.690f, .761f))) return 0xB74642u;
            if (BoxAt(p, .366f, .641f, .634f, .768f))
                return Mathf.Abs(p.x - .5f) < .018f || p.y < .663f ? 0x334B58u : 0xFFE49Au;
            if (BoxAt(p, .330f, .611f, .670f, .651f)) return 0x5C5763u;
            if (BoxAt(p, .282f, .177f, .718f, .222f)) return 0x536771u;
            if (p.y < .215f || p.y > .613f || Mathf.Abs(p.x - .5f) > Mathf.Lerp(.162f, .108f, (p.y - .215f) / .398f))
                return 0;
            if (BoxAt(p, .471f, .222f, .529f, .303f)) return 0x384950u;
            return p.y is > .334f and < .412f or > .491f and < .563f ? 0xE38472u : 0xFAEFD6u;
        }

        private static uint PizzaAt(Vector2 p)
        {
            if (!TriangleAt(p, new(.156f, .715f), new(.846f, .715f), new(.502f, .123f)) &&
                !(p.y > .715f && OvalAt(p, .501f, .706f, .346f, .151f))) return 0;
            if (p.y >= .70f) return p.y > .752f ? 0xE6B46Au : 0xC98448u;
            if (OvalAt(p, .388f, .603f, .058f, .049f) || OvalAt(p, .636f, .614f, .062f, .051f) ||
                OvalAt(p, .532f, .455f, .051f, .044f) || OvalAt(p, .485f, .312f, .040f, .032f))
                return 0xBF4D4Bu;
            return p.x < .51f ? 0xFFE199u : 0xF1BB5Cu;
        }

        private static uint RocketAt(Vector2 p)
        {
            if (OvalAt(p, .50f, .613f, .086f, .092f))
                return OvalAt(p, .50f, .613f, .061f, .067f) ? 0x7FD5E9u : 0x354F68u;
            if (OvalAt(p, .50f, .571f, .156f, .321f))
                return p.y > .745f || p.y < .346f ? 0xD95255u : p.x < .5f ? 0xEEEEE1u : 0xCAD5D6u;
            if (TriangleAt(p, new(.344f, .486f), new(.222f, .284f), new(.397f, .322f)) ||
                TriangleAt(p, new(.656f, .486f), new(.778f, .284f), new(.603f, .322f))) return 0xB73845u;
            if (TriangleAt(p, new(.428f, .286f), new(.572f, .286f), new(.5f, .088f)))
                return Mathf.Abs(p.x - .5f) < .025f && p.y > .154f ? 0xFFF0A0u : 0xF59748u;
            return 0;
        }

        private static uint CupcakeAt(Vector2 p)
        {
            if (OvalAt(p, .50f, .790f, .068f, .079f)) return p.x < .495f ? 0xE76C79u : 0xB83F58u;
            if (OvalAt(p, .50f, .678f, .174f, .113f) ||
                OvalAt(p, .50f, .567f, .269f, .120f) || OvalAt(p, .50f, .457f, .332f, .107f))
                return p.y is > .544f and < .580f or > .653f and < .684f ? 0xD692B2u : 0xFCE2EBu;
            if (p.y < .178f || p.y > .445f || Mathf.Abs(p.x - .5f) > Mathf.Lerp(.234f, .306f, (p.y - .178f) / .267f))
                return 0;
            return Mathf.Repeat(p.x * 16, 1) > .67f ? 0xA57753u : 0xE7BA81u;
        }

        private static uint GiftAt(Vector2 p)
        {
            if (OvalAt(p, .403f, .776f, .119f, .073f) || OvalAt(p, .598f, .776f, .119f, .073f))
                return OvalAt(p, .397f, .778f, .052f, .030f) || OvalAt(p, .604f, .778f, .052f, .030f) ? 0xB77A31u : 0xF6CC70u;
            if (BoxAt(p, .146f, .587f, .854f, .733f) || BoxAt(p, .182f, .197f, .818f, .603f))
            {
                if (Mathf.Abs(p.x - .5f) < .064f || Mathf.Abs(p.y - .425f) < .050f) return 0xFFDB83u;
                return p.y > .602f ? 0xE67B7Eu : p.x < .50f ? 0xD95863u : 0xB44357u;
            }
            return 0;
        }

        private static uint CameraAt(Vector2 p)
        {
            float lens = Vector2.Distance(p, new Vector2(.51f, .48f));
            if (lens < .086f) return p.x < .49f && p.y > .48f ? 0x82C3D5u : 0x315A77u;
            if (lens < .158f) return lens < .117f ? 0x172D4Au : 0x91A8B5u;
            if (BoxAt(p, .193f, .580f, .332f, .653f)) return 0xF9DA96u;
            if (BoxAt(p, .309f, .685f, .619f, .774f) || BoxAt(p, .128f, .635f, .866f, .701f)) return 0x7F929Bu;
            return BoxAt(p, .111f, .264f, .887f, .670f) ? p.x > .750f ? 0x466271u : 0x5A7585u : 0;
        }

        private static uint SailboatAt(Vector2 p)
        {
            if (TriangleAt(p, new(.479f, .817f), new(.479f, .358f), new(.152f, .358f))) return 0xF6E8C5u;
            if (TriangleAt(p, new(.520f, .739f), new(.520f, .358f), new(.811f, .358f))) return 0xEC9B70u;
            if (BoxAt(p, .481f, .30f, .520f, .849f)) return 0x77553Fu;
            if (p.y is > .163f and < .333f && Mathf.Abs(p.x - .50f) < Mathf.Lerp(.259f, .385f, (p.y - .163f) / .17f))
                return p.y > .286f ? 0xBC7951u : 0x86573Eu;
            return 0;
        }

        private static uint MushroomHouseAt(Vector2 p)
        {
            if (p.y > .486f && OvalAt(p, .50f, .493f, .37f, .345f))
            {
                if (OvalAt(p, .370f, .619f, .053f, .054f) || OvalAt(p, .515f, .725f, .053f, .051f) ||
                    OvalAt(p, .650f, .582f, .066f, .053f)) return 0xFFF0CBu;
                return p.x < .50f ? 0xF58978u : 0xC95960u;
            }
            if (BoxAt(p, .446f, .177f, .556f, .331f) || OvalAt(p, .50f, .325f, .055f, .057f)) return 0x8A5743u;
            if (OvalAt(p, .366f, .389f, .043f, .043f) || OvalAt(p, .635f, .389f, .043f, .043f)) return 0x9FD4D8u;
            return BoxAt(p, .300f, .168f, .700f, .493f) ? 0xF8D8A3u : 0;
        }

        private static bool BoxAt(Vector2 p, float xMin, float yMin, float xMax, float yMax) =>
            p.x >= xMin && p.x <= xMax && p.y >= yMin && p.y <= yMax;

        private static bool OvalAt(Vector2 p, float x, float y, float rx, float ry)
        {
            Vector2 q = new((p.x - x) / rx, (p.y - y) / ry);
            return q.sqrMagnitude <= 1;
        }

        private static bool TriangleAt(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float ab = Cross(b - a, p - a), bc = Cross(c - b, p - b), ca = Cross(a - c, p - c);
            return ab >= 0 && bc >= 0 && ca >= 0 || ab <= 0 && bc <= 0 && ca <= 0;

            static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
        }
    }
}
