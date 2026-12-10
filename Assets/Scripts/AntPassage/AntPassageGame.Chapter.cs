using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const float ChapterBoardRevealAt = 1.51f;
        private Texture2D chapterBackdrop, boardTrail;
        private readonly Texture2D[] gardenLighting = new Texture2D[5];
        private Material chapterMaterial;
        private RenderTexture chapterFrame;
        private bool chapterArtLoaded;
        private static readonly int ChapterAmbient = Shader.PropertyToID("_AmbientSeconds");
        private static readonly Vector4[] BurrowPebbles =
        {
            new(6, 175, 11, 7), new(17, 186, 7, 4), new(2, 192, 8, 5),
            new(357, 157, 11, 6), new(350, 168, 5, 4), new(365, 175, 8, 5),
            new(16, 293, 5, 3), new(350, 287, 7, 4)
        };
        private static readonly Vector4[] StonePebbles =
        {
            new(1, 94, 18, 10), new(18, 107, 9, 6), new(4, 115, 11, 7),
            new(363, 214, 17, 10), new(347, 228, 9, 6), new(360, 235, 11, 5),
            new(13, 272, 7, 4), new(353, 65, 8, 5)
        };

        private void UpdateChapterAnimation(float time)
        {
            if (!chapterArtLoaded)
            {
                chapterArtLoaded = true;
                PrepareCinematicAntArt();
                chapterBackdrop ??= LoadInterfaceTexture("Chapter/nest", readable: true);
                Shader shader = Resources.Load<Shader>(InterfaceArtPath + "Chapter/NestWalk");
                if (shader != null && shader.isSupported && chapterBackdrop != null &&
                    splashArtwork != null && splashMasks != null)
                {
                    chapterMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    chapterMaterial.SetTexture("_AntArt", splashArtwork);
                    chapterMaterial.SetTexture("_AntMasks", splashMasks);
                }
            }
            if (chapterMaterial == null) return;

            float aspect = PrepareCinematicFrame(ref chapterFrame);
            chapterMaterial.SetFloat(SplashClock, time);
            chapterMaterial.SetFloat(ChapterAmbient, viewTime);
            chapterMaterial.SetFloat(SplashFrame, Mathf.Clamp(aspect * 1448f / (1086 * .87f), .84f, 1f));
            RenderCinematicFrame(chapterBackdrop, chapterFrame, chapterMaterial);
        }

        private void DrawNestBackdrop(float alpha = 1)
        {
            Rect full = new(-origin.x / scale, -origin.y / scale, Screen.width / scale, Screen.height / scale);
            if (chapterFrame != null)
                GUI.DrawTexture(full, chapterFrame, ScaleMode.StretchToFill, true, 0,
                    WithAlpha(Color.white, alpha), 0, 0);
            else if (chapterBackdrop != null)
                GUI.DrawTexture(full, chapterBackdrop, ScaleMode.ScaleAndCrop, true, 0,
                    WithAlpha(Color.white, alpha), 0, 0);
            else
                DrawVeil(MenuNight, alpha);
        }

        private void DrawBoardTrail()
        {
            if (boardTrail == null)
            {
                chapterBackdrop ??= LoadInterfaceTexture("Chapter/nest", readable: true);
                if (chapterBackdrop == null) return;
                boardTrail = MakeTexture(240, 70, (x, y) =>
                {
                    Color trail = chapterBackdrop.GetPixelBilinear(x, Mathf.Lerp(.02f, .28f, y));
                    trail = Color.Lerp(trail, Hex(0xE2D6B9), .21f);
                    trail.a = (1 - Ease(Mathf.InverseLerp(.10f, .97f, y))) * .63f;
                    return trail;
                });
            }
            float bottom = (Screen.height - origin.y) / scale;
            float top = Ground.yMax - 6;
            if (bottom > top)
                Texture(new Rect(-origin.x / scale, top, Screen.width / scale, bottom - top), boardTrail);
        }

        private void DrawGardenLight(Rect panel)
        {
            var habitat = AntPassageLevels.GardenHabitat(puzzle.Level);
            int index = (int)habitat;
            gardenLighting[index] ??= MakeTexture(256, 232, (x, y) => GardenLightAt(habitat, x, y), mipmaps: true);
            GUI.DrawTexture(panel, gardenLighting[index], ScaleMode.StretchToFill, true, 0, Color.white, 0, 13);
        }

        private static Color GardenLightAt(AntPassageLevels.Habitat habitat, float x, float y)
        {
            float margin = Mathf.Min(x, 1 - x);
            if (margin >= .14f) return Color.clear;

            Vector2 point = new(x * ArenaPanel.width, (1 - y) * ArenaPanel.height);
            float fade = 1 - Ease(Mathf.InverseLerp(.08f, .14f, margin));
            float grain = SurfaceGrain(Mathf.RoundToInt(x * 255), Mathf.RoundToInt(y * 231));
            float flecks = Ease(Mathf.InverseLerp(.966f, 1, grain)) * .125f;
            if (habitat == AntPassageLevels.Habitat.Canopy)
            {
                float leaves = FernShade(point, new Vector2(-7, 27), new Vector2(.76f, .65f));
                leaves = Mathf.Max(leaves, FernShade(point, new Vector2(350, 3), new Vector2(-.16f, .99f)));
                leaves = Mathf.Max(leaves, FernShade(point, new Vector2(367, 226), new Vector2(-.96f, .28f)));
                return WithAlpha(Hex(0x899663), fade * Mathf.Max(leaves * .28f, flecks));
            }
            if (habitat == AntPassageLevels.Habitat.Water)
            {
                Vector2 origin = point.x < 183 ? new Vector2(-7, 187) : new Vector2(376, 87);
                Vector2 offset = point - origin;
                float distance = new Vector2(offset.x, offset.y * 1.55f).magnitude;
                float ripples = 1 - Ease(Mathf.InverseLerp(.55f, 1.9f, Mathf.Abs(Mathf.Repeat(distance, 9) - 4.5f)));
                float falloff = 1 - Ease(Mathf.InverseLerp(10, 57, distance));
                return WithAlpha(Hex(0x7BA79A), fade * Mathf.Max(ripples * falloff * .23f, flecks * .65f));
            }
            if (habitat == AntPassageLevels.Habitat.Meadow)
            {
                float leaves = FernShade(point, new Vector2(3, 84), new Vector2(.49f, -.87f));
                leaves = Mathf.Max(leaves, FernShade(point, new Vector2(360, 217), new Vector2(-.42f, -.91f)));
                return WithAlpha(Hex(0xA3A166), fade * Mathf.Max(leaves * .23f, flecks));
            }

            bool stoneHabitat = habitat == AntPassageLevels.Habitat.Stone;
            float pebbles = PebbleShade(point, stoneHabitat ? StonePebbles : BurrowPebbles);
            Color stoneInk = stoneHabitat ? Hex(0x938973) : Hex(0xA08B61);
            return WithAlpha(stoneInk, fade * Mathf.Max(pebbles, flecks));
        }

        private static float FernShade(Vector2 point, Vector2 origin, Vector2 direction)
        {
            Vector2 offset = point - origin;
            Vector2 normal = new(-direction.y, direction.x);
            float along = Vector2.Dot(offset, direction), across = Vector2.Dot(offset, normal);
            if (along < -13 || along > 52 || Mathf.Abs(across) > 18) return 0;

            float shadow = 0;
            for (int pair = 0; pair < 5; pair++)
            {
                float distance = along - (7 + 8 * pair);
                float tip = 11 - .75f * pair;
                for (int side = -1; side <= 1; side += 2)
                {
                    float leaf = across * side - (7 - .7f * pair);
                    float radius = new Vector2((distance - leaf * .45f) / 4.1f, leaf / tip).magnitude;
                    shadow = Mathf.Max(shadow, 1 - Ease(Mathf.InverseLerp(.71f, 1.12f, radius)));
                }
            }
            return shadow;
        }

        private static float PebbleShade(Vector2 point, Vector4[] pebbles)
        {
            float shade = 0;
            foreach (Vector4 pebble in pebbles)
            {
                float x = (point.x - pebble.x) / pebble.z;
                float y = (point.y - pebble.y) / pebble.w;
                float radius = new Vector2(x - .24f * y, y).magnitude;
                float coverage = 1 - Ease(Mathf.InverseLerp(.81f, 1.13f, radius));
                float underside = Mathf.Lerp(.10f, .31f, Mathf.Clamp01(.50f + y * .52f));
                shade = Mathf.Max(shade, underside * coverage);
            }
            return shade;
        }

        private void DrawTransition()
        {
            float board = Ease(Mathf.InverseLerp(ChapterBoardRevealAt, TransitionDuration, viewTime));
            if (board > 0)
            {
                DrawHeader();
                DrawGame();
            }
            DrawNestBackdrop(1 - board);
            float enter = Ease(viewTime / .22f);
            float caption = 1 - Ease(Mathf.InverseLerp(ChapterBoardRevealAt, TransitionDuration - .02f, viewTime));
            Rect card = new(35, 632 + 12 * (1 - enter), 320, 121);
            RaisedPanel(card, WithAlpha(MenuNight, .91f * caption), WithAlpha(Hex(0x7C9C9E), caption),
                WithAlpha(Hex(0x10242A), caption), 20);
            Rect thumbnail = new(card.x + 13, card.y + 14, 74, 74);
            PanelRect(thumbnail, WithAlpha(Hex(0xF2E8D3), caption), 12);
            DrawAnimalPreview(puzzle.Level, thumbnail.center, 64, caption);
            Label(new Rect(card.x + 104, card.y + 16, 192, 22),
                $"Level {puzzle.Level + 1}", WithAlpha(WarmGold, caption), 14, true);
            Label(new Rect(card.x + 102, card.y + 37, 192, 37),
                AntPassageLevels.AnimalName(puzzle.Level), WithAlpha(Panel, caption), 29, true);
            Label(new Rect(card.x + 104, card.y + 81, 199, 31),
                puzzle.Level == 0 ? "First stop on the way home" : "Clear the picture",
                WithAlpha(Hex(0xD8E4DE), caption), 13, false, TextAnchor.UpperLeft, true);

            if (enter < 1) DrawVeil(transitionFadeColor, 1 - enter);
        }

        private void DrawFinale()
        {
            DrawNestBackdrop();
            float reveal = Ease(Mathf.InverseLerp(1.33f, FinaleControlsAt, viewTime));
            if (reveal > 0)
            {
                Rect card = new(25, 580, 340, 190);
                RaisedPanel(card, WithAlpha(MenuNight, .96f * reveal), WithAlpha(Hex(0x888768), reveal),
                    WithAlpha(Hex(0x0B1B21), reveal), 21);
                DrawCloseButton(FinaleClose, reveal);
                Label(new Rect(45, 635, 300, 31), $"All {AntPassageLevels.Count} levels complete", WithAlpha(WarmGold, reveal),
                    25, true, TextAnchor.MiddleCenter);
                Label(new Rect(38, 667, 314, 23), "The garden is clear. The colony is home.", WithAlpha(Panel, reveal),
                    17, false, TextAnchor.MiddleCenter);
                DrawOutcomeButton(FinalePrimary, "View levels", true, reveal);
                DrawResultConfetti(viewTime - 1.53f, card);
            }
            if (viewTime < .26f) DrawVeil(MenuNight, 1 - Ease(viewTime / .26f));
        }

        private void ReleaseChapterArt()
        {
            ReleaseCinematicFrame(ref chapterFrame);
            if (chapterMaterial != null) Destroy(chapterMaterial);
            Release(chapterBackdrop);
            Release(boardTrail);
            for (int i = 0; i < gardenLighting.Length; i++)
            {
                Release(gardenLighting[i]);
                gardenLighting[i] = null;
            }
            chapterMaterial = null;
            chapterBackdrop = boardTrail = null;
            chapterArtLoaded = false;
        }
    }
}
