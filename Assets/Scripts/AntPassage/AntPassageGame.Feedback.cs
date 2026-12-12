using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private enum Popup { None, Settings, Lives }
        private const float PopupOpenDuration = .18f, PopupCloseDuration = .14f;
        private const string SoundOffKey = "AntPassage.SoundOff";
        private const string AudioPath = InterfaceArtPath + "Audio/";
        private const string MusicOffKey = "AntPassage.MusicOff";
        private const string HapticsOffKey = "AntPassage.HapticsOff";
        private static readonly Rect SettingsButton = new(334, 25, 44, 44),
            BoardSettingsButton = new(334, 10, 44, 44);
        private static readonly Color HeaderGlyphFill = Hex(0xFAE5BE), HeaderGlyphOutline = Hex(0x464C64);
        private static readonly Rect SettingsClose = new(304, 265, 44, 44);
        private static readonly Rect MusicToggle = new(44, 334, 302, 58), SoundToggle = new(44, 402, 302, 58),
            HapticsToggle = new(44, 470, 302, 58), SettingsMenu = new(44, 538, 302, 46);
        private bool settingsOpen;
        private Popup closingPopup;
        private float popupProgress;
        private bool PopupVisible => settingsOpen || livesOpen || closingPopup != Popup.None;
        private float PopupAlpha => Ease(popupProgress);
        private Texture2D settingsGlyph, boardRestartGlyph, boardSettingsGlyph, headerButtonFace;
        private bool soundOff, hapticsOff, musicOff;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void SaucerAntsPreparePickupHaptic();
        [DllImport("__Internal")] private static extern void SaucerAntsPlayPickupHaptic();
#endif

        private void PreparePickupHaptic()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!hapticsOff) SaucerAntsPreparePickupHaptic();
#endif
        }

        private void PlayPickupFeedback()
        {
            if (!soundOff && playSession) gameAudio.PlayBite(Time.unscaledTime);
            PlayPickupHaptic();
        }

        private void PlayPickupHaptic()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!hapticsOff) SaucerAntsPlayPickupHaptic();
