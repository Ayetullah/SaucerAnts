using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const float SplashDuration = 4.55f;
        private const float SplashFadeDuration = .32f;
        private const float SplashTitleHold = .18f;
        private const string InterfaceArtPath = "AntPassage/";

        private static readonly int SplashClock = Shader.PropertyToID("_Seconds");
        private static readonly int SplashFrame = Shader.PropertyToID("_FrameWidth");
        private static readonly int SplashTitleBounds = Shader.PropertyToID("_TitleBounds");
        private static readonly int SplashTitleFill = Shader.PropertyToID("_TitleFill");
        private static readonly Rect SplashTitleRect = new(47, 669, 296, 122);
        private Texture2D splashArtwork, splashBackground, splashMasks;
        private Texture2D splashTitleTrack, splashTitleLit;
        private Material splashMaterial;
        private RenderTexture splashFrame;
        private bool splashArtLoaded;

        private void UpdateSplashAnimation()
        {
            if (!splashArtLoaded)
            {
                splashArtLoaded = true;
                PrepareCinematicAntArt();
                splashBackground = LoadInterfaceTexture("Splash/clean-plate");
                splashTitleTrack = LoadInterfaceTexture("Splash/title-track");
                splashTitleLit = LoadInterfaceTexture("Splash/title-lit");
                Shader shader = Resources.Load<Shader>(InterfaceArtPath + "Splash/Splash");
                if (shader != null && shader.isSupported && splashArtwork != null && splashBackground != null &&
                    splashMasks != null && splashTitleTrack != null && splashTitleLit != null)
                {
                    splashMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    splashMaterial.SetTexture("_CleanTex", splashBackground);
                    splashMaterial.SetTexture("_AntMasks", splashMasks);
                    splashMaterial.SetTexture("_TitleTrack", splashTitleTrack);
                    splashMaterial.SetTexture("_TitleLit", splashTitleLit);
                }
            }
            if (splashMaterial == null) return;

            float aspect = PrepareCinematicFrame(ref splashFrame);
            splashMaterial.SetFloat(SplashClock, viewTime);
            splashMaterial.SetFloat(SplashFrame, Mathf.Clamp(aspect * 1448f / (1086 * .87f), .84f, 1f));
            splashMaterial.SetVector(SplashTitleBounds, new Vector4(
                Mathf.Round(origin.x + SplashTitleRect.x * scale) / Screen.width,
                Mathf.Round(origin.y + SplashTitleRect.y * scale) / Screen.height,
                Mathf.Round(SplashTitleRect.width * scale) / Screen.width,
                Mathf.Round(SplashTitleRect.height * scale) / Screen.height));
            splashMaterial.SetFloat(SplashTitleFill, SplashTitleProgress);
            RenderCinematicFrame(splashArtwork, splashFrame, splashMaterial);
        }

        private void PrepareCinematicAntArt()
        {
            if (splashArtwork == null) splashArtwork = LoadInterfaceTexture("Splash/artwork");
            if (splashMasks == null) splashMasks = LoadInterfaceTexture("Splash/ant-masks", linear: true);
        }

        private static float PrepareCinematicFrame(ref RenderTexture frame)
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            // Cap the render size while keeping the illustration sharp on Retina displays.
            int height = Mathf.Clamp(Screen.height, 1, 1440);
            int width = Mathf.Clamp(Mathf.RoundToInt(height * aspect), 1, 1440);
            if (frame != null && frame.width == width && frame.height == height) return aspect;

            ReleaseCinematicFrame(ref frame);
            frame = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            return aspect;
        }

        private static void RenderCinematicFrame(Texture2D source, RenderTexture frame, Material material)
        {
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, frame, material);
            RenderTexture.active = previous;
        }

        private Texture2D LoadInterfaceTexture(string name, bool linear = false, bool readable = false)
        {
            TextAsset image = Resources.Load<TextAsset>(InterfaceArtPath + name);
            if (image == null) return null;
            Texture2D texture = new(2, 2, TextureFormat.RGBA32, false, linear)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            bool loaded = texture.LoadImage(image.bytes, markNonReadable: !readable);
            Resources.UnloadAsset(image);
            if (loaded) return texture;
            Release(texture);
            return null;
        }

        private void DrawSplash()
        {
            Rect screen = new(-origin.x / scale, -origin.y / scale, Screen.width / scale, Screen.height / scale);
            if (splashFrame != null)
                GUI.DrawTexture(screen, splashFrame, ScaleMode.StretchToFill, false);
            else
            {
                if (splashBackground != null)
                    GUI.DrawTexture(screen, splashBackground, ScaleMode.ScaleAndCrop);
                else
                    DrawVeil(Hex(0x102D3A), 1);
                if (splashTitleLit != null)
                    Texture(SplashTitleRect, splashTitleLit);
                else
                    Label(SplashTitleRect, GameTitle, Hex(0xFFF1CF), 30, true, TextAnchor.MiddleCenter);
            }

            float fade = Ease((viewTime - (SplashDuration - SplashFadeDuration)) / SplashFadeDuration);
            if (fade > 0) DrawVeil(MenuNight, fade);
        }

        private float SplashTitleProgress => Mathf.Clamp01(viewTime / (SplashDuration - SplashFadeDuration - SplashTitleHold));

        private static void ReleaseCinematicFrame(ref RenderTexture frame)
        {
            if (frame == null) return;
            frame.Release();
            Destroy(frame);
            frame = null;
        }

        private void ReleaseSplashAnimation()
        {
            if (!splashArtLoaded) return;
            ReleaseCinematicFrame(ref splashFrame);
            if (splashMaterial != null) Destroy(splashMaterial);
            Release(splashBackground);
            Release(splashTitleTrack);
            Release(splashTitleLit);
            splashMaterial = null;
            splashBackground = null;
            splashTitleTrack = splashTitleLit = null;
            splashArtLoaded = false;
        }
    }
}
