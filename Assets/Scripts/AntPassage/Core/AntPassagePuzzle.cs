using System;
using System.Collections.Generic;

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

        internal interface IGrainAvailability
        {
            bool HasContact(ulong remaining, int color);
        }

        internal sealed class GrainLayers : IGrainAvailability
        {
            private readonly int[] owners, parents, frontier;
            private readonly int[] contacts, contactOrder;
            private readonly AntPassageLevels.Definition definition;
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
                this.definition = definition;
            }

            internal ulong Exposed(ulong remaining)
            {
                MapExterior(remaining);
                return exposed;
            }

            public bool HasContact(ulong remaining, int color) => FirstContact(remaining, color, 0) >= 0;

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
                if ((uint)color >= definition.ColorCapacity.Length) return -1;
                MapExterior(remaining);
                int first = definition.ColorOffsets[color], limit = first + definition.ColorCapacity[color];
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

            private readonly Func<IObstacleBoard, BoardObstacle, int> progress;
            internal bool BlocksAnt { get; }
            private readonly int lockedExit;
            internal int LockedExit => progress == null ? -1 : lockedExit;

            internal BoardObstacle(ObstacleKind kind, int cell, int target, bool blocksAnt,
                Func<IObstacleBoard, BoardObstacle, int> progress, int lockedExit = -1)
            {
                Kind = kind;
                Cell = cell;
                Target = target;
                BlocksAnt = blocksAnt;
                this.progress = progress;
                this.lockedExit = lockedExit;
            }

            internal int Remaining(IObstacleBoard yard) => progress?.Invoke(yard, this) ?? 0;

            internal static BoardObstacle HiddenAt(int cell) =>
                new(ObstacleKind.Hidden, cell, 1, true, AdjacentProgress);

            internal static BoardObstacle FrozenAt(int cell, int neighbors) =>
                new(ObstacleKind.Frozen, cell, neighbors, true, AdjacentProgress);

            internal static BoardObstacle KeyAtExit(int cell, char lockedColor) =>
                new(ObstacleKind.Key, cell, AntColors.IndexOf(lockedColor), false,
                    static (yard, obstacle) => yard.KeyRemaining(obstacle.Cell), AntColors.IndexOf(lockedColor));

            private static int AdjacentProgress(IObstacleBoard yard, BoardObstacle obstacle) =>
                yard.NeighborsRemaining(obstacle.Cell, obstacle.Target);
        }

        internal readonly struct Placement
        {
            internal readonly char Color;
            internal readonly int Slot, Seat;
            internal Placement(char color, int slot, int seat) { Color = color; Slot = slot; Seat = seat; }
        }
        internal sealed class Group
        {
            internal IReadOnlyList<int> Ants { get; }
            private readonly int[] parents;

            internal Group(List<int> ants, int[] parents)
            {
                Ants = ants.AsReadOnly();
                this.parents = parents;
            }

            internal int ParentOf(int cell) => parents[cell];

            internal bool Contains(int cell)
            {
                foreach (int ant in Ants)
                    if (ant == cell) return true;
                return false;
            }
        }

        internal sealed class Dispatch
        {
            internal Group Group { get; }
            internal IReadOnlyList<Placement> Arrivals { get; }
            internal Dispatch(Group group, IReadOnlyList<Placement> arrivals)
            {
                Group = group;
                Arrivals = arrivals;
            }
        }

        internal readonly int Level;
        internal readonly AntPassageLevels.Definition Definition;
        private readonly AntPassageYard yard;
        private readonly AntPassageFormation formation = new();
        internal ulong RemainingGrains { get; private set; }
        internal int Moves { get; private set; }
        internal int Hits { get; private set; }
        internal Outcome Result { get; private set; }
        internal int WaitingSlotCount => formation.SlotTotal;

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

        internal AntPassagePuzzle(int level, AntPassageLevels.Definition definition)
        {
            Level = level;
            Definition = definition;
            yard = new AntPassageYard(definition);
            RemainingGrains = definition.FullFigure;
        }

        internal char ColorAt(int cell) => yard.ColorAt(cell);
        internal bool HasYardAnts(char color) => yard.HasAnts(color);
        internal bool HasReachableAnt(int exit) => yard.HasReachableAnt(exit);
        internal BoardObstacle ObstacleAt(int cell) => yard.ObstacleAt(cell);
        internal bool IsExitLocked(int exit) => yard.IsExitLocked(exit);
        internal int ObstacleRemaining(BoardObstacle obstacle) => yard.ObstacleRemaining(obstacle);
        internal char SlotColor(int slot) => formation.SlotColor(slot);
        internal int WaitingCount(char color) => formation.Count(color);
        internal int FreeWaitingSpace(int slot) => formation.FreeSpace(slot);
        internal int WaitingSlot(int exit) => (uint)exit < Definition.ExitCells.Length ? formation.SlotFor(AntColors[exit]) : -1;
        internal void ReleaseWaitingAnt(Placement ant) => formation.Release(ant);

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
            Group group = yard.Reach(exit, room);
            return group.Ants.Count == 0 ? null : group;
        }

        internal Dispatch Send(int exit)
        {
            Group group = PreviewExit(exit, out int slot);
            if (group == null) return null;
            var arrivals = formation.Reserve(slot, AntColors[exit], group.Ants.Count);
            yard.Clear(group.Ants);
            Moves++;
            return new Dispatch(group, arrivals);
        }

        internal void Collect(int grain)
        {
            RemainingGrains &= ~(1UL << grain);
            Hits++;
        }

        internal void Finish(IGrainAvailability layers)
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
            formation.OpenExtraSlot();
            Result = Outcome.Playing;
            return true;
        }
    }
}
