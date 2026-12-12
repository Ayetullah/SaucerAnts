using System.Globalization;
using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private static readonly Rect BoardStatusFrame = new(118, 56, 154, 38);
        private static readonly Vector2 BoardCoinCenter = StatusCoinCenter(BoardStatusFrame);
        private Texture2D coinIcon;
        private int shownCoinCount;
        private string shownCoinText;

        private static Vector2 StatusCoinCenter(Rect frame) => new(frame.x + 21, frame.center.y);

        private void DrawBoardStatus() => DrawStatusCapsule(BoardStatusFrame, LivesButton, 1,
            1 - Ease(CoinLandingAge() / .16f));

        private void DrawStatusCapsule(Rect frame, Rect livesButton, float alpha, float pulse = 0)
        {
            RaisedPanel(frame, WithAlpha(Hex(0xFBF4E5), alpha), WithAlpha(Hex(0xD9C7A5), alpha),
                WithAlpha(Hex(0xE5D8BF), alpha), frame.height * .5f);
            PanelRect(Centered(frame.center, 1, 18), WithAlpha(Hex(0xE1CFAD), alpha), .5f);

            DrawGoldCoin(StatusCoinCenter(frame), 22 + 3 * pulse, alpha);
            Rect valueRect = new(frame.x + 33, frame.y, 41, frame.height);
            string value = VisibleCoinText();
            Label(valueRect, value, WithAlpha(Navy, alpha),
                Mathf.Min(15, 72 / value.Length), true, TextAnchor.MiddleCenter);
            DrawCapsuleLives(livesButton, alpha);
        }

        private void DrawCoinCounter(Rect counter)
        {
            float pulse = 1 - Ease(CoinLandingAge() / .16f);
            Color edge = Color.Lerp(Hex(0x67817A), Hex(0xEAB765), pulse);
            RaisedPanel(counter, Hex(0x27454A), edge, Hex(0xCFBFA1), 11);
            DrawGoldCoin(new Vector2(counter.x + 14, counter.center.y), 21 + 2 * pulse, 1);
            Rect valueRect = new(counter.x + 25, counter.y, 31, counter.height);
            string value = VisibleCoinText();
            Label(valueRect, value, Color.Lerp(Panel, WarmGold, pulse), Mathf.Min(14, 60 / value.Length), true,
                TextAnchor.MiddleCenter);
        }

        private string VisibleCoinText()
        {
            int balance = VisibleCoinBalance;
            if (shownCoinText == null || shownCoinCount != balance)
            {
                shownCoinCount = balance;
                shownCoinText = FormatCoinBalance(balance);
            }
            return shownCoinText;
        }

        private static string FormatCoinBalance(int balance)
        {
            if (balance < 1_000) return balance.ToString(CultureInfo.InvariantCulture);

            (int divisor, string suffix) = balance switch
            {
                >= 1_000_000_000 => (1_000_000_000, "b"),
                >= 1_000_000 => (1_000_000, "m"),
                _ => (1_000, "k")
            };
            decimal units = decimal.Truncate((decimal)balance * 10 / divisor) / 10;
            return units.ToString("0.#", CultureInfo.InvariantCulture) + suffix;
        }

        private void DrawCoinReward(float alpha)
        {
            if (pendingCoinReward <= 0 || alpha <= 0) return;
            Rect badge = Centered(CoinRewardCenter, 73, 25);
            Box(badge, WithAlpha(Hex(0x31504D), alpha), WithAlpha(Hex(0x9C8960), alpha), 12);
            DrawGoldCoin(CoinRewardCenter + new Vector2(-20, 0), 19, alpha);
            Label(new Rect(badge.x + 32, badge.y, 35, badge.height), $"+{pendingCoinReward}",
                WithAlpha(WarmGold, alpha), 15, true, TextAnchor.MiddleCenter);
        }

        private void DrawCoinFlight()
        {
            Vector2 start = CoinRewardCenter + new Vector2(-20, 0);
            for (int coin = 0; coin < CoinFlightCount; coin++)
            {
                float time = (coinFlightElapsed - coin * CoinFlightInterval) / CoinTravelTime;
                if (time < 0 || time >= 1) continue;

                float spread = coin - (CoinFlightCount - 1) * .5f;
                Vector2 bend = new(234 + spread * 22, 164 + spread * 14);
                for (int trail = 2; trail >= 1; trail--)
                {
                    float lag = time - trail * .045f;
                    if (lag < 0) continue;
                    Vector2 mote = CoinArc(start, bend, lag);
                    float opacity = (1 - time) * (trail == 1 ? .58f : .32f);
                    PanelRect(Centered(mote, 4 - trail, 4 - trail), WithAlpha(WarmGold, opacity), 2);
                }

                float width = Mathf.Lerp(.52f, 1, Mathf.Abs(Mathf.Cos((time + coin * .11f) * Mathf.PI * 2)));
                float diameter = Mathf.Lerp(20, 14, time) + Mathf.Sin(time * Mathf.PI) * 3;
                DrawGoldCoin(CoinArc(start, bend, time), diameter, 1, width);
            }

            float landing = Mathf.Clamp01(CoinLandingAge() / .13f);
            if (landing >= 1) return;
            for (int spark = 0; spark < 3; spark++)
            {
                float angle = (1.1f + spark * .8f) * Mathf.PI;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 tip = BoardCoinCenter + direction * Mathf.Lerp(9, 19, Ease(landing));
                DrawLine(tip, tip + direction * 2.7f, WithAlpha(Hex(0xFFE2A1), 1 - landing), 1.3f);
            }
        }

        private void PlayCoinLandingTick()
        {
            if (!soundOff && playSession) gameAudio.PlayPickup(.30f);
        }

        private float CoinLandingAge()
        {
            int arrived = CoinFlightActive ? CoinsArrived(coinFlightElapsed) : 0;
            return arrived > 0 ? coinFlightElapsed - CoinTravelTime - (arrived - 1) * CoinFlightInterval : 1;
        }

        private static Vector2 CoinArc(Vector2 start, Vector2 bend, float time)
        {
            float travel = Ease(time);
            return Vector2.Lerp(Vector2.Lerp(start, bend, travel), Vector2.Lerp(bend, BoardCoinCenter, travel), travel);
        }

        private void DrawGoldCoin(Vector2 center, float diameter, float alpha, float width = 1)
        {
            if (coinIcon == null) coinIcon = MakeTexture(96, 96, GoldCoinPixel, mipmaps: true);
            Texture(Centered(center, diameter * width, diameter), coinIcon, alpha);
        }

        private static Color GoldCoinPixel(float x, float y)
        {
            Vector2 face = new Vector2(x - .5f, y - .53f) / .45f;
            float radius = face.magnitude;
            float lipRadius = (face + new Vector2(0, .12f)).magnitude;
            float faceAlpha = 1 - Ease((radius - .98f) / .035f);
            float lipAlpha = (1 - Ease((lipRadius - .98f) / .035f)) * (1 - faceAlpha);
            float opacity = faceAlpha + lipAlpha;
            if (opacity <= 0) return Color.clear;

            float light = Vector2.Dot(face, new Vector2(-.46f, .89f));
            float rimLight = .5f + .5f * light / Mathf.Max(radius, .01f);
            float glow = Mathf.Clamp01(.22f + .62f * radius * radius + .23f * light);
            Color gold = Color.Lerp(Hex(0xE8AE2D), Hex(0xFFDA70), glow);
            // The shallow groove separates the blank face from the raised ring.
            Color groove = Color.Lerp(Hex(0xBF8525), Hex(0xE4AC43), rimLight);
            Color bevel = Color.Lerp(Hex(0xF4B93C), Hex(0xFFF0A1), rimLight);
            Color crest = Color.Lerp(Hex(0xD79729), Hex(0xFFE481), rimLight);
            gold = Color.Lerp(gold, groove, Ease((radius - .69f) / .065f));
            gold = Color.Lerp(gold, bevel, Ease((radius - .775f) / .06f));
            gold = Color.Lerp(gold, crest, Ease((radius - .91f) / .08f));
            Color lip = Color.Lerp(Hex(0xA86D1D), Hex(0xDB9A2E), 1 - Ease((lipRadius - .84f) / .17f));
            return WithAlpha(Color.Lerp(lip, gold, faceAlpha / opacity), opacity);
        }
    }
}
