using System.Globalization;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal sealed class AntPassageCampaign
    {
        private const string LegacyProgressKey = "KarincaGecidi.CompletedLevels";
        private const string PreviousProgressKey = "AntPassage.CompletedLevels.v2";
        private const string PreviousCampaignProgressKey = "AntPassage.CampaignProgress.v3";
        private const string ProgressKey = "AntPassage.CampaignProgress.v4";
        private const string LevelRevealsKey = "AntPassage.LevelReveals.v1";
        internal const int CoinsPerLevel = 10;

        private readonly IAntPassageSave save;
        private ulong completedLevels, previouslyUnlockedLevels, archivedCompletions;

        internal ulong PendingCompletions { get; private set; }
        internal ulong PendingUnlocks { get; private set; }
        internal bool IsComplete => completedLevels == (1UL << LevelCount) - 1;
        internal int CompletedCount { get; private set; }
        private int archivedCount;
        internal int EarnedCoins => (CompletedCount + archivedCount) * CoinsPerLevel;

        internal AntPassageCampaign(IAntPassageSave save) => this.save = save;

        internal void Load(bool readSave)
        {
            completedLevels = previouslyUnlockedLevels = archivedCompletions = 0;
            CompletedCount = archivedCount = 0;
            PendingCompletions = PendingUnlocks = 0;
            if (!readSave) return;

            ReadProgress();
            string[] fields = save.GetString(LevelRevealsKey).Split('|');
            if (fields.Length != 2) return;
            if (TryReadMask(fields[0], out ulong completions))
                PendingCompletions = AntPassageLevels.ToCampaignMask(completions) & completedLevels;
            if (TryReadMask(fields[1], out ulong unlocks))
                PendingUnlocks = AntPassageLevels.ToCampaignMask(unlocks) &
                    ((completedLevels << 1) | previouslyUnlockedLevels) & ~completedLevels;
        }

        private void ReadProgress()
        {
            if (TryReadProgress(ProgressKey, out ulong completed, out ulong unlocked))
            {
                // These two active levels followed archived boards in the previous order.
                if ((completed & (1UL << 41)) != 0) unlocked |= 1UL << 12;
                if ((completed & (1UL << 42)) != 0) unlocked |= 1UL << 18;
            }
            else if (TryReadProgress(PreviousCampaignProgressKey, out completed, out unlocked))
                unlocked |= AntPassageLevels.PreviouslyOpenSpecimens(completed);
            else
            {
                if (!TryReadMask(save.GetString(PreviousProgressKey), out completed))
                    completed = (ulong)(save.GetInt(LegacyProgressKey) & 7);
                // Earlier saves used specimen IDs in order.
                unlocked = (completed << 1) & ~completed;
            }
            archivedCompletions = completed & AntPassageLevels.ArchivedSpecimenMask;
            previouslyUnlockedLevels = AntPassageLevels.ToCampaignMask(unlocked);
            completedLevels = AntPassageLevels.ToCampaignMask(completed);
            CompletedCount = CountBits(completedLevels);
            archivedCount = CountBits(archivedCompletions);
        }

        internal bool IsCompleted(int level) => (uint)level < LevelCount && (completedLevels & (1UL << level)) != 0;

        internal bool IsUnlocked(int level) => (uint)level < LevelCount &&
            (level == 0 || IsCompleted(level) || IsCompleted(level - 1) ||
                (previouslyUnlockedLevels & (1UL << level)) != 0);

        internal int NextUnfinishedLevel()
        {
            for (int level = 0; level < LevelCount; level++)
                if (!IsCompleted(level)) return level;
            return 0;
        }

        internal bool TryComplete(int level)
        {
            if ((uint)level >= LevelCount || IsCompleted(level)) return false;
            ulong bit = 1UL << level;
            if (level + 1 < LevelCount && !IsUnlocked(level + 1)) PendingUnlocks |= bit << 1;
            PendingUnlocks &= ~bit;
            PendingCompletions |= bit;
            completedLevels |= bit;
            CompletedCount++;
            save.SetString(ProgressKey, SerializeMasks(AntPassageLevels.ToSpecimenMask(completedLevels) | archivedCompletions,
                AntPassageLevels.ToSpecimenMask(previouslyUnlockedLevels)));
            SaveReveals();
            return true;
        }

        internal void ConsumeReveals(ulong completions, ulong unlocks)
        {
            PendingCompletions &= ~completions;
            PendingUnlocks &= ~unlocks;
            SaveReveals();
        }

        private void SaveReveals()
        {
            save.SetString(LevelRevealsKey, SerializeMasks(AntPassageLevels.ToSpecimenMask(PendingCompletions),
                AntPassageLevels.ToSpecimenMask(PendingUnlocks)));
            save.Save();
        }

        private bool TryReadProgress(string key, out ulong completed, out ulong unlocked)
        {
            completed = unlocked = 0;
            string[] fields = save.GetString(key).Split('|');
            return fields.Length == 2 && TryReadMask(fields[0], out completed) && TryReadMask(fields[1], out unlocked);
        }

        private static bool TryReadMask(string value, out ulong mask) =>
            ulong.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out mask);

        private static string SerializeMasks(ulong first, ulong second) =>
            string.Format(CultureInfo.InvariantCulture, "{0:X}|{1:X}", first, second);

        private static int CountBits(ulong mask)
        {
            int count = 0;
            for (; mask != 0; mask &= mask - 1) count++;
            return count;
        }
    }
}
