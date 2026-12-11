using System;
using System.Globalization;
using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const string EconomyKey = "AntPassage.Economy.v1";
        private const int MaximumLives = 5, RefillPrice = 50, ContinuePrice = 30;
        private const long LifeIntervalTicks = 30 * TimeSpan.TicksPerMinute;
        private static readonly Rect LivesButton = new(195, 53, 77, 44);
        private static readonly Rect LivesClose = new(302, 265, 44, 44), LivesRefill = new(46, 447, 298, 50);
        private int spentCoins;
        private int Lives { get; set; } = MaximumLives;
        private long nextLifeUtcTicks, failureUtcTicks;
        private string paidAttemptCheckpoint;
        private bool livesOpen;
        private (int Count, long NextLife, int Balance) LivesPopupContent => (Lives, nextLifeUtcTicks, CoinBalance);
        private (int Count, long NextLife, int Balance) dismissedLives;

        private AntPassagePuzzle LoadEconomy()
        {
            spentCoins = 0;
            Lives = MaximumLives;
            nextLifeUtcTicks = failureUtcTicks = 0;
            paidAttemptCheckpoint = null;
            if (!playSession) return null;

            string[] fields = PlayerPrefs.GetString(EconomyKey).Split('|', 5);
            if (fields.Length < 4 ||
                !int.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int spent) ||
                !int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int lives) ||
                !long.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long next) ||
                !long.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long failure)) return null;

            spentCoins = Mathf.Clamp(spent, 0, EarnedCoins);
            Lives = Mathf.Clamp(lives, 0, MaximumLives);
            nextLifeUtcTicks = Math.Max(0, next);
            failureUtcTicks = Math.Max(0, failure);

            long now = DateTime.UtcNow.Ticks;
            bool abandonedFailure = failureUtcTicks != 0;
            bool refundedArchivedBay = false;
            AntPassagePuzzle restoredAttempt = null;
            if (!abandonedFailure && fields.Length == 5 && spentCoins >= ContinuePrice)
            {
                restoredAttempt = AntPassagePuzzle.RestoreExtraBayCheckpoint(fields[4]);
                if (restoredAttempt != null && restoredAttempt.Level < 0)
                {
                    spentCoins -= ContinuePrice;
                    refundedArchivedBay = true;
                    restoredAttempt = null;
                }
                else if (restoredAttempt != null && IsUnlocked(restoredAttempt.Level)) paidAttemptCheckpoint = fields[4];
                else restoredAttempt = null;
            }
            if (abandonedFailure)
            {
                long failedAt = Math.Min(failureUtcTicks, now);
                RestoreLivesAt(failedAt);
                if (Lives > 0) LoseLifeAt(failedAt);
                failureUtcTicks = 0;
            }
            bool restored = RestoreLivesAt(now);
            if (abandonedFailure || restored || refundedArchivedBay) SaveEconomy();
            return restoredAttempt;
        }

        private void SaveEconomy()
        {
            if (!playSession) return;
            WriteEconomy();
            PlayerPrefs.Save();
        }

        private void WriteEconomy()
        {
            if (!playSession) return;
            string value = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}",
                spentCoins, Lives, nextLifeUtcTicks, failureUtcTicks);
            if (paidAttemptCheckpoint != null) value += "|" + paidAttemptCheckpoint;
            PlayerPrefs.SetString(EconomyKey, value);
        }

        private void DiscardPaidAttempt()
        {
            if (paidAttemptCheckpoint == null) return;
            paidAttemptCheckpoint = null;
            SaveEconomy();
        }

        private void RefreshLives()
        {
            // Preserve the life schedule as it stood at failure until the attempt is resolved.
            if (!playSession || failureUtcTicks != 0 || Lives == MaximumLives) return;
            if (RestoreLivesAt(DateTime.UtcNow.Ticks)) SaveEconomy();
        }

        private bool RestoreLivesAt(long now)
        {
            if (Lives == MaximumLives)
            {
                bool hadTimer = nextLifeUtcTicks != 0;
                nextLifeUtcTicks = 0;
                return hadTimer;
            }

            long latest = now + LifeIntervalTicks;
            if (nextLifeUtcTicks <= 0 || nextLifeUtcTicks > latest)
            {
                nextLifeUtcTicks = latest;
                return true;
            }
            if (now < nextLifeUtcTicks) return false;

            long intervals = (now - nextLifeUtcTicks) / LifeIntervalTicks + 1;
            Lives += (int)Math.Min(intervals, MaximumLives - Lives);
            nextLifeUtcTicks = Lives == MaximumLives ? 0 : nextLifeUtcTicks + intervals * LifeIntervalTicks;
            return true;
        }

        private void MarkFailedAttempt()
        {
            if (!playSession || failureUtcTicks != 0) return;
            long now = DateTime.UtcNow.Ticks;
            RestoreLivesAt(now);
            failureUtcTicks = now;
            paidAttemptCheckpoint = null;
            SaveEconomy();
        }

        private void LoseLifeAt(long now)
        {
            if (Lives == MaximumLives) nextLifeUtcTicks = now + LifeIntervalTicks;
            Lives--;
        }

        private bool TryLoseLife()
        {
            long now = DateTime.UtcNow.Ticks;
            bool restored = RestoreLivesAt(now);
            if (Lives <= 0)
            {
                if (restored) SaveEconomy();
                return false;
            }

            LoseLifeAt(now);
            failureUtcTicks = 0;
            paidAttemptCheckpoint = null;
            SaveEconomy();
            return true;
        }

        private bool TryBuyExtraBay()
        {
            if (CoinBalance < ContinuePrice || !puzzle.TryOpenExtraBay()) return false;
            spentCoins += ContinuePrice;
            failureUtcTicks = 0;
            RestoreLivesAt(DateTime.UtcNow.Ticks);
            paidAttemptCheckpoint = puzzle.SaveExtraBayCheckpoint();
            SaveEconomy();
            return true;
        }

        private bool TryRefillLives()
        {
            RefreshLives();
            if (Lives != 0 || CoinBalance < RefillPrice) return false;
            spentCoins += RefillPrice;
            Lives = MaximumLives;
            nextLifeUtcTicks = 0;
            SaveEconomy();
            return true;
        }

        private void OpenLives()
        {
            RefreshLives();
            livesOpen = true;
            BeginPopup();
        }

        private void CloseLives() => CloseLivesWith(LivesPopupContent);

        private void CloseLivesWith((int Count, long NextLife, int Balance) content)
        {
            dismissedLives = content;
            livesOpen = false;
            DismissPopup(Popup.Lives);
        }

        private bool ActivateLives(Vector2 first, Vector2 last)
        {
            if (!livesOpen) return false;
            if (Hit(LivesClose, first, last)) CloseLives();
            else if (Hit(LivesRefill, first, last))
            {
                var previousContent = LivesPopupContent;
                if (TryRefillLives()) CloseLivesWith(previousContent);
            }
            return true;
        }

        private void DrawLivesCounter(Rect button)
        {
            Rect badge = Centered(button.center, button.width, 34);
            Color fill = Hex(IsHolding(button) ? 0x3D6564u : 0x27454Au);
            RaisedPanel(badge, fill, Hex(Lives == 0 ? 0xB27C74u : 0x67817Au), Hex(0xCFBFA1), 11);
            DrawLifeHeart(new Vector2(badge.x + 16, badge.center.y - 1), 16, Lives > 0);
            Label(new Rect(badge.x + 25, badge.y, badge.width - 30, badge.height),
                Lives.ToString(CultureInfo.InvariantCulture), Lives == 0 ? Hex(0xFFC1AC) : Panel, 14, true,
                TextAnchor.MiddleCenter);
        }

        private void DrawCapsuleLives(Rect button, float alpha)
        {
            if (IsHolding(button))
                PanelRect(Centered(button.center, 69, 30), WithAlpha(Hex(0xEFDEC1), alpha), 15);
            DrawLifeHeart(new Vector2(button.x + 22, button.center.y - 1), 16, Lives > 0, alpha);
            Rect count = new(button.x + 31, button.y, 29, button.height);
            Color ink = Lives == 0 ? Hex(0xA04F45) : Navy;
            Label(count, Lives.ToString(CultureInfo.InvariantCulture), WithAlpha(ink, alpha), 15, true,
                TextAnchor.MiddleCenter);
        }

        private void DrawLives()
        {
            float alpha = PopupAlpha;
            var content = closingPopup == Popup.Lives ? dismissedLives : LivesPopupContent;
            DrawVeil(MenuNight, .60f * alpha);
            bool empty = content.Count == 0;
            Rect card = new(24, 244, 342, empty ? 275 : 190);
            RaisedPanel(card, WithAlpha(MenuNight, alpha), WithAlpha(Hex(0x657D72), alpha),
                WithAlpha(Hex(0x101C20), alpha), 22);
            Label(new Rect(46, 265, 244, 44), empty ? "Out of lives" : "Lives", WithAlpha(WarmGold, alpha), 28, true);
            DrawCloseButton(LivesClose, alpha);
            for (int i = 0; i < MaximumLives; i++)
                DrawLifeHeart(new Vector2(123 + 36 * i, 336), 25, i < content.Count, alpha);

            string status = "Your lives are full.";
            if (content.Count < MaximumLives)
            {
                long remaining = Math.Max(0, content.NextLife - DateTime.UtcNow.Ticks);
                long seconds = (remaining + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond;
                status = string.Format(CultureInfo.InvariantCulture, "Next life in {0:00}:{1:00}", seconds / 60, seconds % 60);
            }
            Label(new Rect(46, 373, 298, 30), status, WithAlpha(Panel, alpha), 17, true, TextAnchor.MiddleCenter);
            if (!empty) return;

            bool affordable = content.Balance >= RefillPrice;
            if (!affordable)
                Label(new Rect(46, 408, 298, 26), $"Coin balance · {FormatCoinBalance(content.Balance)}",
                    WithAlpha(Hex(0xD8E4DE), alpha), 13, false, TextAnchor.MiddleCenter);
            DrawOutcomeButton(LivesRefill, $"Refill 5 lives · {RefillPrice} coins", true, alpha * (affordable ? 1 : .42f));
        }

        private static void DrawLifeHeart(Vector2 center, float size, bool filled, float alpha = 1)
        {
            Color edge = Hex(filled ? 0x873E40u : 0x2A3F40u);
            Color face = Hex(filled ? 0xF07A70u : 0x546563u);
            DrawHeartShape(center + new Vector2(0, size * .075f), size, WithAlpha(edge, alpha));
            DrawHeartShape(center, size, WithAlpha(face, alpha));
            if (filled)
                DrawLine(center + new Vector2(-.34f, -.18f) * size, center + new Vector2(-.19f, -.30f) * size,
                    WithAlpha(Hex(0xFFB5A5), alpha), size * .075f);
        }

        private static void DrawHeartShape(Vector2 center, float size, Color color)
        {
            Vector2 core = center + new Vector2(0, size * .08f);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = RotateInDesignSpace(original, core, 45);
            PanelRect(Centered(core, size * .61f, size * .61f), color, size * .08f);
            GUI.matrix = original;
            const float lobe = .57f;
            PanelRect(Centered(center + new Vector2(-.205f, -.15f) * size, lobe * size, lobe * size), color, lobe * size * .5f);
            PanelRect(Centered(center + new Vector2(.205f, -.15f) * size, lobe * size, lobe * size), color, lobe * size * .5f);
        }
    }
}
