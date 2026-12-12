using System.Collections.Generic;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal sealed class AntPassageFormation
    {
        private readonly char[] colors = new char[SlotCount + 1];
        private readonly int[] seats = new int[SlotCount + 1];
        private readonly int[] counts = new int[SlotCount + 1];
        internal int SlotTotal { get; private set; } = SlotCount;

        internal char SlotColor(int slot) => counts[slot] == 0 ? Empty : colors[slot];
        internal int FreeSpace(int slot) => (uint)slot < SlotTotal ? SlotCapacity - counts[slot] : 0;

        internal int Count(char color)
        {
            int count = 0;
            for (int slot = 0; slot < SlotTotal; slot++)
                if (SlotColor(slot) == color) count += counts[slot];
            return count;
        }

        internal int SlotFor(char color)
        {
            int firstEmpty = -1;
            for (int slot = 0; slot < SlotTotal; slot++)
            {
                char occupant = SlotColor(slot);
                if (occupant == color) return slot;
                if (occupant == Empty && firstEmpty < 0) firstEmpty = slot;
            }
            return firstEmpty;
        }

        internal IReadOnlyList<Placement> Reserve(int slot, char color, int count)
        {
            var arrivals = new List<Placement>(count);
            for (int seat = 0; seat < SlotCapacity && arrivals.Count < count; seat++)
            {
                var ant = new Placement(color, slot, seat);
                if (TryReserve(ant)) arrivals.Add(ant);
            }
            return arrivals.AsReadOnly();
        }

        internal bool TryReserve(Placement ant)
        {
            if ((uint)ant.Slot >= SlotTotal || (uint)ant.Seat >= SlotCapacity) return false;
            int bit = 1 << ant.Seat;
            int slot = ant.Slot;
            if ((seats[slot] & bit) != 0 || (counts[slot] != 0 && colors[slot] != ant.Color)) return false;
            colors[slot] = ant.Color;
            seats[slot] |= bit;
            counts[slot]++;
            return true;
        }

        internal void Release(Placement ant)
        {
            int bit = 1 << ant.Seat;
            if ((seats[ant.Slot] & bit) == 0 || colors[ant.Slot] != ant.Color) return;
            seats[ant.Slot] &= ~bit;
            counts[ant.Slot]--;
        }

        internal void OpenExtraSlot() => SlotTotal = SlotCount + 1;
    }
}
