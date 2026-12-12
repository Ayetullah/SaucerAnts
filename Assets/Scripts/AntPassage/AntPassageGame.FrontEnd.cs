using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const float HomeButtonReadyOpacity = .78f;
        private const float MenuHeaderRevealEnd = .46f;
        private static readonly Color MenuNight = Hex(0x0C222A);
        private static readonly int MenuHold = Shader.PropertyToID("_MenuHold");
        private static readonly Rect MenuStatusFrame = new(16, 28, 154, 38);
        private static readonly Rect MenuLivesButton = new(93, 25, 77, 44);
        private Texture2D menuCover, menuShade;
        private Texture2D menuClean;
        private Material menuMaterial;
        private RenderTexture menuFrame;
        private bool menuAnimationLoaded;

        private void DrawMenu()
        {
            float t = viewTime;
            DrawMenuBackdrop(t);

            bool showCompletion = CampaignComplete && !resumeMatch && relaunchLevel < 0;
            int level = resumeMatch ? puzzle.Level : relaunchLevel >= 0 ? relaunchLevel : campaign.NextUnfinishedLevel();
            float caption = Ease((t - .17f) / .32f);
            Label(new Rect(24, 627 + 6 * (1 - caption), 342, 21),
                showCompletion ? $"All {LevelCount} levels complete" : $"Level {level + 1}",
                WithAlpha(Hex(0xE3EDF0), caption),
                15, true, TextAnchor.MiddleCenter);

            DrawHomeButton(PlayButton, resumeMatch ? "Continue" : showCompletion ? "Replay levels" : "Play", true);
            DrawHomeButton(LevelsButton, "Levels", false);
            float headerReveal = Ease(Mathf.InverseLerp(.14f, MenuHeaderRevealEnd, t));
            DrawStatusCapsule(MenuStatusFrame, MenuLivesButton, headerReveal);
            DrawSettingsGlyph(SettingsButton, headerReveal, showBackground: false);
            if (t < .23f)
                DrawVeil(menuFadeColor, 1 - Ease(t / .23f));
        }

        private void DrawMenuBackdrop(float t)
        {
            if (menuShade == null)
            {
                menuShade = MakeTexture(2, 256, (_, y) =>
                {
                    float lower = 1 - Ease(Mathf.InverseLerp(.14f, .68f, y));
                    return WithAlpha(MenuNight, lower * .99f);
                });
            }

            Rect full = new(-origin.x / scale, -origin.y / scale, Screen.width / scale, Screen.height / scale);
            PanelRect(full, MenuNight, 0);
            if (menuFrame != null)
                GUI.DrawTexture(full, menuFrame, ScaleMode.StretchToFill, false);
            else
            {
                if (menuCover == null) menuCover = LoadInterfaceTexture("menu-cover");
                if (menuCover != null)
                {
                    float artRatio = menuCover.width / (float)menuCover.height;
                    float push = .026f * (1 - Ease(t / 1.45f));
                    float span = Mathf.Clamp(full.width / (full.height * artRatio), .83f, .95f) - push;
                    float x = .50f - span * .5f + .014f * Mathf.Sin(t * .69f);
                    float y = .030f + .012f * Mathf.Sin(t * .54f + .2f);
                    GUI.DrawTextureWithTexCoords(full, menuCover, new Rect(x, y, span, .94f - push), false);
                }
            }

            for (int i = 0; i < 10; i++)
            {
                float life = Mathf.Repeat(t * (.13f + i % 4 * .053f) + i * .31f, 1);
                float x = 194 + i % 4 * 25 + Mathf.Sin(i * 1.72f + t * .75f) * 26;
                float y = Mathf.Lerp(514, 234, life) + Mathf.Cos(i * 3f) * 24;
                float fade = Mathf.Sin(life * Mathf.PI) * .48f;
                float size = 1.3f + i % 3 * .65f;
                PanelRect(Centered(new Vector2(x, y), size, size), WithAlpha(Hex(0xFFF4D6), fade), 2);
            }
            Texture(full, menuShade);
        }

        private void UpdateMenuAnimation(float time)
        {
            if (!menuAnimationLoaded)
            {
                menuAnimationLoaded = true;
                PrepareCinematicAntArt();
                menuClean = LoadInterfaceTexture("Splash/clean-plate");
                Shader shader = Resources.Load<Shader>(InterfaceArtPath + "Splash/Splash");
                if (shader == null || !shader.isSupported || splashArtwork == null || splashMasks == null || menuClean == null)
                    return;
                menuMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                menuMaterial.SetTexture("_CleanTex", menuClean);
                menuMaterial.SetTexture("_AntMasks", splashMasks);
                menuMaterial.SetFloat(MenuHold, 1);
            }
            if (menuMaterial == null) return;

            float aspect = PrepareCinematicFrame(ref menuFrame);
            menuMaterial.SetFloat(SplashClock, time);
            menuMaterial.SetFloat(SplashFrame, Mathf.Clamp(aspect * 1448f / (1086 * .87f), .84f, 1f));
            RenderCinematicFrame(splashArtwork, menuFrame, menuMaterial);
        }

        private void ReleaseMenuAnimation()
        {
            ReleaseCinematicFrame(ref menuFrame);
            if (menuMaterial != null) Destroy(menuMaterial);
            Release(menuClean);
            menuMaterial = null;
            menuClean = null;
            menuAnimationLoaded = false;
        }

        private float HomeButtonOpacity(Rect button) =>
            Ease((viewTime - (button == PlayButton ? .12f : .22f)) / .35f);

        private bool HomeButtonReady(Rect button) => HomeButtonOpacity(button) >= HomeButtonReadyOpacity;

        private static Rect HomeButtonFrame(Rect rect, float opacity)
        {
            rect.y += Mathf.Lerp(13, 0, opacity);
            return rect;
        }

        private bool HomeButtonHit(Rect button, Vector2 first, Vector2 last) =>
            HomeButtonReady(button) && Hit(HomeButtonFrame(button, HomeButtonOpacity(button)), first, last);

        private bool MenuHeaderHit(Rect button, Vector2 first, Vector2 last) =>
            viewTime >= MenuHeaderRevealEnd && Hit(button, first, last);

        private void DrawHomeButton(Rect button, string label, bool primary)
        {
            float intro = HomeButtonOpacity(button);
            Rect rect = HomeButtonFrame(button, intro);
            bool held = IsHolding(rect);
            bool hover = !PopupVisible && HomeButtonReady(button) && !Application.isMobilePlatform &&
                         rect.Contains(ToDesign(Input.mousePosition));
            if (held) rect.y += 2;

            Color fill = primary
                ? Hex(held ? 0xE5B86Fu : hover ? 0xFFDE9Au : 0xF4CD88u)
                : Hex(held ? 0x28464Cu : hover ? 0x25434Au : 0x19343Cu);
            Color line = primary ? Hex(0xFFEDBC) : Hex(0x5C7B81);
            Color ink = primary ? MenuNight : Hex(0xF0F8F8);
            RaisedPanel(rect, WithAlpha(fill, intro), WithAlpha(line, intro),
                WithAlpha(primary ? Hex(0x7B542C) : Hex(0x0B1C24), intro), 15);
            Label(new Rect(rect.x + 18, rect.y, rect.width - 62, rect.height), label,
                WithAlpha(ink, intro), primary ? 20 : 17, true);
            float arrowOffset = primary ? (hover ? 3 : Mathf.Sin(viewTime * 2.6f) * 1.35f) : 0;
            DrawArrow(new Vector2(rect.xMax - 24 + arrowOffset, rect.center.y), WithAlpha(ink, intro));
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private void ReleaseFrontEndArt()
        {
            ReleaseMenuAnimation();
            Release(menuCover);
            Release(menuShade);
            menuCover = menuShade = null;
        }
    }
}
