using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private sealed partial class AnimalModel
        {
            internal void BuildEarly(int specimen)
            {
                switch (specimen)
                {
                    case 0: EarlyLizard(); break;
                    case 1: EarlySpider(); break;
                    case 2: EarlyFrog(); break;
                    case 3: EarlyBeetle(false); break;
                    case 4: EarlyMantis(); break;
                    case 5: EarlyScorpion(); break;
                    case 6: EarlyCentipede(); break;
                    case 7: EarlyAntlion(); break;
                    case 8: EarlyWasp(); break;
                    case 9: EarlyShrew(); break;
                    case 10: EarlyHedgehog(); break;
                    case 11: EarlyRobin(); break;
                    case 12: EarlyBeetle(true); break;
                    case 13: EarlyHopper(false); break;
                    case 14: EarlyHopper(true); break;
                    case 15: EarlyEarwig(); break;
                    case 16: EarlyRoach(); break;
                    case 17: EarlyCicada(); break;
                    case 18: EarlyButterfly(); break;
                    case 19: EarlyDragonfly(); break;
                }
            }

            private void EarlySmile(float x, float y, float z, float width)
            {
                Tube(Hex(0x272237), width * .095f, new(x - width * .5f, y + width * .09f, z),
                    new(x - width * .23f, y - width * .09f, z + .022f),
                    new(x + width * .19f, y - width * .10f, z + .023f), new(x + width * .5f, y + width * .13f, z));
            }

            private void EarlyFace(float x, float y, float z, float scale)
            {
                Eye(x - .21f * scale, y + .095f * scale, z, .15f * scale);
                Eye(x + .21f * scale, y + .095f * scale, z, .15f * scale);
                EarlySmile(x, y - .14f * scale, z + .04f, .26f * scale);
            }

            private void EarlyFeelers(float y, Color stem, Color tip, float span, float height)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Tube(stem, .032f, new(side * .15f, y - .09f, .08f),
                        new(side * span * .69f, y + height * .48f, .09f), new(side * span, y + height, .13f));
                    Oval(side * span, y + height, .13f, .054f, .056f, .057f, tip);
                }
            }

            private void EarlyLizard()
            {
                Color leaf = Hex(0x8BC941), forest = Hex(0x388F54), toe = Hex(0xB3E353), pale = Hex(0xE5F397);
                Limb(new(-.33f, -.19f, -.02f), new(-.68f, -.49f, -.04f), .18f, .125f, forest);
                Limb(new(-.68f, -.49f, -.04f), new(-.54f, -.76f, -.02f), .126f, .087f, leaf);
                Limb(new(-.54f, -.76f, -.02f), new(-.13f, -.77f, .02f), .087f, .053f, leaf);
                Limb(new(-.13f, -.77f, .02f), new(.24f, -.61f, .06f), .053f, .018f, toe);
                Oval(-.12f, .01f, .07f, .31f, .53f, .22f, leaf, -54);
                Oval(.03f, .07f, .25f, .195f, .37f, .096f, pale, -54);
                Oval(.38f, .34f, .13f, .39f, .27f, .27f, leaf, 19);
                Oval(.52f, .25f, .32f, .27f, .14f, .13f, toe, 10);
                Eye(.27f, .47f, .36f, .125f);
                Eye(.56f, .49f, .34f, .134f);
                EarlySmile(.56f, .23f, .433f, .26f);
                Oval(.67f, .31f, .433f, .027f, .024f, .015f, forest);
                Oval(-.30f, .105f, .250f, .065f, .075f, .042f, forest, -26);
                Oval(-.16f, -.088f, .280f, .050f, .044f, .036f, forest);
                EarlyGeckoFoot(new(.05f, .20f, -.02f), new(-.16f, .43f, -.03f), new(-.45f, .40f, .00f), -1, forest, toe);
                EarlyGeckoFoot(new(.22f, .10f, .04f), new(.43f, -.20f, .015f), new(.62f, -.13f, .07f), 1, forest, toe);
                EarlyGeckoFoot(new(-.33f, -.06f, .00f), new(-.54f, .07f, -.04f), new(-.75f, -.12f, .04f), -1, forest, toe);
                EarlyGeckoFoot(new(-.28f, -.25f, .025f), new(-.04f, -.43f, .01f), new(.19f, -.29f, .07f), 1, forest, toe);
            }

            private void EarlyGeckoFoot(Vector3 hip, Vector3 elbow, Vector3 foot, int side, Color limb, Color toe)
            {
                Limb(hip, elbow, .095f, .063f, limb);
                Limb(elbow, foot, .067f, .057f, limb);
                for (int finger = -1; finger <= 1; finger++)
                {
                    var tip = foot + new Vector3(side * (.14f - .018f * Mathf.Abs(finger)), finger * .067f, .012f);
                    Limb(foot, tip, .037f, .030f, toe);
                    Oval(tip.x, tip.y, tip.z, .038f, .037f, .028f, toe);
                }
            }

            private void EarlySpider()
            {
                Color plum = Hex(0x745FAF), midnight = Hex(0x514179), foot = Hex(0x9881D3);
                for (int side = -1; side <= 1; side += 2)
                    for (int leg = 0; leg < 4; leg++)
                    {
                        Vector3 hip = new(side * .22f, .27f - leg * .148f, -.02f);
                        Vector3 knee = new(side * (.68f + .045f * (2 - Mathf.Abs(leg - 1))), .55f - leg * .30f, .01f);
                        Vector3 tip = new(side * (.84f + (leg == 1 || leg == 2 ? .085f : 0)), .47f - leg * .36f, .058f);
                        Limb(hip, knee, .085f, .058f, plum);
                        Limb(knee, tip, .060f, .032f, midnight);
                        Oval(tip.x, tip.y, tip.z, .060f, .049f, .048f, foot, side * 25);
                    }
                Oval(0, -.24f, .04f, .405f, .416f, .265f, midnight);
                Oval(0, -.37f, .237f, .26f, .188f, .085f, plum);
                Oval(0, .175f, .21f, .385f, .322f, .224f, plum);
                EarlyFace(0, .19f, .424f, 1f);
                Oval(-.28f, .104f, .400f, .074f, .043f, .027f, Hex(0xEF9AD0));
                Oval(.28f, .104f, .400f, .074f, .043f, .027f, Hex(0xEF9AD0));
            }

            private void EarlyFrog()
            {
                Color leaf = Hex(0x73C43F), deep = Hex(0x41935A), belly = Hex(0xDCEB8F);
                Oval(0, -.27f, .09f, .49f, .42f, .24f, leaf);
                Oval(0, -.35f, .273f, .317f, .27f, .120f, belly);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .50f, -.35f, .015f, .278f, .223f, .172f, deep, side * -35);
                    Oval(side * .57f, -.56f, .10f, .252f, .104f, .112f, leaf, side * -15);
                    Oval(side * .36f, -.42f, .235f, .10f, .24f, .095f, leaf, side * 17);
                    for (int toe = 0; toe < 3; toe++)
                        Oval(side * (.44f + toe * .127f), -.63f + toe * .013f, .18f, .086f, .066f, .063f, leaf);
                    Oval(side * .32f, .34f, .13f, .233f, .245f, .205f, leaf);
                }
                Oval(0, .14f, .13f, .583f, .324f, .258f, leaf);
                Eye(-.31f, .35f, .345f, .168f);
                Eye(.31f, .35f, .345f, .168f);
                EarlySmile(0, .09f, .381f, .57f);
                Oval(-.402f, .113f, .329f, .098f, .056f, .049f, Hex(0xFFC097));
                Oval(.402f, .113f, .329f, .098f, .056f, .049f, Hex(0xFFC097));
            }

            private void EarlyBeetle(bool ladybug)
            {
                Color shell = Hex(ladybug ? 0xF65B4Eu : 0x43A7AEu);
                Color head = Hex(ladybug ? 0x45334Au : 0x276565u);
                Color seam = Hex(ladybug ? 0x743D4Du : 0x194F66u);
                Oval(0, -.16f, -.01f, .52f, .61f, .215f, head);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float y = .19f - leg * .287f;
                        Tube(head, .055f, new(side * .30f, y, -.02f),
                            new(side * (.61f + leg * .025f), y - .04f, .01f), new(side * .73f, y - .20f, .035f));
                    }
                    Oval(side * .198f, -.205f, .195f, .312f, .51f, .20f, shell, side * 6);
                }
                if (ladybug)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Oval(side * .256f, .064f, .349f, .104f, .102f, .044f, head);
                        Oval(side * .358f, -.24f, .358f, .103f, .111f, .055f, head);
                        Oval(side * .153f, -.427f, .360f, .108f, .092f, .046f, head);
                    }
                    EarlyFeelers(.55f, head, shell, .28f, .20f);
                }
                else
                {
                    Tube(seam, .032f, new(0, .22f, .36f), new(0, -.19f, .357f), new(0, -.64f, .28f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Limb(new(side * .16f, .42f, .095f), new(side * .34f, .65f, .12f), .104f, .077f, head);
                        Limb(new(side * .34f, .65f, .12f), new(side * .21f, .80f, .14f), .080f, .032f, head);
                    }
                }
                Oval(0, .353f, .198f, .344f, .237f, .2f, head);
                EarlyFace(0, .36f, .376f, .76f);
            }

            private void EarlyMantis()
            {
                Color leaf = Hex(0x76C347), stem = Hex(0x438B54), pale = Hex(0xB9E16A);
                Oval(0, -.39f, .06f, .30f, .447f, .20f, leaf);
                Oval(0, -.28f, .237f, .182f, .35f, .076f, pale);
                Limb(new(0, -.26f, .05f), new(0, .37f, .085f), .166f, .132f, leaf);
                for (int side = -1; side <= 1; side += 2)
                {
                    Tube(stem, .056f, new(side * .18f, -.19f, -.04f), new(side * .50f, -.39f, .00f),
                        new(side * .64f, -.64f, .038f));
                    Tube(stem, .060f, new(side * .19f, -.35f, -.02f), new(side * .38f, -.62f, .01f),
                        new(side * .63f, -.73f, .03f));
                    Limb(new(side * .102f, .13f, .12f), new(side * .46f, -.02f, .14f), .102f, .11f, stem);
                    Limb(new(side * .46f, -.02f, .14f), new(side * .63f, .43f, .17f), .113f, .068f, leaf);
                    Limb(new(side * .63f, .43f, .17f), new(side * .43f, .48f, .182f), .073f, .023f, pale);
                }
                EarlyFeelers(.57f, stem, pale, .40f, .23f);
                Oval(0, .458f, .16f, .35f, .24f, .185f, leaf);
                EarlyFace(0, .47f, .329f, .96f);
            }

            private void EarlyScorpion()
            {
                Color amber = Hex(0xE4A35E), rust = Hex(0xA65A43), gold = Hex(0xF8C879);
                Limb(new(.07f, -.31f, -.06f), new(.16f, -.65f, -.07f), .187f, .141f, rust);
                Limb(new(.16f, -.65f, -.07f), new(.46f, -.70f, -.06f), .142f, .11f, rust);
                Limb(new(.46f, -.70f, -.06f), new(.64f, -.47f, .02f), .113f, .085f, amber);
                Limb(new(.64f, -.47f, .02f), new(.59f, -.22f, .11f), .086f, .073f, amber);
                Limb(new(.59f, -.22f, .11f), new(.50f, -.34f, .17f), .080f, .021f, rust);
                Oval(0, -.183f, .073f, .342f, .406f, .208f, amber);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int leg = 0; leg < 4; leg++)
                    {
                        float y = .108f - .123f * leg;
                        Tube(rust, .047f, new(side * .243f, y, -.019f),
                            new(side * (.467f + leg * .029f), y - .056f, .026f),
                            new(side * (.52f + leg * .029f), y - .168f, .027f));
                    }
                    Tube(amber, .073f, new(side * .21f, .23f, .036f), new(side * .54f, .27f, .038f),
                        new(side * .69f, .452f, .11f));
                    Oval(side * .69f, .482f, .14f, .14f, .155f, .115f, amber);
                    Limb(new(side * .76f, .49f, .15f), new(side * .79f, .75f, .17f), .087f, .037f, gold);
                    Limb(new(side * .62f, .51f, .15f), new(side * .57f, .69f, .17f), .069f, .042f, gold);
                }
                Oval(0, .19f, .177f, .313f, .258f, .192f, amber);
                EarlyFace(0, .22f, .348f, .80f);
            }

            private void EarlyCentipede()
            {
                Color dark = Hex(0xB55839), sun = Hex(0xF19C51), head = Hex(0xF7B456);
                for (int ring = 0; ring < 8; ring++)
                {
                    float t = ring / 7f;
                    float x = -.53f + t * .91f;
                    float y = .06f - Mathf.Sin(t * Mathf.PI * 1.06f) * .405f;
                    float size = Mathf.Lerp(.245f, .125f, t);
                    Tube(dark, .042f, new(x - .045f, y, -.03f),
                        new(x - .08f, y - size * .81f, .04f), new(x - .16f, y - size - .07f, .07f));
                    Tube(dark, .041f, new(x + .052f, y - .02f, -.02f),
                        new(x + .065f, y + size * .74f, -.02f), new(x + .17f, y + size + .068f, .04f));
                    Oval(x, y, .065f - t * .037f, size, size * .86f, size * .79f, ring % 2 == 0 ? sun : dark, -18 + t * 49);
                }
                Oval(-.50f, .233f, .15f, .332f, .257f, .225f, head, 22);
                Tube(dark, .034f, new(-.67f, .389f, .15f), new(-.79f, .586f, .17f), new(-.75f, .691f, .195f));
                Tube(dark, .034f, new(-.39f, .43f, .16f), new(-.31f, .61f, .17f), new(-.18f, .681f, .20f));
                EarlyFace(-.50f, .22f, .344f, .87f);
            }

            private void EarlyAntlion()
            {
                Color clay = Hex(0xAF795E), almond = Hex(0xE0AB69), cream = Hex(0xF5CB88);
                Oval(0, -.267f, .052f, .452f, .412f, .238f, clay);
                for (int ring = 0; ring < 4; ring++)
                {
                    float width = .397f - ring * .048f;
                    Oval(0, -.121f - ring * .134f, .15f, width, .126f, .16f - ring * .012f, almond);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float y = .088f - leg * .155f;
                        Tube(clay, .065f, new(side * .26f, y, -.04f), new(side * .50f, y, .012f),
                            new(side * .60f, y - .15f, .052f));
                    }
                    Limb(new(side * .23f, .295f, .10f), new(side * .36f, .515f, .17f), .093f, .064f, clay);
                    Limb(new(side * .36f, .515f, .17f), new(side * .20f, .733f, .19f), .067f, .022f, cream);
                    Limb(new(side * .36f, .515f, .17f), new(side * .255f, .557f, .21f), .041f, .018f, cream);
                }
                Oval(0, .217f, .169f, .339f, .24f, .177f, almond);
                EarlyFace(0, .22f, .328f, .76f);
            }

            private void EarlyWasp()
            {
                Color charcoal = Hex(0x4F404D), amber = Hex(0xF9BC48), ivory = Hex(0xBCDEF2);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .407f, .17f, -.06f, .23f, .48f, .08f, ivory, side * -57);
                    Oval(side * .378f, -.119f, -.08f, .148f, .335f, .07f, Hex(0x97BFD9), side * -112);
                    Tube(Hex(0xF0F3EF), .024f, new(side * .17f, .081f, .005f),
                        new(side * .55f, .225f, .004f), new(side * .74f, .348f, .018f));
                }
                Oval(0, -.30f, .132f, .32f, .408f, .224f, amber);
                Oval(0, -.225f, .293f, .271f, .103f, .085f, charcoal);
                Oval(0, -.466f, .292f, .218f, .096f, .071f, charcoal);
                Limb(new(0, -.584f, .101f), new(0, -.762f, .128f), .090f, .016f, charcoal);
                Oval(0, .01f, .158f, .226f, .224f, .166f, charcoal);
                EarlyFeelers(.504f, charcoal, amber, .30f, .22f);
                Oval(0, .29f, .20f, .344f, .286f, .2f, amber);
                EarlyFace(0, .31f, .384f, .98f);
            }

            private void EarlyShrew()
            {
                Color cocoa = Hex(0x9F735D), cream = Hex(0xECD1A5), pink = Hex(0xCC9795);
                Limb(new(-.53f, -.26f, -.02f), new(-.79f, -.44f, .01f), .086f, .065f, cocoa);
                Limb(new(-.79f, -.44f, .01f), new(-.91f, -.24f, .05f), .066f, .029f, pink);
                Oval(-.24f, -.18f, .052f, .47f, .382f, .25f, cocoa, 22);
                Oval(-.15f, -.36f, .193f, .433f, .21f, .128f, cream, 7);
                Oval(-.37f, -.49f, .115f, .19f, .10f, .11f, pink, 7);
                Oval(.255f, -.44f, .17f, .171f, .10f, .096f, pink, -5);
                Oval(.183f, .096f, .192f, .385f, .34f, .248f, cocoa, -18);
                Oval(.009f, .358f, .194f, .157f, .174f, .111f, cocoa, 23);
                Oval(.012f, .373f, .277f, .091f, .111f, .055f, pink, 23);
                Oval(.36f, .34f, .150f, .122f, .143f, .074f, cocoa, -28);
                Oval(.486f, .005f, .31f, .376f, .158f, .164f, cream, -14);
                Eye(.282f, .179f, .413f, .143f);
                Eye(.489f, .181f, .353f, .088f);
                Oval(.792f, -.073f, .366f, .115f, .09f, .091f, Hex(0x684B50), -18);
                EarlySmile(.511f, -.046f, .453f, .229f);
            }

            private void EarlyHedgehog()
            {
                Color umber = Hex(0x886052), honey = Hex(0xD79D6C), cream = Hex(0xEFD0A4);
                var spineCenter = new Vector2(-.24f, -.06f);
                for (int quill = 0; quill < 14; quill++)
                {
                    float angle = Mathf.Lerp(32, 223, quill / 13f) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 root = spineCenter + Vector2.Scale(direction, new Vector2(.48f, .44f));
                    Vector2 tip = root + direction * (quill % 2 == 0 ? .230f : .180f);
                    Limb(new(root.x, root.y, -.032f), new(tip.x, tip.y, .012f), .142f, .027f, umber);
                }
                Oval(-.19f, -.089f, .025f, .602f, .503f, .272f, umber, 9);
                for (int quill = 0; quill < 8; quill++)
                {
                    float angle = Mathf.Lerp(40, 203, quill / 7f) * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 center = spineCenter + Vector2.Scale(direction, new Vector2(.44f, .38f));
                    Oval(center.x, center.y, .205f, .085f, .172f, .09f, honey, angle * Mathf.Rad2Deg - 90);
                }
                Oval(-.33f, -.54f, .157f, .205f, .10f, .099f, honey, 8);
                Oval(.30f, -.52f, .217f, .198f, .095f, .095f, honey);
                Oval(.232f, -.161f, .206f, .47f, .355f, .244f, cream, -19);
                Oval(.12f, .178f, .272f, .151f, .158f, .103f, honey, 17);
                Oval(.13f, .18f, .35f, .090f, .102f, .051f, Hex(0xEDB29C), 17);
                Oval(.522f, -.213f, .316f, .304f, .132f, .149f, cream, -14);
                Oval(.775f, -.277f, .378f, .121f, .098f, .085f, Hex(0x604751), -15);
                Eye(.38f, -.071f, .427f, .127f);
                EarlySmile(.512f, -.273f, .449f, .234f);
            }

            private void EarlyRobin()
            {
                Color russet = Hex(0xB87B57), brick = Hex(0xE56445), oldGold = Hex(0xEAAB51);
                Oval(-.515f, -.225f, -.013f, .15f, .383f, .105f, russet, 62);
                Oval(-.56f, -.24f, .031f, .111f, .304f, .096f, russet, 85);
                Oval(-.059f, -.146f, .091f, .454f, .475f, .253f, russet, -12);
                Oval(.184f, -.244f, .231f, .379f, .327f, .181f, Hex(0xF3DCB0), -23);
                Oval(.186f, .02f, .294f, .369f, .312f, .171f, brick, -24);
                Oval(-.26f, -.14f, .281f, .242f, .344f, .135f, russet, -55);
                Oval(-.34f, -.21f, .352f, .079f, .231f, .073f, Hex(0xD19C72), -55);
                Oval(.274f, .248f, .175f, .356f, .299f, .225f, russet, 12);
                Oval(.375f, .199f, .321f, .248f, .219f, .128f, brick, -18);
                Eye(.407f, .288f, .396f, .146f);
                Limb(new(.50f, .184f, .284f), new(.769f, .161f, .316f), .115f, .029f, oldGold);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = -.008f + side * .158f;
                    Limb(new(x, -.49f, .087f), new(x + .045f, -.671f, .115f), .066f, .061f, oldGold);
                    Oval(x + .108f, -.675f, .15f, .125f, .061f, .068f, oldGold, 7);
                }
            }

            private void EarlyHopper(bool cricket)
            {
                Color shell = Hex(cricket ? 0x8E714Eu : 0x85BC50u);
                Color legs = Hex(cricket ? 0x61484Au : 0x37895Du);
                Color wing = Hex(cricket ? 0xB59469u : 0xB4DB69u);
                float hip = cricket ? -.38f : -.28f;
                Oval(-.12f, -.211f, .055f, cricket ? .39f : .50f, .286f, .24f, shell, 20);
                Oval(.180f, -.051f, .113f, .263f, .28f, .192f, shell, -25);
                Oval(-.23f, -.197f, .238f, cricket ? .355f : .437f, .155f, .10f, wing, 22);
                Oval(-.251f, -.228f, .291f, .305f, .082f, .046f, shell, 22);
                Limb(new(hip, -.176f, .215f), new(-.660f, -.066f, .242f), .126f, .111f, legs);
                Limb(new(-.660f, -.066f, .242f), new(-.489f, -.523f, .207f), .101f, .062f, legs);
                Limb(new(-.489f, -.523f, .207f), new(-.713f, -.573f, .17f), .062f, .033f, shell);
                Tube(legs, .054f, new(.075f, -.15f, .22f), new(.232f, -.39f, .245f), new(.395f, -.477f, .18f));
                Tube(legs, .047f, new(.255f, -.088f, .087f), new(.438f, -.264f, .08f), new(.583f, -.30f, .10f));
                Oval(.402f, .142f, .165f, .313f, .283f, .234f, shell, -17);
                Oval(.514f, .062f, .328f, .204f, .128f, .101f, wing, -11);
                float antennaHeight = cricket ? .71f : .50f;
                Tube(legs, .033f, new(.32f, .311f, .176f), new(.20f, .44f, .172f), new(-.01f, antennaHeight, .154f));
                Tube(legs, .034f, new(.536f, .29f, .17f), new(.593f, .441f, .16f),
                    new(cricket ? .82f : .69f, antennaHeight + .03f, .174f));
                Eye(.357f, .203f, .385f, .158f);
                Eye(.583f, .197f, .337f, .101f);
                EarlySmile(.515f, .014f, .414f, .21f);
                if (cricket)
                {
                    Oval(-.498f, -.317f, .091f, .213f, .097f, .113f, shell, 26);
                    Limb(new(-.451f, -.30f, .041f), new(-.741f, -.388f, .068f), .070f, .024f, legs);
                }
            }

            private void EarlyEarwig()
            {
                Color brown = Hex(0x9D6148), clay = Hex(0xC17F58), mustard = Hex(0xE8AD64);
                Oval(0, -.13f, .065f, .344f, .506f, .196f, brown, 9);
                for (int band = 0; band < 4; band++)
                    Oval(-.008f - band * .021f, -.054f - band * .124f, .205f, .315f - band * .035f,
                        .102f, .082f, band % 2 == 0 ? clay : brown, 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float y = .243f - leg * .18f;
                        Tube(brown, .054f, new(side * .254f, y, .00f), new(side * .477f, y + .043f, .02f),
                            new(side * (.61f - leg * .018f), y - .128f, .07f));
                    }
                    Limb(new(-.09f + side * .096f, -.489f, .051f), new(-.09f + side * .285f, -.696f, .087f),
                        .092f, .063f, brown);
                    Limb(new(-.09f + side * .285f, -.696f, .087f), new(-.08f + side * .151f, -.90f, .123f),
                        .067f, .024f, mustard);
                }
                EarlyFeelers(.507f, brown, mustard, .368f, .244f);
                Oval(0, .29f, .186f, .323f, .251f, .186f, clay);
                EarlyFace(0, .30f, .35f, .86f);
            }

            private void EarlyRoach()
            {
                Color sienna = Hex(0xB97447), wing = Hex(0xD79B64), dark = Hex(0x744B46);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float y = .19f - .234f * leg;
                        Tube(dark, .059f, new(side * .329f, y, .00f),
                            new(side * (.58f + leg * .032f), y + .053f, .022f),
                            new(side * (.67f + leg * .049f), y - .163f, .053f));
                    }
                    Tube(dark, .04f, new(side * .157f, .441f, .099f), new(side * .33f, .644f, .085f),
                        new(side * .57f, .751f, .086f), new(side * .751f, .778f, .105f));
                }
                Oval(0, -.17f, .068f, .49f, .588f, .235f, sienna);
                Oval(-.18f, -.23f, .225f, .288f, .47f, .157f, wing, 8);
                Oval(.19f, -.226f, .233f, .285f, .47f, .161f, sienna, -8);
                Tube(dark, .021f, new(0, .103f, .372f), new(0, -.19f, .37f), new(.038f, -.628f, .299f));
                Oval(0, .24f, .193f, .4f, .278f, .200f, wing);
                Oval(0, .366f, .246f, .288f, .212f, .178f, sienna);
                EarlyFace(0, .366f, .402f, .75f);
            }

            private void EarlyCicada()
            {
                Color spruce = Hex(0x549E79), tear = Hex(0xB0D8AE), pale = Hex(0xD5EDC2), vein = Hex(0x72A99B);
                Oval(0, -.222f, .05f, .34f, .453f, .195f, spruce);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .388f, -.165f, .055f, .257f, .575f, .112f, tear, side * 26);
                    Tube(vein, .024f, new(side * .231f, .179f, .153f), new(side * .408f, -.139f, .170f),
                        new(side * .612f, -.624f, .124f));
                    Tube(pale, .020f, new(side * .390f, -.134f, .168f), new(side * .601f, -.316f, .124f));
                    Tube(pale, .020f, new(side * .453f, -.279f, .165f), new(side * .382f, -.477f, .151f));
                }
                Oval(0, .025f, .186f, .291f, .303f, .148f, spruce);
                Oval(0, .314f, .19f, .413f, .248f, .19f, tear);
                Eye(-.322f, .344f, .334f, .144f);
                Eye(.322f, .344f, .334f, .144f);
                EarlySmile(0, .238f, .383f, .31f);
                EarlyFeelers(.505f, spruce, tear, .247f, .13f);
            }

            private void EarlyButterfly()
            {
                Color orchid = Hex(0x9C65C2), berry = Hex(0x704993), apricot = Hex(0xF0AB72), pale = Hex(0xF9DEBD);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .493f, -.252f, .012f, .372f, .391f, .114f, berry, side * 17);
                    Oval(side * .494f, -.204f, .097f, .285f, .291f, .084f, orchid, side * 17);
                    Oval(side * .462f, .225f, .018f, .336f, .572f, .139f, orchid, side * -40);
                    Oval(side * .537f, .31f, .12f, .223f, .354f, .095f, apricot, side * -40);
                    Oval(side * .627f, .437f, .173f, .102f, .113f, .065f, pale, side * -40);
                    Oval(side * .568f, -.314f, .162f, .114f, .123f, .053f, apricot);
                    Oval(side * .567f, -.299f, .204f, .061f, .072f, .032f, pale);
                }
                Oval(0, -.154f, .132f, .156f, .438f, .156f, berry);
                EarlyFeelers(.428f, berry, apricot, .306f, .29f);
                Oval(0, .278f, .232f, .258f, .218f, .156f, berry);
                EarlyFace(0, .28f, .375f, .67f);
            }

            private void EarlyDragonfly()
            {
                Color jade = Hex(0x53ABAA), deep = Hex(0x377689), ice = Hex(0xC1E7E2);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .504f, -.119f, -.009f, .159f, .531f, .083f, Hex(0x9CCCD4), side * 66);
                    Oval(side * .529f, .157f, .013f, .161f, .538f, .092f, ice, side * -72);
                    Tube(Hex(0x86B9C1), .022f, new(side * .160f, .055f, .089f), new(side * .542f, .173f, .106f),
                        new(side * .907f, .284f, .062f));
                    Tube(Hex(0xD6EEEA), .018f, new(side * .197f, -.014f, .080f), new(side * .561f, -.157f, .080f),
                        new(side * .858f, -.250f, .048f));
                }
                Limb(new(0, .011f, .083f), new(0, -.74f, .071f), .151f, .064f, jade);
                for (int band = 0; band < 5; band++)
                {
                    float t = band / 5f;
                    Oval(0, -.168f - .55f * t, .123f - .018f * t, Mathf.Lerp(.136f, .078f, t),
                        .045f, Mathf.Lerp(.108f, .067f, t), band % 2 == 0 ? deep : jade);
                }
                Oval(0, .143f, .165f, .238f, .24f, .157f, jade);
                Oval(0, .367f, .182f, .333f, .218f, .197f, jade);
                Eye(-.245f, .406f, .351f, .155f);
                Eye(.245f, .406f, .351f, .155f);
                EarlySmile(0, .279f, .377f, .258f);
            }
        }
    }
}
