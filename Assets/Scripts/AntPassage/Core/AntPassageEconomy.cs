using System;
using System.Globalization;

namespace SaucerAnts
{
    internal sealed class AntPassageEconomy
    {
        internal const int MaximumLives = 5, RefillPrice = 50, ContinuePrice = 30;
        private const long LifeIntervalTicks = 30 * TimeSpan.TicksPerMinute;

        internal int SpentCoins { get; private set; }
        internal int Lives { get; private set; } = MaximumLives;
        internal long NextLifeAt { get; private set; }
        private long failedAt;

        internal bool Load(string value, int earnedCoins, long now, out string legacyAttempt)
        {
            SpentCoins = 0;
            Lives = MaximumLives;
            NextLifeAt = failedAt = 0;
            legacyAttempt = null;
            string[] fields = value.Split('|', 5);
            if (fields.Length < 4 ||
                !int.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int spent) ||
                !int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int lives) ||
                !long.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long next) ||
                !long.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long failure)) return false;

            SpentCoins = Math.Clamp(spent, 0, earnedCoins);
            Lives = Math.Clamp(lives, 0, MaximumLives);
            NextLifeAt = Math.Max(0, next);
            failedAt = Math.Max(0, failure);

            bool abandonedFailure = failedAt != 0;
            if (abandonedFailure)
            {
                long failureTime = Math.Min(failedAt, now);
                RestoreLivesAt(failureTime);
                if (Lives > 0) LoseLifeAt(failureTime);
                failedAt = 0;
            }
            else if (fields.Length == 5 && SpentCoins >= ContinuePrice)
                legacyAttempt = fields[4];

            return RestoreLivesAt(now) || abandonedFailure || fields.Length == 5;
        }

        internal string Serialize() => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}",
            SpentCoins, Lives, NextLifeAt, failedAt);

        internal int Balance(int earnedCoins) => Math.Max(0, earnedCoins - SpentCoins);

        internal void RefundArchivedBay() => SpentCoins -= ContinuePrice;

        internal bool Refresh(long now) => failedAt == 0 && Lives < MaximumLives && RestoreLivesAt(now);

        internal bool MarkFailed(long now)
        {
            if (failedAt != 0) return false;
            RestoreLivesAt(now);
            failedAt = now;
            return true;
        }

        internal bool SpendLife(long now, out bool changed)
        {
            changed = RestoreLivesAt(now);
            if (Lives == 0) return false;

            LoseLifeAt(now);
            failedAt = 0;
            changed = true;
            return true;
        }

        internal void BuyExtraBay(long now)
        {
            SpentCoins += ContinuePrice;
            failedAt = 0;
            RestoreLivesAt(now);
        }

        internal bool TryRefill(int earnedCoins)
        {
            if (Lives != 0 || Balance(earnedCoins) < RefillPrice) return false;
            SpentCoins += RefillPrice;
            Lives = MaximumLives;
            NextLifeAt = 0;
            return true;
        }

        private void LoseLifeAt(long now)
        {
            if (Lives == MaximumLives) NextLifeAt = now + LifeIntervalTicks;
            Lives--;
        }

        private bool RestoreLivesAt(long now)
        {
            if (Lives == MaximumLives)
            {
                bool hadTimer = NextLifeAt != 0;
                NextLifeAt = 0;
                return hadTimer;
            }

            long latest = now + LifeIntervalTicks;
            if (NextLifeAt <= 0 || NextLifeAt > latest)
            {
                NextLifeAt = latest;
                return true;
            }
            if (now < NextLifeAt) return false;

            long intervals = (now - NextLifeAt) / LifeIntervalTicks + 1;
            Lives += (int)Math.Min(intervals, MaximumLives - Lives);
            NextLifeAt = Lives == MaximumLives ? 0 : NextLifeAt + intervals * LifeIntervalTicks;
            return true;
        }
    }
}
