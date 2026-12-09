using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class SaucerAntsGame
    {
        private static readonly Color Ink = new Color32(15, 24, 31, 248);
        private static readonly Color Panel = new Color32(26, 41, 48, 245);
        private static readonly Color Paper = new Color32(239, 245, 230, 255);
        private static readonly Color Muted = new Color32(177, 197, 185, 255);
        private static readonly Color Mint = new Color32(104, 231, 194, 255);
        private static readonly Color Alert = new Color32(255, 151, 112, 255);
        private GUIStyle label;
        private GUIStyle action;

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { clipping = TextClipping.Overflow, richText = false };
            action ??= new GUIStyle(GUIStyle.none) { alignment = TextAnchor.MiddleCenter };

            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            if (phase == Phase.Rescue)
                DrawHud(width, height);
            else
                DrawCard(width, height);

            GUI.matrix = previousMatrix;
        }

        private void DrawHud(float width, float height)
        {
            Rect status = new(32f, 28f, 315f, 105f);
            Fill(status, Ink);
            Fill(new Rect(status.x, status.y, 3f, status.height), Mint);
            Text(new Rect(48f, 39f, 280f, 26f), "SAUCERANTS", 19, Paper, FontStyle.Bold);
            Text(new Rect(48f, 73f, 189f, 26f), $"Kurtarılan   {rescued} / {Goal}", 19, Mint, FontStyle.Bold);
            Fill(new Rect(48f, 110f, 283f, 5f), Panel);
            Fill(new Rect(48f, 110f, 283f * Mathf.Clamp01((float)rescued / Goal), 5f), Mint);

            Rect telemetry = new(width - 285f, 28f, 253f, 105f);
            Fill(telemetry, Ink);
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, RoundTime - elapsed));
            Text(new Rect(telemetry.x + 16f, 40f, 95f, 26f), "KALAN SÜRE", 14, Muted, FontStyle.Bold);
            Text(new Rect(telemetry.x + 132f, 39f, 103f, 29f), $"{seconds / 60}:{seconds % 60:00}", 25,
                seconds <= 15 ? Alert : Paper, FontStyle.Bold, TextAnchor.MiddleRight);
            Text(new Rect(telemetry.x + 16f, 85f, 70f, 24f), "KARGO", 14, Muted, FontStyle.Bold);
            for (int i = 0; i < Capacity; i++)
                Fill(new Rect(telemetry.x + 104f + i * 22f, 90f, 15f, 13f), i < cargo.Count ? Mint : Panel);

            string instruction = cargo.Count == Capacity ? "Kargo dolu. Yeşil iniş alanına dön."
                : docking > 0f ? "İniş alanında bekle…"
                : lifting ? "Çekim ışını açık"
                : "WASD / Oklar  Uçuş       BOŞLUK  Çekim ışını       R  Yeniden başlat";
            Rect footer = new((width - 650f) * 0.5f, height - 62f, 650f, 36f);
            Fill(footer, Ink);
            Text(footer, instruction, 16, cargo.Count == Capacity ? Mint : Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

            if (toastTime > 0f)
            {
                Rect notice = new((width - 466f) * 0.5f, height - 118f, 466f, 37f);
                Fill(notice, Ink);
                Text(notice, toast, 16, recovery > 0f ? Alert : Mint, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        private void DrawCard(float width, float height)
        {
            Fill(new Rect(0f, 0f, width, height), new Color(0.025f, 0.046f, 0.065f, 0.55f));
            Rect card = new((width - 600f) * 0.5f, (height - 382f) * 0.5f, 600f, 382f);
            Fill(card, Ink);
            Fill(new Rect(card.x, card.y, card.width, 4f), phase == Phase.Timeout ? Alert : Mint);
            float x = card.x + 41f;
            float y = card.y;
            Text(new Rect(x, y + 32f, 518f, 26f), "KARINCA KURTARMA GÖREVİ", 16, Mint, FontStyle.Bold);

            string title = phase == Phase.Briefing ? "SaucerAnts" : phase == Phase.Victory ? "Görev tamamlandı" : "Süre doldu";
            Text(new Rect(x, y + 65f, 518f, 76f), title, 52, Paper, FontStyle.Bold);
            if (phase == Phase.Briefing)
            {
                Text(new Rect(x, y + 151f, 518f, 26f), "90 saniyede 18 karıncayı yeşil iniş alanına taşı.", 20, Paper);
                Text(new Rect(x, y + 185f, 518f, 26f), "En fazla 6 karınca taşıyabilirsin. Kırmızı devriyelerden kaç.", 17, Muted);
                Text(new Rect(x, y + 238f, 518f, 26f), "WASD / Oklar   Uçuş       BOŞLUK   Çekim ışını", 17, Mint, FontStyle.Bold);
            }
            else
            {
                Text(new Rect(x, y + 154f, 518f, 26f), $"Güvenli bölgeye ulaşan karınca sayısı  {rescued} / {Goal}", 20, Paper);
            }

            Rect button = new(x, y + 294f, 248f, 50f);
            bool hover = button.Contains(Event.current.mousePosition);
            Fill(button, hover ? Paper : Mint);
            string buttonLabel = phase == Phase.Briefing ? "GÖREVE BAŞLA" : "YENİDEN OYNA";
            action.fontSize = 17;
            action.fontStyle = FontStyle.Bold;
            action.normal.textColor = Ink;
            action.hover.textColor = Ink;
            action.active.textColor = Ink;
            if (GUI.Button(button, buttonLabel, action))
                ResetRound(Phase.Rescue);
            Text(new Rect(x + 272f, y + 294f, 220f, 50f), "veya ENTER", 16, Muted);
        }

        private static void Fill(Rect rect, Color color)
        {
            if (rect.width <= 0f)
                return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Text(Rect rect, string contents, int size, Color color, FontStyle style = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.normal.textColor = color;
            GUI.Label(rect, contents, label);
        }
    }
}
