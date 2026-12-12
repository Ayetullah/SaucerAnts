using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    internal sealed class AntMotionPath
    {
        private readonly List<Vector2> points = new();
        private readonly List<float> lengths = new();
        private readonly int retraceLimit;
        internal readonly float Distance;

        internal AntMotionPath(IReadOnlyList<Vector2> source, bool roundCorners = true, int firstRoundedPoint = 1,
            int lastRoundedPoint = int.MaxValue, int retraceToWaypoint = 0)
        {
            points.Add(source[0]);
            for (int i = 1; i < source.Count - 1; i++)
            {
                // Match the waypoint to the sampled path after rounding earlier corners.
                if (i == retraceToWaypoint) retraceLimit = points.Count;
                Vector2 pivot = source[i];
                if (!roundCorners || i < firstRoundedPoint || i > lastRoundedPoint)
                {
                    points.Add(pivot);
                    continue;
                }
                float radius = Mathf.Min(12, Mathf.Min(Vector2.Distance(pivot, source[i - 1]),
                    Vector2.Distance(pivot, source[i + 1])) * .28f);
                Vector2 entry = pivot + (source[i - 1] - pivot).normalized * radius;
                Vector2 exit = pivot + (source[i + 1] - pivot).normalized * radius;
                points.Add(entry);
                for (int sample = 1; sample < 4; sample++)
                {
                    float t = sample * .25f;
                    points.Add(Vector2.Lerp(Vector2.Lerp(entry, pivot, t), Vector2.Lerp(pivot, exit, t), t));
                }
                points.Add(exit);
            }
            if (retraceToWaypoint == source.Count - 1) retraceLimit = points.Count;
            points.Add(source[source.Count - 1]);
            lengths.Add(0);
            for (int i = 1; i < points.Count; i++)
            {
                Distance += Vector2.Distance(points[i - 1], points[i]);
                lengths.Add(Distance);
            }
        }

        internal Vector2 At(float fraction, out float heading)
        {
            float offset = Mathf.Clamp01(fraction) * Distance;
            int start = 1, end = points.Count - 1;
            while (start < end)
            {
                int middle = start + (end - start) / 2;
                if (lengths[middle] < offset) start = middle + 1;
                else end = middle;
            }
            float t = Mathf.InverseLerp(lengths[end - 1], lengths[end], offset);
            Vector2 direction = Vector2.Lerp(points[end] - points[end - 1],
                points[Mathf.Min(points.Count - 1, end + 1)] - points[end], t * .6f);
            heading = Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg;
            return Vector2.Lerp(points[end - 1], points[end], t);
        }

        internal List<Vector2> Retrace(float fraction, float maxY)
        {
            var route = new List<Vector2> { At(fraction, out _) };
            float distance = fraction * Distance;
            for (int i = points.Count - 2; i >= retraceLimit; i--)
            {
                if (lengths[i] >= distance) continue;
                Vector2 point = points[i];
                if (point.y > maxY)
                {
                    Vector2 previous = route[route.Count - 1];
                    if (previous.y < maxY)
                        route.Add(Vector2.Lerp(previous, point, Mathf.InverseLerp(previous.y, point.y, maxY)));
                    break;
                }
                route.Add(point);
            }
            return route;
        }
    }

    internal sealed class DispatchMotion
    {
        internal const float DescentTime = .26f, DropTime = .59f, JumpTime = .235f, DepartureTime = .20f;
        internal const float JumpHeadway = .105f;
        private const float FastHeadway = .073f;
        private const float ArrivalTime = .15f, ExitPressTime = .14f, DropInterval = .085f;
        internal readonly Dispatch Dispatch;
        internal readonly int Exit, Slot;
        internal readonly char Color;
        internal readonly AntMotionPath[] Runs;
        internal readonly float[] RunStarts, RunDurations;
        private readonly float[] dropTimes;
        internal readonly float RunsEnd, ShipAppears, ShipParked, DropsEnd;
        internal float LastJumpAt => RunsEnd - JumpTime;
        internal readonly Vector2 Hole, ShipTarget;
        internal readonly float ShipBaseScale, TouchdownY;
        private readonly float shipHover;
        internal float Elapsed;
        private int startedDrops, landed;

        internal DispatchMotion(Dispatch dispatch, int exit, int holeCell, float earliestJump, int waitingSlotCount)
        {
            Dispatch = dispatch;
            Exit = exit;
            Slot = dispatch.Arrivals[0].Slot;
            Color = dispatch.Arrivals[0].Color;
            Runs = new AntMotionPath[dispatch.Group.Ants.Count];
            RunStarts = new float[Runs.Length];
            RunDurations = new float[Runs.Length];
            dropTimes = new float[Runs.Length];
            Hole = CellRect(holeCell).center;
            float bayCenter = FormationSeat(Slot, 0, waitingSlotCount).x;
            bool nearHole = Mathf.Abs(bayCenter - CollectionHoleCenter.x) < 36;
            ShipTarget = new Vector2(bayCenter, FormationTop + (nearHole ? 8 : -3));
            ShipBaseScale = nearHole ? .82f : 1;
            TouchdownY = DeliveryFloorY + (nearHole ? 3 : 0);
            shipHover = nearHole ? 3 : 7;
            float nextJump = earliestJump;
            for (int i = 0; i < Runs.Length; i++)
            {
                var points = new List<Vector2>();
                for (int cell = dispatch.Group.Ants[i]; cell != holeCell; cell = dispatch.Group.ParentOf(cell))
                    points.Add(CellRect(cell).center);
                points.Add(Vector2.Lerp(Hole, points[points.Count - 1], .32f));
                Runs[i] = new AntMotionPath(points);
                RunDurations[i] = Mathf.Min(.445f, .195f + .036f * points.Count) * GroundTravelDurationScale;
                float jump = Mathf.Max(RunDurations[i], nextJump);
                RunStarts[i] = jump - RunDurations[i];
                RunsEnd = jump + JumpTime;
                nextJump = jump + (Runs.Length >= 7 && i > 0 ? FastHeadway : JumpHeadway);
            }
            ShipAppears = RunStarts[0] + RunDurations[0] + JumpTime + .025f;
            ShipParked = ShipAppears + ArrivalTime;
            float nextDrop = ShipParked;
            for (int i = 0; i < dropTimes.Length; i++)
            {
                float antReady = RunStarts[i] + RunDurations[i] + JumpTime;
                dropTimes[i] = Mathf.Max(nextDrop, antReady + .085f);
                nextDrop = dropTimes[i] + (Runs.Length >= 7 && i > 0 ? FastHeadway : DropInterval);
            }
            DropsEnd = dropTimes[dropTimes.Length - 1] + DropTime;
        }

        internal float ExitExpansion => 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(Elapsed / ExitPressTime));
        internal float DropAt(int index) => dropTimes[index];
        internal int LandedCount => landed;
        internal float Arrival => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ShipAppears, ShipParked, Elapsed));
        internal float Departure => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(DropsEnd, DropsEnd + DepartureTime, Elapsed));
        internal bool ShipVisible => Elapsed >= ShipAppears && Elapsed < DropsEnd + DepartureTime;
        internal float ShipOpacity => Arrival * (1 - Departure);
        internal Vector2 ShipPosition => ShipTarget - new Vector2(0, shipHover * (1 - Arrival + Departure));
        internal float ShipDrawScale => ShipBaseScale * Mathf.Lerp(.62f, 1, Arrival) * (1 - Departure * .24f);
        internal Vector2 ShipPort => ShipPosition + new Vector2(0, DeliveryPortOffset * ShipDrawScale);

        internal float BeamPowerAt(float time)
        {
            float opening = Mathf.InverseLerp(ShipParked - .08f, ShipParked + .04f, time);
            float beamEnd = dropTimes[dropTimes.Length - 1] + DescentTime;
            float closing = Mathf.InverseLerp(beamEnd, beamEnd + .09f, time);
            return Mathf.SmoothStep(0, 1, opening) * (1 - Mathf.SmoothStep(0, 1, closing));
        }

        internal float DropPulseAt(float time)
        {
            for (int i = dropTimes.Length - 1; i >= 0; i--)
                if (time >= dropTimes[i]) return Mathf.Clamp01(1 - (time - dropTimes[i]) / .15f);
            return 0;
        }

        internal bool Advance(float delta, List<Placement> landedAnts, VisibleAntSeats visibleSeats)
        {
            Elapsed += delta;
            while (startedDrops < Dispatch.Arrivals.Count && Elapsed >= DropAt(startedDrops))
                visibleSeats.TryShow(Dispatch.Arrivals[startedDrops++]);
            while (landed < Dispatch.Arrivals.Count && Elapsed >= DropAt(landed) + DropTime)
                landedAnts.Add(Dispatch.Arrivals[landed++]);
            return Elapsed >= DropsEnd + DepartureTime;
        }
    }

    internal readonly struct TileBite
    {
        internal readonly int TileIndex;
        internal readonly Vector2 Stance, Target;
        internal readonly AntMotionPath Walk;
        internal readonly float StartsAt, ArrivesAt, LungeAt, HitAt, EndsAt;
        internal float Heading => Mathf.Atan2(Target.x - Stance.x, Stance.y - Target.y) * Mathf.Rad2Deg;

        internal TileBite(int tileIndex, Vector2 stance, Vector2 target, AntMotionPath walk, float startsAt, float tempo, bool first)
        {
            TileIndex = tileIndex;
            Stance = stance;
            Target = target;
            Walk = walk;
            StartsAt = startsAt;
            const float eatingWalkSpeed = 96f;
            ArrivesAt = startsAt + (walk == null ? 0 : walk.Distance / eatingWalkSpeed);
            const float eatingDurationScale = 1.4f;
            LungeAt = ArrivesAt + (first ? .12f * eatingDurationScale : walk == null ? .075f : 0);
            HitAt = LungeAt + (first ? .058f : tempo * .38f) * eatingDurationScale;
            EndsAt = HitAt + Mathf.Max(.10f, (first ? .085f : tempo * .62f) * eatingDurationScale);
        }
    }

    internal sealed class GrainWalk
    {
        private const float HoleEntryHeadway = .13f, TakeoffDistance = 20;
        internal const float WalkingAntSize = 16.5f, MandibleReach = WalkingAntSize * .365f;
        internal const float EatingAntSize = 20f, EatingSizeTransition = .13f;
        internal const float HopDuration = .22f, DiveDuration = .34f;
        internal readonly Placement Ant;
        internal readonly GrainContact Contact;
        internal readonly AntMotionPath Route, ReturnRoute;
        internal readonly TileBite[] Bites;
        internal readonly float StartedAt, Duration, ReturnAt;
        internal float DiveAt, FinishedAt;
        internal float SinkAt => DiveAt + HopDuration;
        internal readonly float Approach;
        internal int BitesEaten;

        internal GrainWalk(Placement ant, GrainContact contact, PictureTile[] tiles, float startedAt, Vector2 from,
            Rect pictureFrame, float? deliveryCenterX = null)
        {
            Ant = ant;
            Contact = contact;
            StartedAt = startedAt + (deliveryCenterX.HasValue ? .06f : 0);
            float holeClearance = CollectionHoleFrame.width * .5f + WalkingAntSize * .5f + 2;
            float figureApproachY = CollectionHoleCenter.y - holeClearance;
            Vector2 entry = FigurePoint(contact.Route[0], pictureFrame);
            entry.y = Mathf.Min(entry.y, figureApproachY);
            float lane = CollectionHoleCenter.y + holeClearance;
            float laneX = from.x;
            var route = new List<Vector2> { from };
            if (deliveryCenterX is float shipX)
            {
                // Step around the hull at seat level before turning toward the figure.
                float direction = Mathf.Sign(from.x == shipX ? entry.x - shipX : from.x - shipX);
                laneX = shipX + direction * DeliverySideClearance;
                route.Add(new Vector2(laneX, from.y));
            }
            route.Add(new Vector2(laneX, lane));
            float side = laneX < CollectionHoleCenter.x ? -1 : 1;
            float bypass = CollectionHoleCenter.x + side * holeClearance;
            float approachX = Mathf.Abs(laneX - CollectionHoleCenter.x) < holeClearance ? bypass : laneX;
            if (approachX != laneX) route.Add(new Vector2(approachX, lane));
            if (approachX != entry.x) route.Add(new Vector2(approachX, entry.y));
            int entryIndex = route.Count;
            route.Add(entry);
            // The figure grid can extend below the hole. Join its route within the empty strip above the rim.
            for (int i = 1; i < contact.Route.Length; i++)
            {
                Vector2 point = FigurePoint(contact.Route[i], pictureFrame);
                point.y = Mathf.Min(point.y, figureApproachY);
                if (point != route[route.Count - 1]) route.Add(point);
            }
            Route = new AntMotionPath(route, roundCorners: deliveryCenterX.HasValue, lastRoundedPoint: entryIndex - 2,
                retraceToWaypoint: entryIndex);
            Approach = Mathf.Clamp01(1 - MandibleReach / Route.Distance);
            Duration = Mathf.Clamp(.37f + (Route.Distance * Approach - 95) * .0025f, .31f, 1.25f) *
                GroundTravelDurationScale;
            float tileSize = pictureFrame.width * tiles[0].Bounds.width;
            Bites = PlanBites(tiles, tileSize, Route.At(1, out _), Route.At(Approach, out _),
                StartedAt + Duration, out List<Vector2> retreat);
            ReturnAt = Bites[Bites.Length - 1].EndsAt;

            // Wide paintings can extend their transparent frame past the hole. Turn within the clear strip above it.
            Vector2 holeApproach = CollectionHoleCenter - new Vector2(0, TakeoffDistance + 9);
            retreat.AddRange(Route.Retrace(Approach, holeApproach.y));
            int rollIntoApproach = retreat.Count;
            if (retreat[retreat.Count - 1] != holeApproach) retreat.Add(holeApproach);
            retreat.Add(CollectionHoleCenter - new Vector2(0, TakeoffDistance));
            ReturnRoute = new AntMotionPath(retreat, firstRoundedPoint: rollIntoApproach);
            DiveAt = ReturnAt + Mathf.Clamp(ReturnRoute.Distance / 202, .22f, .95f) * GroundTravelDurationScale;
            FinishedAt = DiveAt + DiveDuration;
        }

        private static TileBite[] PlanBites(PictureTile[] tiles, float tileSize, Vector2 contact, Vector2 stance,
            float startsAt, out List<Vector2> retreat)
        {
            var bites = new TileBite[tiles.Length];
            var eatenFrom = new int[tiles.Length];
            Array.Fill(eatenFrom, -2);
            var walkParents = new int[tiles.Length];
            var queue = new int[tiles.Length];
            float stepSquared = tileSize * tileSize * 1.1f;
            float tempo = Mathf.Clamp(.56f / tiles.Length, .04f, .096f);
            int tileIndex = 0;
            for (int i = 1; i < tiles.Length; i++)
                if ((tiles[i].Point - contact).sqrMagnitude < (tiles[tileIndex].Point - contact).sqrMagnitude)
                    tileIndex = i;

            bites[0] = new TileBite(tileIndex, stance, tiles[tileIndex].Point, null, startsAt, tempo, true);
            eatenFrom[tileIndex] = -1;
            for (int i = 1; i < bites.Length; i++)
            {
                int previous = tileIndex;
                tileIndex = FindNextBite(tiles, previous, eatenFrom, walkParents, queue, stepSquared);
                int standIndex = walkParents[tileIndex];
                AntMotionPath walk = null;
                if (standIndex != previous)
                {
                    var steps = new List<Vector2>();
                    for (int at = standIndex; at >= 0; at = walkParents[at]) steps.Add(tiles[at].Point);
                    steps.Reverse();
                    walk = new AntMotionPath(steps, roundCorners: false);
                }
                bites[i] = new TileBite(tileIndex, tiles[standIndex].Point, tiles[tileIndex].Point,
                    walk, bites[i - 1].EndsAt, tempo, false);
                eatenFrom[tileIndex] = standIndex;
            }

            // Return through the part of the figure this ant opened.
            retreat = new List<Vector2>();
            for (int at = tileIndex; at >= 0; at = eatenFrom[at]) retreat.Add(tiles[at].Point);
            return bites;
        }

        private static int FindNextBite(PictureTile[] tiles, int from, int[] eatenFrom, int[] parents,
            int[] queue, float stepSquared)
        {
            Array.Fill(parents, -2);
            parents[from] = -1;
            queue[0] = from;
            int tail = 1;
            for (int head = 0; head < tail; head++)
            {
                int at = queue[head];
                for (int next = 0; next < tiles.Length; next++)
                {
                    if (parents[next] != -2 || (tiles[next].Point - tiles[at].Point).sqrMagnitude > stepSquared) continue;
                    parents[next] = at;
                    if (eatenFrom[next] == -2) return next;
                    queue[tail++] = next;
                }
            }
            throw new InvalidOperationException("An ant's matching tiles must share an edge.");
        }

        internal void SpaceHoleEntry(List<GrainWalk> activeWalks)
        {
            while (activeWalks.Exists(walk => Mathf.Abs(walk.DiveAt - DiveAt) < HoleEntryHeadway - .001f))
                DiveAt += HoleEntryHeadway;
            FinishedAt = DiveAt + DiveDuration;
        }
    }

    internal readonly struct PictureTile
    {
        internal readonly Vector2 Point;
        internal readonly Texture2D Art;
        internal readonly Rect Bounds;

        internal PictureTile(Vector2 point, Texture2D art, Rect bounds)
        {
            Point = point;
            Art = art;
            Bounds = bounds;
        }
    }
}