#endif
        }

        private void PlayBoardTone(BoardTone tone)
        {
            if (!soundOff && playSession) gameAudio.PlayTone(tone, Time.unscaledTime);
        }

        private void ToggleBoardSound()
        {
            soundOff = !soundOff;
            save.SetInt(SoundOffKey, soundOff ? 1 : 0);
            save.Save();
            if (soundOff) gameAudio.StopEffects();
            if (!soundOff) PlayBoardTone(BoardTone.Send);
        }

        private void ToggleMusic()
        {
            musicOff = !musicOff;
            save.SetInt(MusicOffKey, musicOff ? 1 : 0);
            save.Save();
        }

        private void ToggleHaptics()
        {
            hapticsOff = !hapticsOff;
            save.SetInt(HapticsOffKey, hapticsOff ? 1 : 0);
            save.Save();
            PlayPickupHaptic();
        }

        private void UpdateMusic(float delta)
        {
            if (!playSession) return;
            bool inGarden = view is GameView.Play or GameView.Pause or GameView.Transition;
            gameAudio.UpdateMusic(!musicOff, inGarden, delta);
        }

        private void OpenSettings()
        {
            settingsOpen = true;
            BeginPopup();
        }

        private void CloseSettings()
        {
            settingsOpen = false;
            DismissPopup(Popup.Settings);
        }

        private void BeginPopup()
        {
            closingPopup = Popup.None;
            popupProgress = .035f / PopupOpenDuration;
            pointerInput?.ClearTouches();
            EndPress();
        }

        private void DismissPopup(Popup popup)
        {
            closingPopup = popup;
            pointerInput?.ClearTouches();
            EndPress();
        }

        private void AdvancePopup(float delta)
        {
            if (closingPopup != Popup.None)
            {
                popupProgress = Mathf.MoveTowards(popupProgress, 0, delta / PopupCloseDuration);
                if (popupProgress == 0) closingPopup = Popup.None;
            }
            else if (settingsOpen || livesOpen)
                popupProgress = Mathf.MoveTowards(popupProgress, 1, delta / PopupOpenDuration);
        }

        private void DrawSettingsGlyph(Rect button, float alpha = 1, bool showBackground = true)
        {
            PrepareBoardControlGlyphs();
            Vector2 center = showBackground ? DrawHeaderButtonFace(button, alpha) : button.center;
            if (!showBackground && IsHolding(button)) alpha *= .65f;
            if (boardSettingsGlyph != null)
            {
                Texture(Centered(center, 26, 27), boardSettingsGlyph, alpha);
                return;
            }
            if (settingsGlyph == null)
                settingsGlyph = MakeTexture(96, 96, SettingsGlyphPixel, mipmaps: true);
            Texture(Centered(center, 26, 26), settingsGlyph, alpha);
        }

        private Vector2 DrawHeaderButtonFace(Rect button, float alpha = 1)
        {
            if (headerButtonFace == null)
                headerButtonFace = MakeTexture(96, 96, HeaderButtonPixel, mipmaps: true);
            Vector2 center = button.center;
            PanelRect(Centered(center + new Vector2(0, 3.5f), 40, 41),
                WithAlpha(Hex(0x796344), alpha * .30f), 12);
            if (IsHolding(button)) center.y += 1.5f;
            Texture(Centered(center, 42, 42), headerButtonFace, alpha);
            return center + Vector2.down * 1.05f;
        }

        private static Color HeaderButtonPixel(float u, float v)
        {
            Vector2 p = new(Mathf.Abs(u - .5f), Mathf.Abs(v - .5f));
            float rim = RoundedEdge(p, .485f, .286f);
            Vector2 facePoint = new(p.x, Mathf.Abs(v - .525f));
            float face = RoundedEdge(facePoint, .407f, .238f);
            Color frame = Color.Lerp(Hex(0xB69B6C), Hex(0xFFF5D9), Ease(Mathf.InverseLerp(.02f, .20f, v)));
            float rimHighlight = Ease(Mathf.InverseLerp(.012f, .060f, -rim));
            frame = Color.Lerp(frame, Hex(0xFFF7DF), rimHighlight * Mathf.Lerp(.28f, .85f, v));
            Color blue = Color.Lerp(Hex(0x5171AA), Hex(0x5E86C3), v);
            Color inset = Color.Lerp(Hex(0x30477D), Hex(0x496197), v);
            blue = Color.Lerp(inset, blue, Ease(Mathf.InverseLerp(0, .085f, -face)));
            Color surface = Color.Lerp(frame, blue, 1 - Ease(Mathf.InverseLerp(-.008f, .008f, face)));
            return WithAlpha(surface, 1 - Ease(Mathf.InverseLerp(-.008f, .008f, rim)));

            static float RoundedEdge(Vector2 point, float halfSize, float radius)
            {
                Vector2 corner = point - Vector2.one * (halfSize - radius);
                return Vector2.Max(corner, Vector2.zero).magnitude +
                    Mathf.Min(Mathf.Max(corner.x, corner.y), 0) - radius;
            }
        }

        private void PrepareBoardControlGlyphs()
        {
            if (boardRestartGlyph != null && boardSettingsGlyph != null) return;
            Texture2D sheet = LoadInterfaceTexture("board-control-reference", readable: true);
            if (sheet == null) return;
            if (boardRestartGlyph == null)
                boardRestartGlyph = FinishBoardControlGlyph(sheet, new RectInt(37, 20, 55, 59));
            if (boardSettingsGlyph == null)
                boardSettingsGlyph = FinishBoardControlGlyph(sheet, new RectInt(36, 84, 57, 58),
                    hub: new Vector2(27.7f, 28.4f));
            Release(sheet);
        }

        private static Texture2D FinishBoardControlGlyph(Texture2D sheet, RectInt crop, Vector2? hub = null)
        {
            Color[] pixels = sheet.GetPixels(crop.x, sheet.height - crop.yMax, crop.width, crop.height);
            var mask = new float[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color source = pixels[i];
                bool inside = source.r < .835f || source.b - source.r > .155f;
                mask[i] = inside && source.a >= .5f ? 1 : 0;
            }

            // Use the reference only as a silhouette. Interior colors come from the flat glyph palette.
            var exterior = new bool[mask.Length];
            var frontier = new System.Collections.Generic.Queue<int>();
            for (int y = 0; y < crop.height; y++)
                for (int x = 0; x < crop.width; x++)
                    if (x == 0 || y == 0 || x == crop.width - 1 || y == crop.height - 1)
                        VisitExterior(y * crop.width + x);

            while (frontier.Count > 0)
            {
                int i = frontier.Dequeue();
                int x = i % crop.width;
                if (x > 0) VisitExterior(i - 1);
                if (x < crop.width - 1) VisitExterior(i + 1);
                if (i >= crop.width) VisitExterior(i - crop.width);
                if (i < mask.Length - crop.width) VisitExterior(i + crop.width);
            }

            for (int i = 0; i < mask.Length; i++)
                mask[i] = exterior[i] ? 0 : 1;

            var smoothed = new float[mask.Length];
            for (int y = 1; y < crop.height - 1; y++)
                for (int x = 1; x < crop.width - 1; x++)
                {
                    int i = y * crop.width + x;
                    int row = crop.width;
                    smoothed[i] = (4 * mask[i] + 2 * (mask[i - 1] + mask[i + 1] + mask[i - row] + mask[i + row]) +
                        mask[i - row - 1] + mask[i - row + 1] + mask[i + row - 1] + mask[i + row + 1]) / 16;
                }

            return MakeTexture(crop.width * 2, crop.height * 2, (u, v) =>
            {
                float x = u * (crop.width - 1);
                float y = v * (crop.height - 1);
                float opacity = Coverage(x, y);
                if (opacity == 0) return WithAlpha(HeaderGlyphOutline, 0);
                float fill = opacity;
                const float outlineWidth = 3.15f;
                for (int direction = 0; direction < 8; direction++)
                {
                    float angle = direction * (Mathf.PI * .25f);
                    fill = Mathf.Min(fill, Coverage(x + Mathf.Cos(angle) * outlineWidth, y + Mathf.Sin(angle) * outlineWidth));
                }
                if (hub is Vector2 center)
                    fill *= Ease(Mathf.InverseLerp(6.1f, 7.4f,
                        Vector2.Distance(center, new Vector2(x, crop.height - 1 - y))));
                return WithAlpha(Color.Lerp(HeaderGlyphOutline, HeaderGlyphFill, fill), opacity);
            }, mipmaps: true);

            void VisitExterior(int i)
            {
                if (mask[i] != 0 || exterior[i]) return;
                exterior[i] = true;
                frontier.Enqueue(i);
            }

            float Coverage(float x, float y)
            {
                if (x < 0 || y < 0 || x >= crop.width - 1 || y >= crop.height - 1) return 0;
                int left = Mathf.FloorToInt(x), bottom = Mathf.FloorToInt(y);
                int i = bottom * crop.width + left;
                float lower = Mathf.Lerp(smoothed[i], smoothed[i + 1], x - left);
                float upper = Mathf.Lerp(smoothed[i + crop.width], smoothed[i + crop.width + 1], x - left);
                return Ease(Mathf.InverseLerp(.40f, .64f, Mathf.Lerp(lower, upper, y - bottom)));
            }
        }

        private static Color SettingsGlyphPixel(float x, float y)
        {
            Vector2 offset = new(x - .5f, y - .5f);
            float radius = offset.magnitude;
            const float toothSpacing = Mathf.PI / 3;
            float angle = Mathf.Atan2(offset.y, offset.x);
            float localAngle = angle - Mathf.Round(angle / toothSpacing) * toothSpacing;
            float along = radius * Mathf.Cos(localAngle);
            float across = Mathf.Abs(radius * Mathf.Sin(localAngle));
            float tooth = Mathf.Max(Mathf.Abs(along - .36f) - .06f, across - .088f);
            float silhouette = Mathf.Min(radius - .326f, tooth);
            float edge = Mathf.Max(silhouette, .151f - radius);
            float fill = 1 - Ease(Mathf.InverseLerp(-.006f, .008f, edge));
            float opacity = 1 - Ease(Mathf.InverseLerp(.037f, .047f, edge));
            return WithAlpha(Color.Lerp(HeaderGlyphOutline, HeaderGlyphFill, fill), opacity);
        }

        private void DrawSettings()
        {
            float alpha = PopupAlpha;
            DrawVeil(MenuNight, .53f * alpha);
            bool inGame = view == GameView.Play;
            Rect card = new(24, 244, 342, inGame ? 360 : 312);
            RaisedPanel(card, WithAlpha(MenuNight, alpha), WithAlpha(Hex(0x657D72), alpha),
                WithAlpha(Hex(0xC8B79A), alpha), 22);
            Label(new Rect(46, 265, 245, 44), "Settings", WithAlpha(WarmGold, alpha), 28, true);
            DrawCloseButton(SettingsClose, alpha);
            DrawSettingsToggle(MusicToggle, "Music", !musicOff, alpha);
            DrawSettingsToggle(SoundToggle, "Sound effects", !soundOff, alpha);
            DrawSettingsToggle(HapticsToggle, "Haptics", !hapticsOff, alpha);
            if (inGame) DrawOutcomeButton(SettingsMenu, "Main menu", false, alpha);
        }

        private void DrawCloseButton(Rect rect, float alpha)
        {
            Box(rect, WithAlpha(Hex(IsHolding(rect) ? 0x3D6564u : 0x27454Au), alpha),
                WithAlpha(Hex(0x63827A), alpha), 11);
            Vector2 center = rect.center;
            Color ink = WithAlpha(Panel, alpha);
            DrawLine(center + new Vector2(-6, -6), center + new Vector2(6, 6), ink, 2);
            DrawLine(center + new Vector2(-6, 6), center + new Vector2(6, -6), ink, 2);
        }

        private void DrawSettingsToggle(Rect rect, string label, bool enabled, float alpha)
        {
            Box(rect, WithAlpha(Hex(IsHolding(rect) ? 0x315454u : 0x223F44u), alpha),
                WithAlpha(Hex(0x53726D), alpha), 12);
            Label(new Rect(rect.x + 15, rect.y, rect.width - 76, rect.height), label, WithAlpha(Panel, alpha), 16, true);
            Rect thumb = Centered(new Vector2(rect.xMax - 39, rect.center.y), 51, 28);
            PanelRect(thumb, WithAlpha(enabled ? WarmGold : Hex(0x59706E), alpha), 14);
            float x = enabled ? thumb.xMax - 14 : thumb.x + 14;
            PanelRect(Centered(new Vector2(x, thumb.center.y), 18, 18), WithAlpha(enabled ? MenuNight : Panel, alpha), 9);
        }

        private void ReleaseFeedback()
        {
            Release(settingsGlyph);
            Release(boardRestartGlyph);
            Release(boardSettingsGlyph);
            Release(headerButtonFace);
            settingsGlyph = boardRestartGlyph = boardSettingsGlyph = headerButtonFace = null;
            gameAudio?.Release();
        }
    }
}
