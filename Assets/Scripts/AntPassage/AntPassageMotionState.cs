using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    internal readonly struct MotionEvents
    {
        internal readonly bool FirstLanding, FirstBite;
        internal readonly ulong NewlyExposed;

        internal MotionEvents(bool firstLanding, bool firstBite, ulong newlyExposed)
        {
            FirstLanding = firstLanding;
            FirstBite = firstBite;
            NewlyExposed = newlyExposed;
        }
    }

    internal readonly struct MotionItems<T>
    {
        private readonly List<T> items;

        internal MotionItems(List<T> items) => this.items = items;
        internal int Count => items.Count;
        internal T this[int index] => items[index];
        internal bool Contains(T item) => items.Contains(item);
        public List<T>.Enumerator GetEnumerator() => items.GetEnumerator();
    }

    internal sealed class AntPassageMotionState
    {
        internal const float HoleDustDuration = .32f;
        private readonly List<DispatchMotion> flights = new();
        private readonly List<GrainWalk> walks = new();
        private readonly List<Placement> landedAnts = new();
        private readonly List<float> holeDustTimes = new();
        private readonly float[] nextWalkAt = new float[AntColors.Length];
        private readonly VisibleAntSeats visibleSeats = new();
        private readonly Func<int, PictureTile[]> tilesForGrain;
        private ulong reservedGrains;
        private float animationTime;

        internal MotionItems<DispatchMotion> Flights { get; }
        internal MotionItems<GrainWalk> Walks { get; }
        internal MotionItems<Placement> LandedAnts { get; }
        internal MotionItems<float> HoleDustTimes { get; }
        internal ulong ReservedGrains => reservedGrains;
        internal float Time => animationTime;
        internal bool IsAnimating => flights.Count > 0 || walks.Count > 0;
        internal bool HasEatenBites => walks.Exists(static walk => walk.BitesEaten > 0);

        internal AntPassageMotionState(Func<int, PictureTile[]> tilesForGrain)
        {
            this.tilesForGrain = tilesForGrain;
            Flights = new(flights);
            Walks = new(walks);
            LandedAnts = new(landedAnts);
            HoleDustTimes = new(holeDustTimes);
        }

        internal void AddFlight(DispatchMotion flight) => flights.Add(flight);
        internal int VisibleSeat(Placement ant) => visibleSeats.SeatOf(ant);
        internal float SeatRevealAge(Placement ant) => animationTime - visibleSeats.RevealedAt(ant);

        internal void Reset()
        {
            flights.Clear();
            walks.Clear();
            landedAnts.Clear();
            holeDustTimes.Clear();
            visibleSeats.Clear();
            Array.Clear(nextWalkAt, 0, nextWalkAt.Length);
            reservedGrains = 0;
            animationTime = 0;
        }

        internal MotionEvents Advance(float delta, AntPassagePuzzle puzzle, GrainLayers layers, Rect pictureFrame)
        {
            bool wasAnimating = IsAnimating;
            float previousTime = animationTime;
            animationTime += delta;
            while (holeDustTimes.Count > 0 && animationTime - holeDustTimes[0] >= HoleDustDuration)
                holeDustTimes.RemoveAt(0);
            bool firstLanding = false;
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                DispatchMotion flight = flights[i];
                float contact = flight.DropAt(0) + DispatchMotion.DescentTime;
                firstLanding |= flight.Elapsed < contact && flight.Elapsed + delta >= contact;
                if (flight.Advance(delta, landedAnts, visibleSeats)) flights.RemoveAt(i);
            }

            bool firstBite = false, clearedLoad = false;
            ulong exposedBeforeBites = 0;
            ulong newlyExposed = 0;
            for (int i = walks.Count - 1; i >= 0; i--)
            {
                GrainWalk walk = walks[i];
                int eatenBefore = walk.BitesEaten;
                while (walk.BitesEaten < walk.Bites.Length && animationTime >= walk.Bites[walk.BitesEaten].HitAt)
                    walk.BitesEaten++;
                firstBite |= eatenBefore == 0 && walk.BitesEaten > 0;
                if (eatenBefore < walk.Bites.Length && walk.BitesEaten == walk.Bites.Length)
                {
                    if (!clearedLoad) exposedBeforeBites = layers.Exposed(puzzle.RemainingGrains);
                    puzzle.Collect(walk.Contact.Grain);
                    reservedGrains &= ~(1UL << walk.Contact.Grain);
                    clearedLoad = true;
                }
                if (previousTime < walk.SinkAt && animationTime >= walk.SinkAt)
                    holeDustTimes.Add(animationTime);
                if (animationTime >= walk.FinishedAt) walks.RemoveAt(i);
            }
            if (clearedLoad)
            {
                newlyExposed = layers.Exposed(puzzle.RemainingGrains) & ~exposedBeforeBites;
                for (int color = 0; color < puzzle.Definition.ExitCells.Length; color++)
                {
                    ulong colorGrains = ((1UL << puzzle.Definition.ColorCapacity[color]) - 1) <<
                        puzzle.Definition.ColorOffsets[color];
                    if ((newlyExposed & colorGrains) != 0 && (exposedBeforeBites & puzzle.RemainingGrains &
                        ~reservedGrains & colorGrains) == 0) nextWalkAt[color] = animationTime;
                }
            }
            foreach (Placement ant in landedAnts) visibleSeats.TryShow(ant, animationTime);
            StartAvailableWalks(puzzle, layers, pictureFrame);
            if (wasAnimating && !IsAnimating) puzzle.Finish(layers);
            return new MotionEvents(firstLanding, firstBite, newlyExposed);
        }

        private void StartAvailableWalks(AntPassagePuzzle puzzle, GrainLayers layers, Rect pictureFrame)
        {
            if (landedAnts.Count == 0) return;
            for (int index = 0; index < landedAnts.Count; index++)
            {
                Placement ant = landedAnts[index];
                int seat = visibleSeats.SeatOf(ant);
                if (seat < 0) continue;
                int color = AntColors.IndexOf(ant.Color);
                if (animationTime < nextWalkAt[color]) continue;
                if (!layers.TryGetContact(puzzle.RemainingGrains, color, out GrainContact contact, reservedGrains))
                    continue;
                landedAnts.RemoveAt(index--);
                visibleSeats.Release(ant);
                // Give the next already-landed ant the vacated display position.
                foreach (Placement waiting in landedAnts)
                    if (waiting.Slot == ant.Slot && visibleSeats.SeatOf(waiting) < 0 &&
                        visibleSeats.TryShow(waiting, animationTime))
                        break;
                puzzle.ReleaseWaitingAnt(ant);
                reservedGrains |= 1UL << contact.Grain;
                PictureTile[] tiles = tilesForGrain(contact.Grain);
                Vector2 from = FormationSeat(ant.Slot, seat, puzzle.WaitingSlotCount);
                float? deliveryCenterX = flights.Find(flight => flight.Slot == ant.Slot)?.ShipTarget.x;
                var walk = new GrainWalk(ant, contact, tiles, animationTime, from,
                    pictureFrame, deliveryCenterX);
                walk.SpaceHoleEntry(walks);
                walks.Add(walk);
                nextWalkAt[color] = animationTime + .075f;
            }
        }

    }

    internal sealed class VisibleAntSeats
    {
        private readonly int[] positions = new int[(SlotCount + 1) * SlotCapacity];
        private readonly float[] revealedAt = new float[(SlotCount + 1) * SlotCapacity];
        private readonly int[] occupied = new int[SlotCount + 1];

        internal int SeatOf(Placement ant) => positions[ant.Slot * SlotCapacity + ant.Seat] - 1;
        internal float RevealedAt(Placement ant) => revealedAt[ant.Slot * SlotCapacity + ant.Seat];

        internal bool TryShow(Placement ant, float revealTime = float.NegativeInfinity)
        {
            int index = ant.Slot * SlotCapacity + ant.Seat;
            if (positions[index] != 0) return false;
            int used = occupied[ant.Slot];
            for (int seat = 0; seat < VisibleFormationSeats; seat++)
            {
                int bit = 1 << seat;
                if ((used & bit) != 0) continue;
                positions[index] = seat + 1;
                revealedAt[index] = revealTime;
                occupied[ant.Slot] |= bit;
                return true;
            }
            return false;
        }

        internal void Release(Placement ant)
        {
            int seat = SeatOf(ant);
            if (seat < 0) return;
            positions[ant.Slot * SlotCapacity + ant.Seat] = 0;
            occupied[ant.Slot] &= ~(1 << seat);
        }

        internal void Clear()
        {
            Array.Clear(positions, 0, positions.Length);
            Array.Clear(occupied, 0, occupied.Length);
        }
    }
}
