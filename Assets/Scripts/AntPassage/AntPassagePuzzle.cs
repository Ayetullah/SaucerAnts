using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SaucerAnts
{
    internal sealed class AntPassagePuzzle
    {
        internal const int Columns = 8, Rows = 9;
        internal const int SlotCount = 3, SlotCapacity = 25;
        internal const char Empty = '.';
        internal const string AntColors = "PMYRVTLGKCNBW";
        internal const int TotalHealth = 60;

        // The four introductory boards share the original exits and grain counts.
        internal static readonly int[] ExitCells = { 17, 37, 61 };
        internal static readonly int[] ColorCapacity = { 27, 15, 18 };
        internal static readonly int[] ColorOffsets = { 0, ColorCapacity[0], ColorCapacity[0] + ColorCapacity[1] };
        internal const ulong FullFigure = (1UL << TotalHealth) - 1;

        internal readonly struct GrainContact
        {
            internal readonly int Grain;
            internal readonly int[] Route;

            internal GrainContact(int grain, int[] route)
            {
                Grain = grain;
                Route = route;
            }
        }

        internal sealed class GrainLayers
        {
            private readonly int[] owners, parents, frontier;
            private readonly int[] contacts, contactOrder, colorCapacity, colorOffsets;
            private readonly int width;
            private ulong mapped = ulong.MaxValue, exposed;

            internal GrainLayers(int[] owners, int width, AntPassageLevels.Definition definition)
            {
                this.owners = owners;
                this.width = width;
                parents = new int[owners.Length];
                frontier = new int[owners.Length];
                contacts = new int[definition.TotalGrains];
                contactOrder = new int[definition.TotalGrains];
                colorCapacity = definition.ColorCapacity;
                colorOffsets = definition.ColorOffsets;
            }

            internal ulong Exposed(ulong remaining)
            {
                MapExterior(remaining);
                return exposed;
            }

            internal bool HasContact(ulong remaining, int color) => FirstContact(remaining, color, 0) >= 0;

            internal bool TryGetContact(ulong remaining, int color, out GrainContact target, ulong reserved = 0)
            {
                int grain = FirstContact(remaining, color, reserved);
                if (grain >= 0)
                {
                    int pixel = contacts[grain];
                    int current = parents[pixel];
                    int turn = pixel;
                    var route = new List<int> { pixel };
                    while (current >= 0)
                    {
                        int previous = parents[current];
                        if (previous < 0 || turn - current != current - previous)
                            route.Add(current);
                        turn = current;
                        current = previous;
                    }
                    route.Reverse();
                    target = new GrainContact(grain, route.ToArray());
                    return true;
                }

                target = default;
                return false;
            }

            internal ulong PreviewContacts(ulong remaining, int color, ulong reserved, int waiting, int dispatched)
            {
                ulong grains = 0;
                for (int i = 0; i < waiting + dispatched; i++)
                {
                    int grain = FirstContact(remaining, color, reserved);
                    if (grain < 0) break;
                    ulong bit = 1UL << grain;
                    reserved |= bit;
                    if (i >= waiting) grains |= bit;
                }
                return grains;
            }

            private int FirstContact(ulong remaining, int color, ulong reserved)
            {
                if ((uint)color >= colorCapacity.Length) return -1;
                MapExterior(remaining);
                int first = colorOffsets[color], limit = first + colorCapacity[color];
                int best = -1;
                for (int grain = first; grain < limit; grain++)
                    if (contacts[grain] >= 0 && (reserved & (1UL << grain)) == 0 &&
                        (best < 0 || contactOrder[grain] < contactOrder[best])) best = grain;
                return best;
            }

            // Explore empty space from the waiting line, including passages around the whole outline.
            private void MapExterior(ulong remaining)
            {
                if (mapped == remaining) return;
                mapped = remaining;
                exposed = 0;
                Array.Fill(contacts, -1);
                Array.Fill(parents, -2);
                int start = width / 2, head = 0, tail = 0, rank = 0;
                parents[start] = -1;
                frontier[tail++] = start;
                while (head < tail)
                {
                    int pixel = frontier[head++];
                    int x = pixel % width;
                    if (pixel >= width) Visit(pixel - width, pixel);
                    if (x > 0) Visit(pixel - 1, pixel);
                    if (x < width - 1) Visit(pixel + 1, pixel);
                    if (pixel < owners.Length - width) Visit(pixel + width, pixel);
                }

                void Visit(int pixel, int from)
                {
                    if (parents[pixel] != -2) return;
                    parents[pixel] = from;
                    int grain = owners[pixel];
                    if (grain >= 0 && (remaining & (1UL << grain)) != 0)
                    {
                        exposed |= 1UL << grain;
                        if (contacts[grain] < 0)
                        {
                            contacts[grain] = pixel;
                            contactOrder[grain] = rank++;
                        }
                        return;
                    }
                    frontier[tail++] = pixel;
                }
            }
        }

        internal static int LevelCount => AntPassageLevels.Count;

        internal enum Outcome { Playing, Won, Overflow, Blocked }
        internal enum ObstacleKind { None, Hidden, Frozen, Key }

        internal readonly struct BoardObstacle
        {
            internal readonly ObstacleKind Kind;
            internal readonly int Cell, Target;

            private BoardObstacle(ObstacleKind kind, int cell, int target)
            {
                Kind = kind;
                Cell = cell;
                Target = target;
            }

            internal static BoardObstacle HiddenAt(int cell) => new(ObstacleKind.Hidden, cell, 1);
            internal static BoardObstacle FrozenAt(int cell, int neighbors) => new(ObstacleKind.Frozen, cell, neighbors);
            internal static BoardObstacle KeyAtExit(int cell, char lockedColor) =>
                new(ObstacleKind.Key, cell, AntColors.IndexOf(lockedColor));
        }

        internal readonly struct Placement
        {
            internal readonly char Color;
            internal readonly int Slot, Seat;
            internal Placement(char color, int slot, int seat) { Color = color; Slot = slot; Seat = seat; }
        }
        internal sealed class Group
        {
            internal readonly List<int> Ants = new();
            internal readonly int[] Parents = new int[Columns * Rows];
        }
        internal sealed class Dispatch
        {
            internal readonly Group Group;
            internal readonly List<Placement> Arrivals = new();
            internal Dispatch(Group group) => Group = group;
        }

        internal readonly int Level;
        internal readonly AntPassageLevels.Definition Definition;
        internal readonly char[] Cells;
        internal readonly List<Placement> Waiting;
        private readonly int[] reachQueue = new int[Columns * Rows], reachProbe = new int[Columns * Rows];
        private readonly bool[] holes = new bool[Columns * Rows];
        internal ulong RemainingGrains { get; private set; }
        internal int Moves { get; private set; }
        internal int Hits { get; private set; }
        internal Outcome Result { get; private set; }
        internal int WaitingSlotCount { get; private set; } = SlotCount;

        internal bool CanOpenExtraBay
        {
            get
            {
                if (Result != Outcome.Overflow || WaitingSlotCount != SlotCount) return false;
                for (int exit = 0; exit < Definition.ExitCells.Length; exit++)
                    if (WaitingSlot(exit) < 0 && HasReachableAnt(exit)) return true;
                return false;
            }
        }

        internal AntPassagePuzzle(int level) : this(level, AntPassageLevels.Get(level)) { }

        private AntPassagePuzzle(int level, AntPassageLevels.Definition definition)
        {
            Level = level;
            Definition = definition;
            Cells = Definition.Yard.ToCharArray();
            Waiting = new List<Placement>();
            RemainingGrains = Definition.FullFigure;
            foreach (int hole in Definition.ExitCells) holes[hole] = true;
        }

        internal Group Reach(int exit)
        {
            var group = new Group();
            if ((uint)exit < Definition.ExitCells.Length) ScanReach(exit, group);
            return group;
        }

        internal BoardObstacle ObstacleAt(int cell)
        {
            foreach (BoardObstacle obstacle in Definition.Obstacles)
                if (obstacle.Cell == cell) return obstacle;
            return default;
        }

        internal bool IsExitLocked(int exit)
        {
            foreach (BoardObstacle obstacle in Definition.Obstacles)
                if (obstacle.Kind == ObstacleKind.Key && obstacle.Target == exit && ObstacleRemaining(obstacle) > 0)
                    return true;
            return false;
        }

        // These conditions are derived from the yard so a saved attempt restores the same obstacles.
        internal int ObstacleRemaining(BoardObstacle obstacle)
        {
            int cell = obstacle.Cell;
            if (obstacle.Kind == ObstacleKind.None) return 0;
            if (obstacle.Kind == ObstacleKind.Key)
            {
                int source = Array.IndexOf(Definition.ExitCells, cell);
                if (source < 0) return 0;
                char color = AntColors[source];
                for (int index = 0; index < Cells.Length; index++)
                    if (Definition.Yard[index] == color && Cells[index] == Empty) return 0;
                return 1;
            }
            if (Cells[cell] == Empty) return 0;

            int remaining = obstacle.Target;
            if (cell >= Columns && Cleared(cell - Columns)) remaining--;
            if (cell % Columns > 0 && Cleared(cell - 1)) remaining--;
            if (cell % Columns < Columns - 1 && Cleared(cell + 1)) remaining--;
            if (cell < Cells.Length - Columns && Cleared(cell + Columns)) remaining--;
            return Math.Max(0, remaining);

            bool Cleared(int neighbor) => Definition.Yard[neighbor] != Empty && Cells[neighbor] == Empty;
        }

        private bool HasReachableAnt(int exit) => Array.IndexOf(Cells, AntColors[exit]) >= 0 && ScanReach(exit, null);

        private bool ScanReach(int exit, Group group)
        {
            if (IsExitLocked(exit)) return false;
            char color = AntColors[exit];
            int hole = Definition.ExitCells[exit];
            int[] parents = group?.Parents ?? reachProbe;
            Array.Fill(parents, -2);
            parents[hole] = -1;
            int head = 0, tail = 1;
            reachQueue[0] = hole;
            while (head < tail)
            {
                int from = reachQueue[head++];
                int x = from % Columns;
                if (from >= Columns && Visit(from - Columns, from)) return true;
                if (x > 0 && Visit(from - 1, from)) return true;
                if (x < Columns - 1 && Visit(from + 1, from)) return true;
                if (from < Cells.Length - Columns && Visit(from + Columns, from)) return true;
            }
            return group != null && group.Ants.Count != 0;

            bool Visit(int cell, int parent)
            {
                if (parents[cell] != -2 || holes[cell]) return false;
                char occupant = Cells[cell];
                if (occupant != Empty && occupant != color) return false;
                if (occupant == color)
                {
                    BoardObstacle obstacle = ObstacleAt(cell);
                    if (obstacle.Kind is ObstacleKind.Hidden or ObstacleKind.Frozen && ObstacleRemaining(obstacle) > 0)
                        return false;
                    if (group == null) return true;
                    group.Ants.Add(cell);
                }
                parents[cell] = parent;
                reachQueue[tail++] = cell;
                return false;
            }
        }

        internal char SlotColor(int slot)
        {
            foreach (Placement ant in Waiting)
                if (ant.Slot == slot) return ant.Color;
            return Empty;
        }

        internal int WaitingSlot(int exit)
        {
            if ((uint)exit >= Definition.ExitCells.Length) return -1;

            int firstEmpty = -1;
            char color = AntColors[exit];
            for (int slot = 0; slot < WaitingSlotCount; slot++)
            {
                char occupant = SlotColor(slot);
                if (occupant == color) return slot;
                if (occupant == Empty && firstEmpty < 0) firstEmpty = slot;
            }
            return firstEmpty;
        }

        internal int FreeWaitingSpace(int slot)
        {
            if ((uint)slot >= WaitingSlotCount) return 0;
            int free = SlotCapacity;
            foreach (Placement ant in Waiting)
                if (ant.Slot == slot) free--;
            return free;
        }

        internal bool CanSend(int exit)
        {
            return Result == Outcome.Playing && FreeWaitingSpace(WaitingSlot(exit)) > 0 && HasReachableAnt(exit);
        }

        internal Group PreviewExit(int exit) => PreviewExit(exit, out _);

        private Group PreviewExit(int exit, out int slot)
        {
            slot = WaitingSlot(exit);
            if (Result != Outcome.Playing) return null;
            int room = FreeWaitingSpace(slot);
            if (room == 0) return null;
            var group = Reach(exit);
            if (group.Ants.Count == 0) return null;
            if (room < group.Ants.Count) group.Ants.RemoveRange(room, group.Ants.Count - room);
            return group;
        }

        internal Dispatch Send(int exit)
        {
            Group group = PreviewExit(exit, out int slot);
            if (group == null) return null;
            var dispatch = new Dispatch(group);
            PlanSeats(slot, AntColors[exit], group.Ants.Count, dispatch.Arrivals);
            Waiting.AddRange(dispatch.Arrivals);
            foreach (int cell in group.Ants) Cells[cell] = Empty;
            Moves++;
            return dispatch;
        }

        private void PlanSeats(int slot, char color, int count, List<Placement> arrivals)
        {
            int taken = 0;
            foreach (Placement ant in Waiting)
                if (ant.Slot == slot) taken |= 1 << ant.Seat;
            for (int seat = 0; seat < SlotCapacity && arrivals.Count < count; seat++)
            {
                if ((taken & (1 << seat)) == 0) arrivals.Add(new Placement(color, slot, seat));
            }
        }

        internal void Collect(int grain)
        {
            RemainingGrains &= ~(1UL << grain);
            Hits++;
        }

        internal void Finish(GrainLayers layers)
        {
            if (RemainingGrains == 0) { Result = Outcome.Won; return; }
            int occupiedBays = 0;
            for (int slot = 0; slot < WaitingSlotCount; slot++)
            {
                char color = SlotColor(slot);
                if (color == Empty) continue;
                occupiedBays++;
                if (layers.HasContact(RemainingGrains, AntColors.IndexOf(color))) return;
            }
            // Sending more ants of a stalled color cannot clear the picture or free a bay.
            if (occupiedBays == WaitingSlotCount)
            {
                Result = Outcome.Overflow;
                return;
            }
            bool hasAnts = false;
            for (int exit = 0; exit < Definition.ExitCells.Length; exit++)
            {
                if (!HasReachableAnt(exit)) continue;
                if (FreeWaitingSpace(WaitingSlot(exit)) > 0) return;
                hasAnts = true;
            }
            Result = hasAnts ? Outcome.Overflow : Outcome.Blocked;
        }

        internal bool TryOpenExtraBay()
        {
            if (!CanOpenExtraBay) return false;
            WaitingSlotCount++;
            Result = Outcome.Playing;
            return true;
        }

        internal string SaveExtraBayCheckpoint()
        {
            var formation = new StringBuilder(Waiting.Count * 3);
            foreach (Placement ant in Waiting)
                formation.Append((char)('0' + ant.Slot)).Append((char)('A' + ant.Seat)).Append(ant.Color);
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1}:{2:X}:{3}:{4}",
                Definition.Specimen, Moves, RemainingGrains, new string(Cells), formation);
        }

        internal static AntPassagePuzzle RestoreExtraBayCheckpoint(string checkpoint)
        {
            if (string.IsNullOrEmpty(checkpoint)) return null;
            string[] fields = checkpoint.Split(':');
            if (fields.Length != 5 ||
                !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out int specimen) ||
                !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int moves) || moves == 0 ||
                !ulong.TryParse(fields[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong remaining) ||
                fields[3].Length != Columns * Rows || fields[4].Length % 3 != 0) return null;

            int level = AntPassageLevels.LevelForSpecimen(specimen);
            AntPassageLevels.Definition definition;
            if (level >= 0) definition = AntPassageLevels.Get(level);
            else if (!AntPassageLevels.TryGetArchivedSpecimen(specimen, out definition)) return null;
            var restored = new AntPassagePuzzle(level, definition);
            if (remaining == 0 || (remaining & ~restored.Definition.FullFigure) != 0) return null;
            restored.WaitingSlotCount = SlotCount + 1;
            var counts = new int[restored.Definition.ExitCells.Length];
            int removed = 0;
            for (int cell = 0; cell < restored.Cells.Length; cell++)
            {
                char saved = fields[3][cell];
                if (saved == Empty)
                {
                    if (restored.Cells[cell] != Empty) removed++;
                }
                else if (saved != restored.Cells[cell]) return null;
                else counts[AntColors.IndexOf(saved)]++;
                restored.Cells[cell] = saved;
            }
            if (moves > removed) return null;

            var seats = new int[restored.WaitingSlotCount];
            var colors = new char[restored.WaitingSlotCount];
            for (int i = 0; i < fields[4].Length; i += 3)
            {
                int slot = fields[4][i] - '0', seat = fields[4][i + 1] - 'A';
                char color = fields[4][i + 2];
                int ink = AntColors.IndexOf(color);
                if ((uint)slot >= seats.Length || (uint)seat >= SlotCapacity || (uint)ink >= counts.Length ||
                    (seats[slot] & (1 << seat)) != 0 || (seats[slot] != 0 && colors[slot] != color)) return null;
                seats[slot] |= 1 << seat;
                colors[slot] = color;
                counts[ink]++;
                restored.Waiting.Add(new Placement(color, slot, seat));
            }

            for (int color = 0; color < counts.Length; color++)
            {
                int grains = 0;
                int first = restored.Definition.ColorOffsets[color];
                int end = first + restored.Definition.ColorCapacity[color];
                for (int grain = first; grain < end; grain++)
                    if ((remaining & (1UL << grain)) != 0) grains++;
                if (counts[color] != grains) return null;
                restored.Hits += end - first - grains;
            }
            restored.Moves = moves;
            restored.RemainingGrains = remaining;
            return restored;
        }
    }
}
