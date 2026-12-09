using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private sealed partial class AnimalModel
        {
            internal void BuildLate(int specimen)
            {
                switch (specimen)
                {
                    case 20: Millipede(); break;
                    case 21: Snail(); break;
                    case 22: Slug(); break;
                    case 23: Woodlouse(); break;
                    case 24: Caterpillar(); break;
                    case 25: Silverfish(); break;
                    case 26: Harvestman(); break;
                    case 27: Tick(); break;
                    case 28: Termite(); break;
                    case 29: Glowworm(); break;
                    case 30: Swallow(); break;
                    case 31: Magpie(); break;
                    case 32: Wren(); break;
                    case 33: Mole(); break;
                    case 34: FieldMouse(); break;
                    case 35: Bat(); break;
                    case 36: Salamander(); break;
                    case 37: Tortoise(); break;
                    case 38: GarterSnake(); break;
                    case 39: Pangolin(); break;
                }
            }

            private void Millipede()
            {
                Color copper = Hex(0xE67342), amber = Hex(0xEF9255), feet = Hex(0xB04E48);
                for (int segment = 0; segment < 10; segment++)
                {
                    float angle = (-20 - segment * 24) * Mathf.Deg2Rad;
                    float x = Mathf.Cos(angle) * .56f, y = Mathf.Sin(angle) * .61f;
                    float taper = Mathf.Lerp(1, .70f, segment / 9f);
                    Oval(x, y, -.01f + .005f * (9 - segment), .247f * taper, .19f * taper, .22f * taper,
                        segment % 2 == 0 ? copper : amber, angle * Mathf.Rad2Deg);
                    for (int pair = 0; pair < 2; pair++)
                    {
                        float toe = angle + (pair == 0 ? -.104f : .104f);
                        Limb(new(x * .93f, y * .92f, -.065f),
                            new(Mathf.Cos(toe) * (.79f + .06f * taper), Mathf.Sin(toe) * (.8f + .07f * taper), -.045f),
                            .042f, .031f, feet);
                    }
                }
                Oval(.58f, .095f, .06f, .25f, .235f, .235f, amber, -14);
                Eye(.50f, .15f, .21f, .088f);
                Eye(.673f, .142f, .22f, .087f);
                Limb(new(.48f, .248f, .05f), new(.38f, .436f, .093f), .042f, .038f, copper);
                Limb(new(.65f, .257f, .03f), new(.73f, .445f, .087f), .042f, .038f, copper);
            }

            private void Snail()
            {
                Color foot = Hex(0x84BB75), shell = Hex(0xD86F45), spiral = Hex(0xF4B86E);
                Oval(.01f, -.442f, -.015f, .84f, .23f, .255f, foot, 4);
                Limb(new(.46f, -.39f, .04f), new(.65f, -.05f, .095f), .24f, .163f, foot);
                Oval(.637f, -.165f, .08f, .256f, .245f, .235f, foot, -16);
                Oval(-.25f, .015f, .04f, .535f, .54f, .333f, shell, 5);
                Oval(-.25f, .021f, .21f, .446f, .455f, .22f, Hex(0xE89358));
                var coil = new Vector3[25];
                for (int i = 0; i < coil.Length; i++)
                {
                    float portion = i / (float)(coil.Length - 1), angle = 1.1f + portion * 8.8f;
                    float radius = Mathf.Lerp(.394f, .05f, portion);
                    float rise = .21f + .217f * Mathf.Sqrt(1 - Mathf.Pow(radius / .455f, 2));
                    coil[i] = new Vector3(-.25f + radius * Mathf.Cos(angle), .023f + radius * Mathf.Sin(angle), rise);
                }
                Tube(spiral, .041f, coil);
                Limb(new(.56f, -.04f, .04f), new(.505f, .403f, .105f), .069f, .057f, foot);
                Limb(new(.74f, -.046f, .04f), new(.856f, .318f, .106f), .07f, .057f, foot);
                Oval(.505f, .401f, .105f, .082f, .09f, .083f, foot);
                Oval(.856f, .318f, .106f, .086f, .088f, .076f, foot);
                Eye(.503f, .409f, .15f, .066f);
                Eye(.855f, .334f, .15f, .066f);
                Tube(Hex(0x386F50), .023f, new(.568f, -.22f, .294f), new(.655f, -.257f, .315f), new(.745f, -.215f, .294f));
            }

            private void Slug()
            {
                Color skin = Hex(0xC278C2), mantle = Hex(0xDF92CC), dark = Hex(0x71377E);
                Limb(new(-.86f, -.36f, -.02f), new(.48f, -.28f, .026f), .088f, .27f, skin);
                Oval(-.10f, -.24f, .035f, .67f, .275f, .32f, skin, 7);
                Oval(-.194f, -.117f, .137f, .47f, .244f, .257f, mantle, 5);
                Oval(.56f, -.105f, .088f, .336f, .302f, .257f, mantle, -8);
                Limb(new(.447f, .089f, .08f), new(.348f, .543f, .123f), .078f, .059f, skin);
                Limb(new(.682f, .087f, .07f), new(.799f, .533f, .133f), .073f, .058f, skin);
                Oval(.348f, .543f, .123f, .09f, .09f, .08f, skin);
                Oval(.799f, .533f, .133f, .09f, .085f, .08f, skin);
                Eye(.348f, .556f, .17f, .069f);
                Eye(.799f, .545f, .18f, .069f);
                Limb(new(.742f, -.103f, .095f), new(.923f, .016f, .099f), .051f, .034f, skin);
                Tube(dark, .023f, new(.537f, -.123f, .325f), new(.622f, -.168f, .346f), new(.701f, -.121f, .322f));
            }

            private void Woodlouse()
            {
                Color shell = Hex(0x668DA4), apron = Hex(0x416582), limbs = Hex(0x466981);
                Oval(0, -.026f, -.03f, .50f, .77f, .262f, apron);
                for (int i = 0; i < 7; i++)
                {
                    float row = .30f - .15f * i;
                    float halfWidth = Mathf.Sqrt(1 - Mathf.Pow((row + .05f) / .85f, 2));
                    Oval(0, row, .081f + .01f * (6 - i), halfWidth * .51f, .162f, .245f,
                        i % 2 == 0 ? shell : Hex(0x769CB0));
                    for (int side = -1; side <= 1; side += 2)
                        Limb(new(side * halfWidth * .4f, row, -.1f),
                            new(side * (halfWidth * .52f + .083f), row - .07f, -.095f), .06f, .038f, limbs);
                }
                Oval(0, .534f, .083f, .407f, .264f, .271f, shell);
                Eye(-.142f, .57f, .31f, .104f);
                Eye(.142f, .57f, .31f, .104f);
                for (int side = -1; side <= 1; side += 2)
                    Tube(limbs, .045f, new(side * .19f, .692f, .014f),
                        new(side * .277f, .836f, .06f), new(side * .39f, .895f, .085f));
            }

            private void Caterpillar()
            {
                Color apple = Hex(0xA4CF59), lime = Hex(0xD0DF69), pads = Hex(0x81AC4D);
                for (int i = 0; i < 5; i++)
                {
                    float x = -.683f + i * .256f, y = -.247f + i * .029f;
                    float size = .19f + i * .026f;
                    Oval(x, y, .02f, size, size * 1.23f, .2f + i * .025f, i % 2 == 0 ? lime : apple, -14);
                    Oval(x + .013f, y - .226f, -.005f, .104f, .107f, .102f, pads, 17);
                    if (i > 0)
                        Oval(x - .028f, y + .14f, .197f + i * .025f, .068f, .053f, .037f, Hex(0xEEE888));
                }
                Oval(.586f, .148f, .072f, .334f, .383f, .323f, apple, 9);
                Oval(.631f, .009f, .243f, .219f, .139f, .127f, lime);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = .55f + .164f * side;
                    Limb(new(x, .441f, .08f), new(x + .056f * side, .703f, .105f), .051f, .04f, pads);
                    Oval(x + .056f * side, .705f, .11f, .069f, .073f, .069f, lime);
                    Eye(.568f + side * .155f, .197f, .33f, .116f);
                }
                Tube(Hex(0x637333), .024f, new(.57f, .001f, .357f), new(.642f, -.041f, .38f), new(.72f, .013f, .35f));
            }

            private void Silverfish()
            {
                Color silver = Hex(0x92BACC), lilac = Hex(0x6F8AA8), pearl = Hex(0xBDDBDC);
                Oval(0, .253f, .045f, .365f, .481f, .242f, silver);
                for (int i = 0; i < 6; i++)
                {
                    float x = .019f + .013f * i, y = .024f - i * .105f;
                    float size = .337f - i * .042f;
                    Oval(x, y, .087f - .01f * i, size, .16f - .006f * i, size * .66f, i % 2 == 0 ? silver : pearl, 7);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Tube(lilac, .037f, new(side * .151f, .54f, 0), new(side * .317f, .742f, .024f),
                        new(side * .445f, .827f, .032f));
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float y = .336f - leg * .173f;
                        Tube(lilac, .042f, new(side * .249f, y, -.076f),
                            new(side * (.457f - leg * .027f), y - .06f, -.05f),
                            new(side * (.507f - leg * .025f), y - .181f, -.1f));
                    }
                }
                for (int i = -1; i <= 1; i++)
                    Limb(new(.08f + .041f * i, -.498f, .015f),
                        new(.194f + .203f * i, -.885f + Mathf.Abs(i) * .055f, .037f), .042f, .025f, lilac);
                Oval(0, .493f, .106f, .303f, .215f, .249f, silver, 3);
                Eye(-.11f, .507f, .315f, .096f);
                Eye(.125f, .476f, .328f, .097f);
            }

            private void Harvestman()
            {
                Color body = Hex(0xDA8D55), legs = Hex(0xA86557), paws = Hex(0xBA7960);
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++)
                {
                    float step = .31f - .222f * i;
                    float upper = .68f + (i == 1 || i == 2 ? .087f : 0);
                    Vector3 joint = new(side * upper, step * 2.18f + .075f, .035f);
                    Limb(new(side * .226f, step * .7f, -.023f), joint, .065f, .045f, legs);
                    Limb(joint, new(side * (.82f + .05f * (i == 1 ? 1 : 0)), step * 2.65f - .09f, -.053f),
                        .048f, .033f, paws);
                }
                Oval(0, -.059f, .045f, .397f, .496f, .37f, body, 2);
                Oval(0, -.194f, .191f, .268f, .274f, .233f, Hex(0xF1AD69));
                Oval(0, .218f, .165f, .232f, .215f, .263f, body);
                Eye(-.086f, .251f, .386f, .087f);
                Eye(.094f, .237f, .396f, .091f);
            }

            private void Tick()
            {
                Color body = Hex(0xAE4E66), shoulders = Hex(0x703952), legs = Hex(0x834259);
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++)
                {
                    float y = .342f - i * .144f;
                    Tube(legs, .066f, new(side * .264f, y, -.082f),
                        new(side * (.49f + i * .027f), y + .12f, -.036f),
                        new(side * (.60f + .037f * i), y - .074f, -.088f));
                }
                Oval(0, -.146f, .02f, .487f, .624f, .368f, body);
                Oval(0, -.285f, .19f, .344f, .368f, .229f, Hex(0xD7727E));
                Oval(0, .264f, .106f, .387f, .344f, .311f, shoulders);
                Oval(.017f, .548f, .098f, .196f, .169f, .19f, shoulders, -6);
                Oval(.02f, .677f, .094f, .089f, .118f, .092f, Hex(0x9C5866), -8);
                Eye(-.097f, .464f, .297f, .104f);
                Eye(.124f, .472f, .307f, .11f);
            }

            private void Termite()
            {
                Color head = Hex(0xEE9A58), tan = Hex(0xF0C27C), legs = Hex(0xCF8D5C);
                Oval(0, -.388f, -.006f, .341f, .414f, .265f, tan);
                for (int i = 0; i < 4; i++)
                    Oval(0, -.287f - i * .126f, .083f, .313f - i * .039f, .103f, .196f - .015f * i,
                        i % 2 == 0 ? tan : Hex(0xDE9E67));
                Oval(0, -.075f, .043f, .238f, .289f, .249f, Hex(0xE6AD6C));
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float y = .116f - .14f * leg;
                        Tube(legs, .057f, new(side * .159f, y, -.04f),
                            new(side * (.367f + .035f * leg), y - .026f, -.001f),
                            new(side * (.461f + .024f * leg), y - .148f, -.069f));
                    }
                    Tube(legs, .038f, new(side * .245f, .516f, -.025f),
                        new(side * .476f, .628f, .029f), new(side * .54f, .823f, .047f));
                    Limb(new(side * .127f, .557f, .046f), new(side * .225f, .771f, .074f), .105f, .056f, legs);
                }
                Oval(0, .357f, .055f, .385f, .324f, .338f, head);
                Eye(-.141f, .364f, .345f, .115f);
                Eye(.148f, .389f, .35f, .111f);
            }

            private void Glowworm()
            {
                Color skin = Hex(0x5C9B83), edge = Hex(0x83BC8B), light = Hex(0xE9EB73);
                Limb(new(-.655f, -.39f, -.103f), new(.319f, -.37f, .012f), .18f, .313f, skin);
                for (int i = 0; i < 5; i++)
                {
                    float x = -.673f + i * .229f, y = -.373f + i * .032f;
                    Oval(x, y, .048f, .185f + .017f * i, .18f + .02f * i, .229f, i % 2 == 0 ? edge : skin, 13);
                }
                Oval(-.656f, -.348f, .182f, .206f, .159f, .139f, light);
                Oval(-.488f, -.322f, .212f, .098f, .121f, .101f, Hex(0xD5E080));
                Oval(.445f, -.13f, .025f, .328f, .381f, .278f, skin, -12);
                Oval(.485f, .235f, .083f, .358f, .37f, .329f, edge, -18);
                Limb(new(.31f, .477f, .06f), new(.171f, .725f, .085f), .048f, .038f, skin);
                Limb(new(.562f, .528f, .048f), new(.633f, .76f, .1f), .05f, .039f, skin);
                Eye(.341f, .257f, .345f, .112f);
                Eye(.603f, .285f, .345f, .112f);
                Tube(Hex(0x457760), .027f, new(.4f, .103f, .38f), new(.493f, .059f, .399f), new(.568f, .115f, .383f));
            }

            private void Swallow()
            {
                Color feathers = Hex(0x435E9E), midnight = Hex(0x304C86), belly = Hex(0xE8DFC2);
                Limb(new(-.02f, -.212f, -.04f), new(-.356f, -.888f, -.063f), .152f, .035f, midnight);
                Limb(new(.063f, -.218f, -.04f), new(.29f, -.87f, -.053f), .152f, .031f, midnight);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .452f, .15f, -.051f, .409f, .196f, .142f, feathers, side * 29);
                    Limb(new(side * .405f, .132f, -.075f), new(side * .964f, .452f, -.082f), .184f, .027f, midnight);
                    Limb(new(side * .393f, .03f, -.064f), new(side * .887f, .225f, -.088f), .165f, .052f, feathers);
                    Limb(new(side * .339f, -.047f, -.035f), new(side * .766f, .057f, -.057f), .137f, .051f, feathers);
                    Oval(side * .39f, .106f, .058f, .284f, .086f, .041f, Hex(0x6C86BA), side * 28);
                }
                Oval(0, -.066f, .089f, .304f, .423f, .289f, feathers, -10);
                Oval(.041f, -.104f, .231f, .228f, .344f, .196f, belly, -9);
                Oval(.123f, .284f, .098f, .269f, .288f, .262f, midnight, 7);
                Oval(.177f, .173f, .226f, .196f, .145f, .132f, Hex(0xCD7A62), 12);
                Limb(new(.247f, .228f, .24f), new(.433f, .204f, .187f), .082f, .027f, Hex(0xD99566));
                Eye(.026f, .315f, .318f, .094f);
                Eye(.239f, .325f, .295f, .084f);
            }

            private void Magpie()
            {
                Color black = Hex(0x3C4D64), wing = Hex(0x426E8B), white = Hex(0xE5EEE6);
                Limb(new(-.23f, -.04f, -.1f), new(-.927f, -.536f, -.133f), .176f, .037f, black);
                Limb(new(-.195f, -.14f, -.085f), new(-.805f, -.655f, -.137f), .142f, .034f, wing);
                for (int i = 0; i < 2; i++)
                {
                    float x = -.04f + .25f * i;
                    Tube(black, .043f, new(x, -.433f, -.03f), new(x + .045f, -.672f, -.012f),
                        new(x + .165f, -.695f, .025f));
                }
                Oval(-.038f, -.107f, .045f, .482f, .426f, .303f, black, 13);
                Oval(.134f, -.179f, .191f, .281f, .315f, .211f, white, -16);
                Oval(-.216f, -.109f, .217f, .363f, .187f, .168f, wing, 31);
                Oval(-.168f, -.063f, .34f, .211f, .095f, .052f, white, 27);
                Oval(.337f, .269f, .098f, .324f, .295f, .269f, black, -24);
                Limb(new(.514f, .266f, .114f), new(.824f, .187f, .104f), .115f, .025f, Hex(0x495769));
                Eye(.407f, .305f, .334f, .113f);
            }

            private void Wren()
            {
                Color umber = Hex(0xBB794F), down = Hex(0xE9B886), wing = Hex(0x995843);
                Oval(-.43f, .19f, -.075f, .192f, .402f, .14f, wing, 31);
                Limb(new(-.379f, .06f, -.087f), new(-.687f, .647f, -.073f), .183f, .097f, umber);
                for (int i = 0; i < 2; i++)
                {
                    float x = -.10f + i * .30f;
                    Tube(wing, .048f, new(x, -.362f, .001f), new(x + .012f, -.59f, .007f),
                        new(x + .154f, -.614f, .05f));
                }
                Oval(-.104f, -.159f, .038f, .485f, .389f, .324f, umber, 12);
                Oval(.107f, -.185f, .191f, .318f, .322f, .214f, down, -16);
                Oval(-.229f, -.125f, .262f, .319f, .16f, .156f, umber, 17);
                Oval(-.254f, -.101f, .389f, .188f, .047f, .045f, Hex(0xCD9666), 17);
                Oval(.338f, .166f, .138f, .337f, .307f, .267f, umber, -11);
                Limb(new(.531f, .163f, .137f), new(.827f, .13f, .175f), .092f, .026f, Hex(0xB88455));
                Oval(.379f, .264f, .357f, .183f, .041f, .068f, down, -8);
                Eye(.397f, .192f, .377f, .115f);
            }

            private void Mole()
            {
                Color velvet = Hex(0x736988), paws = Hex(0xD78F99), pink = Hex(0xE7ABB0);
                Oval(0, -.221f, .015f, .472f, .56f, .357f, velvet);
                for (int side = -1; side <= 1; side += 2)
                {
                    Limb(new(side * .323f, -.131f, .017f), new(side * .594f, -.295f, .072f), .184f, .153f, velvet);
                    Oval(side * .654f, -.302f, .095f, .193f, .239f, .151f, paws, side * -33);
                    for (int digit = 0; digit < 3; digit++)
                    {
                        float y = -.465f + digit * .114f;
                        Limb(new(side * .688f, y, .137f), new(side * (.848f + .027f * digit), y + .046f, .15f),
                            .066f, .042f, pink);
                    }
                    Oval(side * .25f, -.686f, .054f, .183f, .133f, .146f, paws, side * 9);
                }
                Oval(0, .236f, .102f, .471f, .37f, .374f, velvet);
                Oval(0, -.015f, .319f, .244f, .215f, .196f, Hex(0xB1A3B4));
                Oval(0, -.049f, .508f, .122f, .083f, .057f, paws);
                Eye(-.167f, .269f, .427f, .087f);
                Eye(.166f, .258f, .435f, .089f);
            }

            private void FieldMouse()
            {
                Color fur = Hex(0xB8886B), cream = Hex(0xE8C5A2), pink = Hex(0xCF9396);
                Tube(pink, .077f, new(-.477f, -.437f, -.09f), new(-.767f, -.488f, -.073f),
                    new(-.902f, -.356f, -.069f), new(-.834f, -.152f, -.057f), new(-.658f, -.145f, -.061f));
                Oval(-.136f, -.227f, .018f, .488f, .448f, .322f, fur, -11);
                Oval(.006f, -.302f, .208f, .36f, .294f, .217f, cream, 19);
                Oval(-.316f, -.568f, .083f, .205f, .139f, .139f, fur, 8);
                Oval(.201f, -.521f, .108f, .217f, .113f, .128f, fur, 12);
                Oval(.013f, .469f, .004f, .228f, .246f, .146f, fur, 16);
                Oval(.565f, .468f, .013f, .224f, .235f, .146f, fur, -14);
                Oval(.013f, .48f, .103f, .151f, .158f, .074f, pink, 16);
                Oval(.563f, .482f, .11f, .149f, .158f, .075f, pink, -14);
                Oval(.279f, .203f, .117f, .392f, .354f, .355f, fur, -12);
                Oval(.497f, .073f, .244f, .319f, .212f, .247f, cream, 3);
                Oval(.742f, .073f, .37f, .103f, .076f, .072f, pink);
                Eye(.148f, .24f, .429f, .12f);
                Eye(.484f, .262f, .422f, .099f);
            }

            private void Bat()
            {
                Color hide = Hex(0x6C5190), membrane = Hex(0x9967AB), seam = Hex(0x704B91), pink = Hex(0xD59CB9);
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(side * .521f, -.034f, -.072f, .394f, .235f, .126f, membrane, -side * 19);
                    Limb(new(side * .222f, .055f, -.087f), new(side * .934f, .275f, -.105f),
                        .2f, .037f, membrane);
                    Limb(new(side * .223f, -.115f, -.099f), new(side * .831f, -.28f, -.085f),
                        .177f, .036f, membrane);
                    Limb(new(side * .233f, -.157f, -.067f), new(side * .575f, -.424f, -.079f),
                        .156f, .041f, membrane);
                    Tube(seam, .043f, new(side * .191f, -.08f, .042f), new(side * .579f, .126f, .041f),
                        new(side * .91f, .264f, -.076f));
                    Limb(new(side * .579f, .126f, .043f), new(side * .748f, -.219f, .007f), .038f, .026f, seam);
                    Oval(side * .196f, .423f, .017f, .158f, .316f, .11f, hide, -side * 15);
                    Oval(side * .204f, .451f, .099f, .098f, .208f, .048f, pink, -side * 15);
                    Oval(side * .146f, -.514f, .055f, .106f, .131f, .098f, hide, side * 17);
                }
                Oval(0, -.194f, .078f, .297f, .367f, .27f, hide);
                Oval(0, -.264f, .239f, .213f, .211f, .129f, Hex(0x997BAF));
                Oval(0, .198f, .111f, .365f, .318f, .306f, hide);
                Oval(0, .031f, .345f, .175f, .112f, .094f, Hex(0xBA94BF));
                Eye(-.145f, .222f, .374f, .116f);
                Eye(.145f, .222f, .374f, .116f);
                Oval(0, .055f, .43f, .079f, .052f, .03f, Hex(0x554161));
            }

            private void Salamander()
            {
                Color skin = Hex(0x4B6B9E), accent = Hex(0xEDAB56), feet = Hex(0x6280AE);
                Limb(new(-.369f, -.358f, -.025f), new(-.715f, -.394f, -.021f), .17f, .125f, skin);
                Limb(new(-.715f, -.394f, -.021f), new(-.863f, -.183f, .012f), .125f, .085f, skin);
                Limb(new(-.863f, -.183f, .012f), new(-.775f, .101f, .032f), .089f, .039f, skin);
                Oval(-.127f, -.155f, .015f, .504f, .322f, .31f, skin, 24);
                for (int i = 0; i < 4; i++)
                {
                    float side = i % 2 == 0 ? -1 : 1, rank = i < 2 ? 1 : -1;
                    Vector3 arm = new(.03f + rank * .244f, -.148f + side * .228f, .017f);
                    Vector3 palm = new(.07f + rank * .375f, -.111f + side * .412f, .05f);
                    Limb(arm, palm, .105f, .078f, feet);
                    float finger = .037f - rank * .01f;
                    for (int j = -1; j <= 1; j++)
                        Limb(palm, palm + new Vector3(j * .094f + rank * finger, side * (.095f - .022f * Mathf.Abs(j)), .032f),
                            .049f, .032f, feet);
                }
                Oval(.366f, .223f, .083f, .425f, .344f, .343f, skin, -6);
                Oval(.487f, .081f, .267f, .292f, .183f, .187f, Hex(0x708DBC), -6);
                Eye(.218f, .29f, .36f, .115f);
                Eye(.579f, .252f, .366f, .112f);
                Tube(Hex(0x374D74), .025f, new(.385f, .072f, .432f), new(.494f, .024f, .458f),
                    new(.603f, .069f, .435f));
                Oval(-.23f, -.165f, .281f, .105f, .07f, .053f, accent, 26);
                Oval(-.037f, -.258f, .277f, .069f, .056f, .053f, accent, 9);
                Oval(-.384f, -.291f, .19f, .103f, .052f, .055f, accent, -19);
                Oval(.023f, -.07f, .288f, .078f, .053f, .051f, accent, -29);
            }

            private void Tortoise()
            {
                Color shell = Hex(0xAA8050), skin = Hex(0x83A468), rim = Hex(0xC79F5F);
                Limb(new(-.57f, -.036f, -.103f), new(-.881f, -.121f, -.088f), .136f, .036f, skin);
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++)
                {
                    float x = -.391f + i * .56f;
                    Oval(x, side * .407f, -.045f, .16f, .237f, .144f, skin, side * (i == 0 ? -22 : 21));
                }
                Limb(new(.272f, .006f, -.019f), new(.655f, .096f, .03f), .236f, .195f, skin);
                Oval(-.117f, .013f, .019f, .614f, .48f, .346f, rim, 3);
                Oval(-.142f, .028f, .128f, .545f, .426f, .328f, shell, 3);
                Oval(-.13f, .038f, .395f, .176f, .168f, .083f, Hex(0xDBAF6F), 3);
                for (int panel = 0; panel < 6; panel++)
                {
                    float angle = panel * 60 * Mathf.Deg2Rad;
                    Oval(-.14f + Mathf.Cos(angle) * .329f, .033f + Mathf.Sin(angle) * .253f, .318f,
                        .135f, .101f, .087f, panel % 2 == 0 ? rim : Hex(0xB99056), angle * Mathf.Rad2Deg);
                }
                Oval(.626f, .127f, .108f, .326f, .268f, .264f, skin, -11);
                Oval(.747f, .043f, .261f, .191f, .121f, .134f, Hex(0xAAC383), -8);
                Eye(.576f, .187f, .314f, .11f);
                Eye(.779f, .149f, .335f, .096f);
            }

            private void GarterSnake()
            {
                Color scales = Hex(0x6E9C6B), stripe = Hex(0xD7CC77);
                var points = new Vector3[]
                {
                    new(-.78f, .097f, .047f), new(-.779f, -.249f, .025f), new(-.52f, -.482f, .018f),
                    new(-.055f, -.527f, .004f), new(.402f, -.471f, .005f), new(.681f, -.258f, .02f),
                    new(.614f, -.037f, .035f), new(.289f, .06f, .045f), new(-.119f, .025f, .056f),
                    new(-.379f, .169f, .072f), new(-.339f, .407f, .086f), new(-.051f, .555f, .095f),
                    new(.361f, .493f, .113f)
                };
                for (int i = 1; i < points.Length; i++)
                {
                    float a = Mathf.Lerp(.045f, .199f, (i - 1) / (float)(points.Length - 1));
                    float b = Mathf.Lerp(.045f, .199f, i / (float)(points.Length - 1));
                    Limb(points[i - 1], points[i], a, b, scales);
                    Limb(points[i - 1] + Vector3.forward * (a - .013f), points[i] + Vector3.forward * (b - .013f),
                        a * .29f, b * .29f, stripe);
                }
                Oval(.491f, .443f, .144f, .342f, .255f, .309f, scales, -18);
                Oval(.658f, .343f, .321f, .221f, .139f, .168f, Hex(0xA6B778), -12);
                Eye(.403f, .508f, .386f, .111f);
                Eye(.655f, .458f, .407f, .12f);
                Tube(Hex(0x55794F), .027f, new(.601f, .327f, .471f), new(.69f, .291f, .49f),
                    new(.776f, .316f, .455f));
            }

            private void Pangolin()
            {
                Color umber = Hex(0x9B6D65), tan = Hex(0xC79C77), cheeks = Hex(0xE5BE94);
                Limb(new(-.458f, -.25f, -.064f), new(-.721f, -.359f, -.078f), .268f, .157f, umber);
                Limb(new(-.721f, -.359f, -.078f), new(-.91f, -.198f, -.066f), .172f, .071f, umber);
                Oval(-.268f, -.096f, .034f, .621f, .527f, .31f, umber, 13);
                Oval(.115f, -.239f, .131f, .355f, .369f, .243f, tan, 4);
                for (int i = 0; i < 2; i++)
                {
                    float x = -.17f + i * .48f;
                    Oval(x, -.522f, .116f, .193f, .137f, .147f, umber, -10);
                    Limb(new(x + .045f, -.542f, .188f), new(x + .166f, -.6f, .171f), .075f, .043f, cheeks);
                }
                for (int row = 0; row < 4; row++)
                {
                    for (int column = 0; column < 4; column++)
                    {
                        float x = -.68f + .239f * column + (row % 2 == 0 ? -.024f : .053f);
                        float y = -.368f + .192f * row + .065f * column;
                        float curvature = Mathf.Sqrt(Mathf.Max(.07f, 1 - Mathf.Pow((x + .256f) / .64f, 2) -
                            Mathf.Pow((y + .076f) / .55f, 2)));
                        Oval(x, y, .065f + .285f * curvature, .161f, .105f, .092f,
                            (column + row) % 2 == 0 ? tan : Hex(0xB78568), -29);
                    }
                }
                Oval(.365f, .17f, .116f, .29f, .259f, .259f, tan, -24);
                Oval(.114f, .214f, .2f, .085f, .118f, .078f, umber, 31);
                Oval(.557f, .03f, .252f, .29f, .184f, .213f, cheeks, -24);
                Oval(.769f, -.071f, .35f, .112f, .074f, .075f, Hex(0x644B57), -19);
                Eye(.429f, .182f, .359f, .109f);
            }
        }
    }
}
