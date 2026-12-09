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
            gardenLighting[index] ??= MakeTexture(184, 142, (x, y) => GardenLightAt(habitat, x, y));
            GUI.DrawTexture(panel, gardenLighting[index], ScaleMode.StretchToFill, true, 0, WithAlpha(Color.white, .20f), 0, 13);
        }

        private static Color GardenLightAt(AntPassageLevels.Habitat habitat, float x, float y)
        {
            // Keep the middle of the arena clear so subtle backgrounds never compete with sand colors.
            float edge = Ease(Mathf.InverseLerp(.18f, .48f, Mathf.Abs(x - .5f)));
            float sun = 1 - Ease(Mathf.InverseLerp(.13f, .78f, Vector2.Distance(new Vector2(x, y), new Vector2(.21f, .84f))));
            if (habitat == AntPassageLevels.Habitat.Canopy)
            {
                float shadow = 0;
                for (int leaf = 0; leaf < 9; leaf++)
                {
                    float radiusY = y - (.99f - leaf * .056f);
                    float radiusX = x - (.04f + leaf * .029f) - radiusY * (leaf % 2 == 0 ? 1.4f : -1.4f);
                    float radius = new Vector2(radiusX / .108f, radiusY / .063f).magnitude;
                    shadow = Mathf.Max(shadow, 1 - Ease(Mathf.InverseLerp(.45f, 1.4f, radius)));
                }
                return WithAlpha(Hex(0x617551), shadow * edge * .26f);
            }
            if (habitat == AntPassageLevels.Habitat.Stone)
            {
                float slab = Mathf.Sin((y * 4.6f + x * 1.7f + Mathf.Sin(x * 8) * .15f) * Mathf.PI);
                float joint = Ease(Mathf.InverseLerp(.87f, 1, slab));
                return WithAlpha(Color.Lerp(Hex(0xF6C777), Hex(0xB88D65), joint),
                    (.29f * sun + .16f * joint) * edge);
            }
            if (habitat == AntPassageLevels.Habitat.Water)
            {
                float ripple = .5f + .5f * Mathf.Sin(y * 42 + x * 17 + Mathf.Sin(x * 17) * 1.7f);
                return WithAlpha(Hex(0x7EB5AB), (.10f + .14f * ripple * ripple) * (1 - sun) * edge);
            }
            Color tint = habitat == AntPassageLevels.Habitat.Meadow ? Hex(0xA5AF66) : Hex(0xBA9476);
            return WithAlpha(tint, (.10f + .17f * (1 - sun)) * edge);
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
