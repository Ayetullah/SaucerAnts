using System.Globalization;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal static class AntPassageLegacyAttempt
    {
        internal static bool TryRead(string checkpoint, out int level, out int specimen)
        {
            level = specimen = -1;
            if (string.IsNullOrEmpty(checkpoint)) return false;
            string[] fields = checkpoint.Split(':');
            if (fields.Length != 5 ||
                !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out specimen) ||
                !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int moves) || moves == 0 ||
                !ulong.TryParse(fields[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong remaining) ||
                fields[3].Length != Columns * Rows || fields[4].Length % 3 != 0) return false;

            level = AntPassageLevels.LevelForSpecimen(specimen);
            AntPassageLevels.Definition definition;
            if (level >= 0) definition = AntPassageLevels.OriginalBoard(level);
            else if (!AntPassageLevels.TryGetArchivedSpecimen(specimen, out definition)) return false;
            if (remaining == 0 || (remaining & ~definition.FullFigure) != 0) return false;

            var counts = new int[definition.ExitCells.Length];
            int removed = 0;
            for (int cell = 0; cell < definition.Yard.Length; cell++)
            {
                char saved = fields[3][cell];
                if (saved == Empty)
                {
                    if (definition.Yard[cell] != Empty) removed++;
                }
                else if (saved != definition.Yard[cell]) return false;
                else counts[AntColors.IndexOf(saved)]++;
            }
            if (moves > removed) return false;

            var formation = new AntPassageFormation();
            formation.OpenExtraSlot();
            for (int i = 0; i < fields[4].Length; i += 3)
            {
                int slot = fields[4][i] - '0', seat = fields[4][i + 1] - 'A';
                char color = fields[4][i + 2];
                int ink = AntColors.IndexOf(color);
                if ((uint)ink >= counts.Length || !formation.TryReserve(new Placement(color, slot, seat))) return false;
                counts[ink]++;
            }

            for (int color = 0; color < counts.Length; color++)
            {
                int grains = 0;
                int first = definition.ColorOffsets[color];
                int end = first + definition.ColorCapacity[color];
                for (int grain = first; grain < end; grain++)
                    if ((remaining & (1UL << grain)) != 0) grains++;
                if (counts[color] != grains) return false;
            }
            return true;
        }
    }
}
