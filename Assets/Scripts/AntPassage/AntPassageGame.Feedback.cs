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
        private enum BoardTone { Send, Arrival, Denied, Clear, Stuck }
        private const string SoundOffKey = "AntPassage.SoundOff";
        private const string AudioPath = InterfaceArtPath + "Audio/";
        private const string MusicOffKey = "AntPassage.MusicOff";
        private const string HapticsOffKey = "AntPassage.HapticsOff";
        private static readonly Rect SettingsButton = new(334, 25, 44, 44),
            BoardSettingsButton = new(334, 10, 44, 44);
        private static readonly Rect SettingsClose = new(304, 265, 44, 44);
        private static readonly Rect MusicToggle = new(44, 334, 302, 58), SoundToggle = new(44, 402, 302, 58),
            HapticsToggle = new(44, 470, 302, 58), SettingsMenu = new(44, 538, 302, 46);
        private static readonly string[] ToneNames = { "send", "arrival", "denied", "clear", "stuck" };
        private static readonly float[] ToneVolumes = { .62f, .25f, .24f, .36f, .24f };
        private bool settingsOpen;
        private Popup closingPopup;
        private float popupProgress;
        private bool PopupVisible => settingsOpen || livesOpen || closingPopup != Popup.None;
        private float PopupAlpha => Ease(popupProgress);
        private readonly AudioClip[] boardTones = new AudioClip[5];
        private AudioSource pickupAudio, menuMusic, gardenMusic;
        private AudioClip pickupClip;
        private Texture2D settingsGlyph;
        private bool soundOff, hapticsOff, musicOff;
        private float lastDenial = -1, lastPickupSound = -1;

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
            if (!soundOff && playSession && Time.unscaledTime - lastPickupSound >= .075f)
            {
                lastPickupSound = Time.unscaledTime;
                pickupClip ??= Resources.Load<AudioClip>(AudioPath + "pickup");
                if (pickupClip != null) FeedbackSource().PlayOneShot(pickupClip, .55f);
            }
            PlayPickupHaptic();
        }

        private void PlayPickupHaptic()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!hapticsOff) SaucerAntsPlayPickupHaptic();
#endif
        }

        private AudioSource FeedbackSource()
        {
            if (pickupAudio != null) return pickupAudio;
            pickupAudio = gameObject.AddComponent<AudioSource>();
            pickupAudio.hideFlags = HideFlags.HideAndDontSave;
            pickupAudio.playOnAwake = false;
            return pickupAudio;
        }

        private void PlayBoardTone(BoardTone tone)
        {
            if (soundOff || !playSession) return;
            if (tone == BoardTone.Denied)
            {
                if (Time.unscaledTime - lastDenial < .12f) return;
                lastDenial = Time.unscaledTime;
            }
            int index = (int)tone;
            boardTones[index] ??= Resources.Load<AudioClip>(AudioPath + ToneNames[index]);
            if (boardTones[index] != null) FeedbackSource().PlayOneShot(boardTones[index], ToneVolumes[index]);
        }

        private void ToggleBoardSound()
        {
            soundOff = !soundOff;
            PlayerPrefs.SetInt(SoundOffKey, soundOff ? 1 : 0);
            PlayerPrefs.Save();
            if (soundOff && pickupAudio != null) pickupAudio.Stop();
            if (!soundOff) PlayBoardTone(BoardTone.Send);
        }

        private void ToggleMusic()
        {
            musicOff = !musicOff;
            PlayerPrefs.SetInt(MusicOffKey, musicOff ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ToggleHaptics()
        {
            hapticsOff = !hapticsOff;
            PlayerPrefs.SetInt(HapticsOffKey, hapticsOff ? 1 : 0);
            PlayerPrefs.Save();
            PlayPickupHaptic();
        }

        private void UpdateMusic(float delta)
        {
            if (!playSession) return;
            bool inGarden = view == GameView.Play || view == GameView.Pause || view == GameView.Transition;
            FadeMusic(ref menuMusic, "menu-music", !musicOff && !inGarden ? .34f : 0, delta);
            FadeMusic(ref gardenMusic, "garden-music", !musicOff && inGarden ? .25f : 0, delta);
        }

        private void FadeMusic(ref AudioSource track, string resource, float target, float delta)
        {
            if (track == null)
            {
                if (target <= 0) return;
                AudioClip clip = Resources.Load<AudioClip>(AudioPath + resource);
                if (clip == null) return;
                track = gameObject.AddComponent<AudioSource>();
                track.hideFlags = HideFlags.HideAndDontSave;
                track.playOnAwake = false;
                track.loop = true;
                track.clip = clip;
                track.volume = 0;
                track.Play();
            }

            if (target > 0 && track.volume == 0) track.UnPause();
            float previous = track.volume;
            track.volume = Mathf.MoveTowards(previous, target, .64f * delta);
            if (target == 0 && previous > 0 && track.volume == 0) track.Pause();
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
            touchPresses.Clear();
            EndPress();
        }

        private void DismissPopup(Popup popup)
        {
            closingPopup = popup;
            touchPresses.Clear();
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

        private void DrawSettingsGlyph(Vector2 center, float alpha = 1)
        {
            settingsGlyph ??= MakeTexture(96, 96, SettingsGlyphPixel, mipmaps: true);
            Texture(Centered(center, 33, 33), settingsGlyph, alpha);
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
            return WithAlpha(Color.Lerp(Navy, Hex(0xFDF0D1), fill), opacity);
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
            settingsGlyph = null;
            ReleaseAudioSource(pickupAudio);
            ReleaseAudioSource(menuMusic);
            ReleaseAudioSource(gardenMusic);
            pickupAudio = menuMusic = gardenMusic = null;
            pickupClip = null;
            System.Array.Clear(boardTones, 0, boardTones.Length);
        }

        private static void ReleaseAudioSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            if (Application.isPlaying) Destroy(source);
            else DestroyImmediate(source);
        }
    }
}
