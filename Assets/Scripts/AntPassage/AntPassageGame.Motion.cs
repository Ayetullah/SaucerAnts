using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private sealed class Path
        {
            private readonly List<Vector2> points = new();
            private readonly List<float> lengths = new();
            internal readonly float Distance;

            internal Path(IReadOnlyList<Vector2> source, bool roundCorners = true, int firstRoundedPoint = 1,
                int lastRoundedPoint = int.MaxValue)
            {
                points.Add(source[0]);
                for (int i = 1; i < source.Count - 1; i++)
                {
                    Vector2 pivot = source[i];
                    if (!roundCorners || i < firstRoundedPoint || i > lastRoundedPoint)
                    {
                        points.Add(pivot);
                        continue;
                    }
                    float radius = Mathf.Min(12, Vector2.Distance(pivot, source[i - 1]) * .28f,
                        Vector2.Distance(pivot, source[i + 1]) * .28f);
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
                int end = 1;
                while (end < points.Count - 1 && lengths[end] < offset) end++;
                float t = Mathf.InverseLerp(lengths[end - 1], lengths[end], offset);
                Vector2 direction = Vector2.Lerp(points[end] - points[end - 1],
                    points[Mathf.Min(points.Count - 1, end + 1)] - points[end], t * .6f);
                heading = Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg;
                return Vector2.Lerp(points[end - 1], points[end], t);
            }

            internal List<Vector2> Retrace(float fraction, int lastPoint)
            {
                var route = new List<Vector2> { At(fraction, out _) };
                float distance = fraction * Distance;
                for (int i = points.Count - 2; i >= lastPoint; i--)
                    if (lengths[i] < distance) route.Add(points[i]);
                return route;
            }
        }

        private readonly List<DispatchMotion> flights = new();
        private readonly List<GrainWalk> walks = new();
        private readonly List<Placement> landedAnts = new();
        private readonly float[] nextWalkAt = new float[AntColors.Length];
        private const float DeliveryFloorY = FormationTop + 27;
        private const float DeliverySideClearance = 38;
        private ulong reservedGrains;
        private float animationTime, collectionDepositAt;
        private bool IsAnimating => flights.Count > 0 || walks.Count > 0;

        private sealed class DispatchMotion
        {
            internal const float DescentTime = .26f, DropTime = .59f, JumpTime = .235f, DepartureTime = .20f;
            internal const float JumpHeadway = .105f;
            private const float FastHeadway = .073f;
            private const float ArrivalTime = .15f, ExitPressTime = .14f, DropInterval = .085f;
            internal readonly Dispatch Dispatch;
            internal readonly int Exit, Slot;
            internal readonly char Color;
            internal readonly Path[] Runs;
            internal readonly Vector2[] Landings;
            internal readonly float[] RunStarts, RunDurations;
            private readonly float[] dropTimes;
            internal readonly float RunsEnd, ShipAppears, ShipParked, DropsEnd;
            internal float LastJumpAt => RunsEnd - JumpTime;
            internal readonly Vector2 Hole, ShipTarget;
            internal float Elapsed;
            private int landed;

            internal DispatchMotion(Dispatch dispatch, int exit, int holeCell, float earliestJump, int waitingSlotCount)
            {
                Dispatch = dispatch;
                Exit = exit;
                Slot = dispatch.Arrivals[0].Slot;
                Color = dispatch.Arrivals[0].Color;
                Runs = new Path[dispatch.Group.Ants.Count];
                RunStarts = new float[Runs.Length];
                RunDurations = new float[Runs.Length];
                dropTimes = new float[Runs.Length];
                Hole = CellRect(holeCell).center;
                Landings = new Vector2[dispatch.Arrivals.Count];
                for (int i = 0; i < Landings.Length; i++)
                {
                    Placement arrival = dispatch.Arrivals[i];
                    Landings[i] = FormationSeat(arrival.Slot, arrival.Seat, waitingSlotCount);
                }
                ShipTarget = new Vector2(FormationSeat(Slot, 0, waitingSlotCount).x, FormationTop - 3);
                float nextJump = earliestJump;
                for (int i = 0; i < Runs.Length; i++)
                {
                    var points = new List<Vector2>();
                    for (int cell = dispatch.Group.Ants[i]; cell != holeCell; cell = dispatch.Group.Parents[cell])
                        points.Add(CellRect(cell).center);
                    points.Add(Vector2.Lerp(Hole, points[points.Count - 1], .32f));
                    Runs[i] = new Path(points);
                    RunDurations[i] = Mathf.Min(.445f, .195f + .036f * points.Count);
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

            internal float ExitCompression => 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(Elapsed / ExitPressTime));
            internal float DropAt(int index) => dropTimes[index];
            internal int LandedCount => landed;
            internal float Arrival => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ShipAppears, ShipParked, Elapsed));
            internal float Departure => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(DropsEnd, DropsEnd + DepartureTime, Elapsed));
            internal bool ShipVisible => Elapsed >= ShipAppears && Elapsed < DropsEnd + DepartureTime;
            internal float ShipOpacity => Arrival * (1 - Departure);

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

            internal bool Advance(float delta, List<Placement> landedAnts)
            {
                Elapsed += delta;
                while (landed < Dispatch.Arrivals.Count && Elapsed >= DropAt(landed) + DropTime)
                    landedAnts.Add(Dispatch.Arrivals[landed++]);
                return Elapsed >= DropsEnd + DepartureTime;
            }
        }

        private sealed class GrainWalk
        {
            private const float PickupPause = .11f;
            private const float HoleEntryHeadway = .13f, TakeoffDistance = 20;
            internal const float WalkingAntSize = 14, MandibleReach = WalkingAntSize * .365f;
            internal const float CargoReach = WalkingAntSize * .49f, HopDuration = .22f, DiveDuration = .34f;
            internal readonly Placement Ant;
            internal readonly GrainContact Contact;
            internal readonly Path Route, ReturnRoute;
            internal readonly float StartedAt, Duration, PickupAt, CarryAt;
            internal float DiveAt, FinishedAt;
            internal float SinkAt => DiveAt + HopDuration;
            internal readonly float Approach;
            internal bool PickedUp;

            internal GrainWalk(Placement ant, GrainContact contact, int tileCount, float startedAt)
                : this(ant, contact, tileCount, startedAt, FormationPoint(ant.Slot, ant.Seat))
            {
            }

            internal GrainWalk(Placement ant, GrainContact contact, int tileCount, float startedAt, Vector2 from,
                float? deliveryCenterX = null)
            {
                Ant = ant;
                Contact = contact;
                StartedAt = startedAt + (deliveryCenterX.HasValue ? .06f : 0);
                Vector2 entry = FigurePoint(contact.Route[0]);
                float lane = Mathf.Max(FormationLaneY, CollectionHoleCenter.y + 18);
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
                float bypass = CollectionHoleCenter.x + side * 29;
                float approachX = Mathf.Abs(laneX - CollectionHoleCenter.x) < 29 ? bypass : laneX;
                if (approachX != laneX) route.Add(new Vector2(approachX, lane));
                route.Add(new Vector2(approachX, entry.y));
                int entryIndex = route.Count;
                foreach (int pixel in contact.Route) route.Add(FigurePoint(pixel));
                Route = new Path(route, roundCorners: deliveryCenterX.HasValue, lastRoundedPoint: entryIndex - 2);
                Approach = Mathf.Clamp01(1 - MandibleReach / Route.Distance);
                Duration = Mathf.Clamp(.37f + (Route.Distance * Approach - 95) * .0025f, .31f, 1.25f);
                PickupAt = StartedAt + Duration + PickupPause;
                float liftTime = Mathf.Min(.32f, .20f + .012f * (tileCount - 1));
                CarryAt = PickupAt + liftTime;

                // Retrace only the cleared figure path, then carry the tiles straight to the collection hole.
                List<Vector2> retreat = Route.Retrace(Approach, entryIndex);
                int rollIntoApproach = retreat.Count;
                retreat.Add(CollectionHoleCenter - new Vector2(0, TakeoffDistance + 9));
                retreat.Add(CollectionHoleCenter - new Vector2(0, TakeoffDistance));
                ReturnRoute = new Path(retreat, firstRoundedPoint: rollIntoApproach);
                DiveAt = CarryAt + Mathf.Clamp(ReturnRoute.Distance / 202, .22f, .95f);
                FinishedAt = DiveAt + DiveDuration;
            }

            internal void SpaceHoleEntry(List<GrainWalk> activeWalks)
            {
                while (activeWalks.Exists(walk => Mathf.Abs(walk.DiveAt - DiveAt) < HoleEntryHeadway - .001f))
                    DiveAt += HoleEntryHeadway;
                FinishedAt = DiveAt + DiveDuration;
            }
        }

        private void ResetAnimations()
        {
            flights.Clear();
            walks.Clear();
            landedAnts.Clear();
            Array.Clear(nextWalkAt, 0, nextWalkAt.Length);
            Array.Clear(grainRevealedUntil, 0, grainRevealedUntil.Length);
            reservedGrains = 0;
            animationTime = 0;
            collectionDepositAt = float.NegativeInfinity;
        }

        private void UpdateAnimations(float delta)
        {
            bool wasAnimating = IsAnimating;
            animationTime += delta;
            bool firstLanding = false;
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                DispatchMotion flight = flights[i];
                float contact = flight.DropAt(0) + DispatchMotion.DescentTime;
                firstLanding |= flight.Elapsed < contact && flight.Elapsed + delta >= contact;
                if (flight.Advance(delta, landedAnts)) flights.RemoveAt(i);
            }
            if (firstLanding) PlayBoardTone(BoardTone.Arrival);

            bool pickedUp = false;
            ulong exposedBeforePickup = 0;
            GrainLayers layers = null;
            for (int i = walks.Count - 1; i >= 0; i--)
            {
                GrainWalk walk = walks[i];
                if (!walk.PickedUp && animationTime >= walk.PickupAt)
                {
                    if (!pickedUp)
                    {
                        layers = animalLayers[puzzle.Level];
                        exposedBeforePickup = layers.Exposed(puzzle.RemainingGrains);
                    }
                    walk.PickedUp = true;
                    puzzle.Collect(walk.Contact.Grain);
                    reservedGrains &= ~(1UL << walk.Contact.Grain);
                    pickedUp = true;
                }
                if (animationTime >= walk.FinishedAt)
                {
                    collectionDepositAt = Mathf.Max(collectionDepositAt, walk.FinishedAt);
                    walks.RemoveAt(i);
                }
            }
            if (pickedUp)
            {
                ulong newlyExposed = layers.Exposed(puzzle.RemainingGrains) & ~exposedBeforePickup;
                MarkRevealedGrains(newlyExposed);
                for (int color = 0; color < ExitCount; color++)
                {
                    ulong colorGrains = ((1UL << puzzle.Definition.ColorCapacity[color]) - 1) <<
                        puzzle.Definition.ColorOffsets[color];
                    if ((newlyExposed & colorGrains) != 0 && (exposedBeforePickup & puzzle.RemainingGrains &
                        ~reservedGrains & colorGrains) == 0) nextWalkAt[color] = animationTime;
                }
                PlayPickupFeedback();
            }
            StartAvailableWalks();
            if (wasAnimating && !IsAnimating) puzzle.Finish();
        }

        private void StartAvailableWalks()
        {
            if (landedAnts.Count == 0) return;
            GrainLayers layers = animalLayers[puzzle.Level];
            for (int index = 0; index < landedAnts.Count; index++)
            {
                Placement ant = landedAnts[index];
                int color = AntColors.IndexOf(ant.Color);
                if (animationTime < nextWalkAt[color]) continue;
                if (!layers.TryGetContact(puzzle.RemainingGrains, color, out GrainContact contact, reservedGrains))
                    continue;
                landedAnts.RemoveAt(index--);
                puzzle.Waiting.Remove(ant);
                reservedGrains |= 1UL << contact.Grain;
                int tileCount = animalGrains[puzzle.Level][contact.Grain].Tiles.Length;
                Vector2 from = FormationSeat(ant.Slot, ant.Seat, puzzle.WaitingSlotCount);
                float? deliveryCenterX = flights.Find(flight => flight.Slot == ant.Slot)?.ShipTarget.x;
                var walk = new GrainWalk(ant, contact, tileCount, animationTime, from, deliveryCenterX);
                walk.SpaceHoleEntry(walks);
                walks.Add(walk);
                nextWalkAt[color] = animationTime + .075f;
            }
        }

        private void DrawFlights()
        {
            // Cover only the ants that are already entering a hole, then draw airborne ants above the lip.
            int coveredExits = 0;
            foreach (DispatchMotion flight in flights)
                if (DrawFlightAnts(flight, behindLip: true)) coveredExits |= 1 << flight.Exit;
            for (int exit = 0; exit < ExitCount; exit++)
                if ((coveredExits & (1 << exit)) != 0)
                    Texture(exitArtRects[exit], exitForegrounds[AntColors[exit]]);
            foreach (DispatchMotion flight in flights)
                if (ShouldDrawShip(flight)) DrawDeliveryShip(flight, hull: false);
            foreach (DispatchMotion flight in flights)
            {
                DrawFlightAnts(flight, behindLip: false);
                for (int i = 0; i < flight.Dispatch.Arrivals.Count; i++)
                {
                    float elapsed = flight.Elapsed - flight.DropAt(i);
                    if (elapsed >= 0 && elapsed < DispatchMotion.DropTime) DrawLanding(flight, i, elapsed);
                }
            }
        }

        private void DrawDeliveryHulls()
        {
            foreach (DispatchMotion flight in flights)
                if (ShouldDrawShip(flight)) DrawDeliveryShip(flight, hull: true);
        }

        private bool DrawFlightAnts(DispatchMotion scene, bool behindLip)
        {
            bool modeled = exitForegrounds.ContainsKey(scene.Color);
            if (behindLip && !modeled) return false;
            Rect holeArt = exitArtRects[scene.Exit];
            Vector2 mouth = modeled ? holeArt.center + new Vector2(0, holeArt.height * ExitMouthOffsetY) : scene.Hole;
            float sink = modeled ? holeArt.height * .34f : 5;
            bool drewJump = false;
            for (int i = 0; i < scene.Runs.Length; i++)
            {
                float elapsed = scene.Elapsed - scene.RunStarts[i];
                float run = scene.RunDurations[i];
                if (elapsed < run)
                {
                    if (behindLip) continue;
                    if (elapsed < 0)
                    {
                        DrawAnt(scene.Runs[i].At(0, out _), scene.Color, YardAntSize);
                        continue;
                    }
                    float progress = elapsed / run;
                    Vector2 point = scene.Runs[i].At(progress, out float heading);
                    scene.Runs[i].At(progress + .11f, out float ahead);
                    float launch = Ease(elapsed / .075f);
                    DrawAnt(point, scene.Color, YardAntSize - launch * 4, Mathf.LerpAngle(0, heading, launch),
                        gait: elapsed * 9.5f, antennaTurn: launch * Mathf.Clamp(Mathf.DeltaAngle(heading, ahead), -20, 20));
                    continue;
                }

                float jump = (elapsed - run) / DispatchMotion.JumpTime;
                bool hasEnteredMouth = modeled && jump >= .66f;
                if (jump >= 1 || hasEnteredMouth != behindLip) continue;
                DrawHoleJump(scene, i, jump, mouth, sink, modeled ? .72f : .63f);
                drewJump = true;
            }
            return drewJump;
        }

        private void DrawDeliveryShip(DispatchMotion scene, bool hull)
        {
            float beamPower = 0, dropPulse = 0;
            // A single visible craft can serve two overlapping deliveries into the same bay.
            foreach (DispatchMotion flight in flights)
            {
                if (flight.Slot != scene.Slot || !flight.ShipVisible) continue;
                beamPower = Mathf.Max(beamPower, flight.BeamPowerAt(flight.Elapsed));
                dropPulse = Mathf.Max(dropPulse, flight.DropPulseAt(flight.Elapsed));
            }
            float appearing = scene.Arrival, leaving = scene.Departure;
            float alpha = scene.ShipOpacity;
            float size = Mathf.Lerp(.62f, 1, appearing) * (1 - leaving * .24f);
            Vector2 ship = scene.ShipTarget + new Vector2(0, -7 * (1 - appearing) - 7 * leaving);
            if (hull) DrawShipHull(ship, scene.Color, alpha, size, beamPower, dropPulse);
            else DrawShipBeam(ship, alpha, size, beamPower, scene.Elapsed - scene.ShipParked, dropPulse);
        }

        private void DrawFlightShadow(DispatchMotion scene)
        {
            if (!ShouldDrawShip(scene)) return;
            float grounded = scene.ShipOpacity;
            Vector2 center = new(scene.ShipTarget.x, DeliveryFloorY);
            Texture(Centered(center, Mathf.Lerp(73, 55, grounded), Mathf.Lerp(23, 14, grounded)),
                deliveryShadow, grounded * Mathf.Lerp(.45f, .86f, grounded));
        }

        private bool ShouldDrawShip(DispatchMotion scene)
        {
            if (!scene.ShipVisible || scene.ShipOpacity <= 0) return false;
            float priority = scene.ShipOpacity;
            bool earlier = true;
            foreach (DispatchMotion other in flights)
            {
                if (ReferenceEquals(scene, other)) { earlier = false; continue; }
                if (!other.ShipVisible || other.Slot != scene.Slot) continue;
                float candidate = other.ShipOpacity;
                if (candidate > priority || (earlier && Mathf.Approximately(candidate, priority))) return false;
            }
            return true;
        }

        private void DrawLanding(DispatchMotion scene, int index, float elapsed)
        {
            const float dustDuration = .15f, seatSettleDuration = .08f;
            Vector2 origin = scene.ShipTarget + new Vector2(0, 6);
            Vector2 landing = scene.Landings[index];
            Vector2 touchdown = new(origin.x + Mathf.Clamp((landing.x - origin.x) * .3f, -11, 11), DeliveryFloorY);
            float descent = Mathf.Clamp01(elapsed / DispatchMotion.DescentTime);
            float ground = Mathf.InverseLerp(DispatchMotion.DescentTime, DispatchMotion.DropTime, elapsed);
            float seatSettleAt = DispatchMotion.DropTime - seatSettleDuration;
            float stepEnd = Mathf.InverseLerp(DispatchMotion.DescentTime, DispatchMotion.DropTime, seatSettleAt);
            float step = Ease(Mathf.InverseLerp(.14f, stepEnd, ground));
            Vector2 point = Vector2.Lerp(Vector2.Lerp(origin, touchdown, descent * descent), landing, step);
            float seatTime = Mathf.InverseLerp(seatSettleAt, DispatchMotion.DropTime, elapsed);
            float seatPlant = 4 * seatTime * (1 - seatTime);
            point.y += .7f * seatPlant;
            Vector2 travel = landing - touchdown;
            float heading = Mathf.Atan2(travel.x, -travel.y) * Mathf.Rad2Deg;
            float stride = Mathf.Sin(step * 5 * Mathf.PI) * Mathf.Sin(step * Mathf.PI);
            float turn = Ease(ground / .22f) * (1 - Ease(Mathf.InverseLerp(.58f, stepEnd, ground)));
            heading = Mathf.LerpAngle(0, heading, turn) + stride * 7;
            float impact = Mathf.Sin(Mathf.InverseLerp(0, .34f, ground) * Mathf.PI);
            float size = Mathf.Lerp(10, FormationAntSize, descent) * (1 - impact * .14f + stride * .04f - seatPlant * .10f);

            Color shadow = new(.12f, .24f, .34f, .23f * descent * descent * (1 - ground));
            Vector2 floor = Vector2.Lerp(touchdown, landing, step);
            PanelRect(Centered(floor + new Vector2(0, 3), 7, 2.5f), shadow, 2);
            float dust = (elapsed - DispatchMotion.DescentTime) / dustDuration;
            if (dust >= 0 && dust < 1)
                DrawLandingDust(touchdown + new Vector2(0, 3), dust, index);
            DrawAnt(point, scene.Color, size, heading, Mathf.SmoothStep(0, 1, descent * 4),
                step > 0 && step < 1 ? step * 2.5f : -1);
        }

        private void DrawHoleJump(DispatchMotion scene, int index, float jump, Vector2 mouth, float sink, float fadeStart)
        {
            Vector2 edge = scene.Runs[index].At(1, out _);
            Vector2 forward = (mouth - edge).normalized;
            float across = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .64f, jump));
            float falling = Mathf.InverseLerp(.45f, 1, jump);
            float depth = falling * falling;
            Vector2 landing = Vector2.Lerp(edge, mouth, across);
            float arc = Mathf.Sin(Mathf.Min(jump / .82f, 1) * Mathf.PI) * 11;
            Vector2 point = landing + new Vector2(0, depth * sink - arc);
            float size = (YardAntSize - 4) * Mathf.Lerp(1 + arc * .016f, .10f, depth);
            float opacity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(fadeStart, 1, jump));
            float heading = Mathf.Atan2(forward.x, -forward.y) * Mathf.Rad2Deg;

            Color shadow = new(0, 0, 0, .3f * Mathf.Sin(jump * Mathf.PI));
            PanelRect(Centered(landing, 15 - depth * 6, 7 - depth * 3), shadow, 4);
            DrawAnt(point, scene.Color, size, heading, opacity);
        }

        private void DrawGrainWalks()
        {
            bool covered = false;
            foreach (GrainWalk walk in walks)
            {
                if (animationTime < walk.SinkAt) continue;
                DrawCollectionDive(walk);
                covered = true;
            }
            if (covered) DrawCollectionHoleLip();
            foreach (GrainWalk walk in walks)
            {
                if (animationTime < walk.DiveAt) DrawWalk(walk);
                else if (animationTime < walk.SinkAt) DrawCollectionDive(walk);
            }
            DrawCollectionDeposit();
        }

        private void DrawWalk(GrainWalk walk)
        {
            float t = Mathf.Max(0, animationTime - walk.StartedAt);
            Path route = walk.Route;
            float approach = Mathf.Clamp01(t / walk.Duration);
            Vector2 point = route.At(approach * walk.Approach, out float heading);
            Vector2 contact = route.At(1, out _);
            Vector2 reach = contact - point;
            float gripHeading = Mathf.Atan2(reach.x, -reach.y) * Mathf.Rad2Deg;
            float reachPose = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.90f, 1, approach));
            heading = Mathf.LerpAngle(heading, gripHeading, reachPose);
            heading = Mathf.LerpAngle(0, heading, Ease(t / .075f));
            float stride = Mathf.Sin(t * 42) * 7 * Mathf.Sin(approach * Mathf.PI);
            route.At((approach + .047f) * walk.Approach, out float ahead);
            float antenna = Mathf.Clamp(Mathf.DeltaAngle(heading, ahead), -22, 22) * (1 - reachPose);
            float gait = approach < 1 ? t * 9f : -1;
            float size = Mathf.Lerp(FormationAntSize, GrainWalk.WalkingAntSize, Ease(approach / .16f));
            float nod = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(walk.StartedAt + walk.Duration, walk.PickupAt, animationTime));
            if (walk.PickedUp)
            {
                float liftProgress = Mathf.InverseLerp(walk.PickupAt, walk.CarryAt, animationTime);
                float lift = Mathf.SmoothStep(0, 1, liftProgress);
                float carry = Mathf.InverseLerp(walk.CarryAt, walk.DiveAt, animationTime);
                float approachLength = Mathf.Min(.30f, 11 / walk.ReturnRoute.Distance);
                float plant = Mathf.InverseLerp(1 - approachLength, 1, carry);
                float carryDistance = carry + .45f * approachLength * plant * plant * (1 - plant);
                point = walk.ReturnRoute.At(carryDistance, out float returnHeading);
                nod *= 1 - Mathf.SmoothStep(0, 1, liftProgress * 2.5f);
                float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1, liftProgress));
                heading = Mathf.LerpAngle(gripHeading, returnHeading, turn);
                walk.ReturnRoute.At(carryDistance + .06f, out ahead);
                antenna = Mathf.Clamp(Mathf.DeltaAngle(heading, ahead), -22, 22) * lift;
                gait = carry > 0 ? (animationTime - walk.CarryAt) * 6.2f : -1;
                stride = Mathf.Sin((animationTime - walk.CarryAt) * 48) * 6 * Mathf.Sin(carry * Mathf.PI);
                float neck = size * (.5f - AntHeadFraction);
                float reachWithCargo = Mathf.Lerp(GrainWalk.MandibleReach, GrainWalk.CargoReach, lift);
                Vector2 mouth = point + AntForward(heading + stride) * neck +
                    AntForward(heading + stride + antenna) * (reachWithCargo + nod * 1.4f - neck);
                float dust = (animationTime - walk.PickupAt) / .28f;
                if (dust < 1) DrawTilePickupBurst(contact, dust, Ink(walk.Ant.Color));
                DrawCarriedPixels(walk.Contact.Grain, mouth, liftProgress, 1);
            }
            point += AntForward(heading) * (nod * 1.8f);
            DrawAnt(point, walk.Ant.Color, size * (1 - nod * .07f), heading + stride, 1, gait, antenna);
        }

        private void DrawCollectionDive(GrainWalk walk)
        {
            float lip = CollectionHoleCenter.y + CollectionHoleLipOffset;
            const float size = GrainWalk.WalkingAntSize;
            Vector2 edge = walk.ReturnRoute.At(1, out _);
            float flight = Mathf.InverseLerp(walk.DiveAt, walk.SinkAt, animationTime);
            float sink = Mathf.InverseLerp(walk.SinkAt, walk.FinishedAt, animationTime);
            float groundY = Mathf.Lerp(edge.y, CollectionHoleCenter.y - 3.5f, flight);
            float arc = Mathf.Sin(Mathf.PI * flight);
            float lift = arc * arc;
            float push = Ease(Mathf.InverseLerp(0, .12f, flight)) * (1 - Ease(Mathf.InverseLerp(.12f, .42f, flight)));
            // The shallow arc keeps the ant moving forward in screen space; depth takes over inside the opening.
            float drop = sink * (.48f + sink * (2.04f - 1.52f * sink));
            float depthY = Mathf.Lerp(groundY, lip + size * .5f + .5f, drop);
            Vector2 point = new(edge.x, depthY - 4.3f * lift);
            float depthScale = Mathf.Lerp(1, .76f, drop);
            float width = size * depthScale * (1 + .04f * push - .04f * lift);
            float height = size * depthScale * (1 - .12f * push + .065f * lift);

            float shadow = .64f * Ease(Mathf.InverseLerp(0, .2f, flight)) *
                (1 - Ease(Mathf.InverseLerp(.46f, 1, flight)));
            if (shadow > 0)
                Texture(Centered(new Vector2(edge.x, groundY + 1), 10 + 4 * lift, 4 + lift), deliveryShadow, shadow);
            float brightness = Mathf.Lerp(1, .61f, drop);
            float clip = sink > 0 ? lip : float.PositiveInfinity;
            DrawCarriedPixels(walk.Contact.Grain, point + new Vector2(0, GrainWalk.CargoReach * height / size),
                1, 1, clip, brightness, depthScale);

            float exposedHeight = Mathf.Clamp(clip - point.y + height * .5f, 0, height);
            if (exposedHeight == 0) return;
            float gait = (walk.DiveAt - walk.CarryAt) * 6.2f + .7f * Mathf.Min(flight, .24f);
            int frame = (int)(Mathf.Repeat(gait, 1) * GaitFrameCount);
            Texture2D art = antGait[walk.Ant.Color][frame];
            // The downward-facing sprite is turned 180 degrees, so the visible part uses its lower UV rows.
            Rect exposed = new(point.x - width * .5f, point.y + height * .5f - exposedHeight, width, exposedHeight);
            Matrix4x4 original = GUI.matrix;
            Color oldTint = GUI.color;
            GUI.matrix = RotateInDesignSpace(original, point, 180);
            GUI.color = new Color(brightness, brightness, brightness);
            GUI.DrawTextureWithTexCoords(exposed, art, new Rect(0, 0, 1, exposedHeight / height));
            GUI.color = oldTint;
            GUI.matrix = original;
        }

        private static Vector2 AntForward(float heading)
        {
            float radians = heading * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
        }

        private void DrawCollectionDeposit()
        {
            const float duration = .18f;
            float progress = (animationTime - collectionDepositAt) / duration;
            if (puzzle.Result != Outcome.Playing || progress < 0 || progress >= 1) return;
            float spread = Ease(progress);
            float alpha = (1 - progress) * .48f;
            float width = Mathf.Lerp(30, 38, spread);
            Stroke(Centered(CollectionHoleCenter, width, width * .70f),
                WithAlpha(Hex(0xC89C54), alpha), width * .5f);
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * .5f + .25f) * Mathf.PI;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .7f) * (14 + 9 * spread);
                float size = Mathf.Lerp(2, .7f, progress);
                PanelRect(Centered(CollectionHoleCenter + offset, size, size), WithAlpha(Hex(0xCA944E), alpha), 1);
            }
        }

        private static void DrawTilePickupBurst(Vector2 center, float progress, Color color)
        {
            float distance = 3 + Ease(progress) * 9;
            float alpha = (1 - progress) * .75f;
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * .5f + .25f) * Mathf.PI;
                Vector2 offset = new(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * .62f);
                float size = 2.3f - progress;
                PanelRect(Centered(center + offset, size, size), WithAlpha(color, alpha), 0);
            }
        }

        private static void DrawLandingDust(Vector2 center, float progress, int seed)
        {
            float distance = Ease(progress);
            float alpha = Ease(progress * 8) * (1 - Ease(progress));
            for (int i = 0; i < 3; i++)
            {
                float angle = i * (2 * Mathf.PI / 3) + seed * 1.7f;
                float reach = 2 + distance * (8 - i);
                Vector2 offset = new(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach * .46f);
                float size = (2.3f - i * .3f) * (1 - progress * .5f);
                Color grain = i == 1 ? Hex(0xE6C99A) : Hex(0xBB8B59);
                PanelRect(Centered(center + offset, size, size), WithAlpha(grain, alpha * .85f), size * .5f);
            }
        }

        private void DrawShip(Vector2 point, char color, float alpha, float size, float beamPower, float beamTime, float dropPulse)
        {
            DrawShipBeam(point, alpha, size, beamPower, beamTime, dropPulse);
            DrawShipHull(point, color, alpha, size, beamPower, dropPulse);
        }

        private void DrawShipBeam(Vector2 point, float alpha, float size, float beamPower, float beamTime, float dropPulse)
        {
            if (beamPower <= 0) return;
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = original * Matrix4x4.TRS(point * (1 - size), Quaternion.identity, new Vector3(size, size, 1));
            DrawDeliveryBeam(point + new Vector2(0, 6), beamTime, beamPower, dropPulse, alpha);
            GUI.matrix = original;
        }

        private void DrawShipHull(Vector2 point, char color, float alpha, float size, float beamPower, float dropPulse)
        {
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = original * Matrix4x4.TRS(point * (1 - size), Quaternion.identity, new Vector3(size, size, 1));
            Texture(Centered(point + new Vector2(0, -5), 31, 19), saucerDome, alpha);
            Texture(Centered(point + new Vector2(0, 1), 58, 16), saucerHull, alpha);

            Color port = Hex(0x142F4D);
            port.a = alpha;
            PanelRect(Centered(point + new Vector2(0, 6), 14, 5), port, 3);
            if (beamPower > 0)
            {
                Color light = Color.Lerp(Hex(0x75D8F3), Hex(0xDBFCFF), dropPulse);
                light.a = alpha * beamPower;
                PanelRect(Centered(point + new Vector2(0, 6), 10, 2.5f), light, 2);
            }

            Color marker = Ink(color);
            marker.a = alpha;
            for (int light = -2; light <= 2; light++)
            {
                if (light == 0) continue;
                Vector2 led = point + new Vector2(light * 9, 1 - Mathf.Abs(light));
                PanelRect(Centered(led, 3.7f, 2.7f), marker, 2);
                Color glint = Hex(0xF2FCFF);
                glint.a = alpha * .72f;
                PanelRect(Centered(led + new Vector2(0, -.5f), 1.4f, 1), glint, 1);
            }
            GUI.matrix = original;
        }

        private void DrawDeliveryBeam(Vector2 port, float time, float power, float pulse, float alpha)
        {
            float width = Mathf.Lerp(15, 46, power) + pulse * 3;
            float length = Mathf.Lerp(5, 44, power);
            float visibility = alpha * power;
            Texture(new Rect(port.x - width * .5f, port.y, width, length), beam,
                visibility * (.54f + pulse * .36f));

            for (int band = 0; band < 3; band++)
            {
                float row = Mathf.Repeat(time * 3.4f + band / 3f, 1);
                float fade = Mathf.Sin(row * Mathf.PI);
                float span = Mathf.Lerp(.24f, .98f, row) * width * .76f;
                Color ripple = Hex(0xA6EBFF);
                ripple.a = visibility * fade * (.31f + pulse * .23f);
                PanelRect(Centered(port + new Vector2(0, row * length), span, 1.3f), ripple, .65f);
            }

            for (int spark = 0; spark < 5; spark++)
            {
                float row = Mathf.Repeat(time * (2.1f + spark * .13f) + spark * .29f, 1);
                float sideways = Mathf.Sin(spark * 2.4f + time * 5) * Mathf.Lerp(.085f, .36f, row) * width;
                Color glimmer = Hex(0xE4FAFF);
                glimmer.a = visibility * Mathf.Sin(row * Mathf.PI) * .62f;
                PanelRect(Centered(port + new Vector2(sideways, row * length), 1.6f, 1.6f), glimmer, .8f);
            }
        }

        private void PrepareArt()
        {
            if (background != null) return;
            PrepareSandArt();
            background = MakeTexture(390, 777, (x, y) =>
            {
                int px = Mathf.RoundToInt(x * 389), py = Mathf.RoundToInt(y * 776);
                float vignette = new Vector2((x - .5f) * .85f, (1 - y) * .62f).magnitude;
                Color paper = Color.Lerp(Hex(0xFFFCF4), Page, Mathf.Clamp01(vignette));
                return Color.Lerp(paper, Hex(0xA49B7E), SurfaceGrain(px, py) * .028f);
            });
            arenaSurface = MakeTexture(326, 140, (x, y) =>
            {
                float distance = new Vector2((x - .5f) * 1.17f, (y - .51f) * .85f).magnitude;
                float light = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.03f, .58f, distance));
                float grain = SurfaceGrain(Mathf.RoundToInt(x * 325), Mathf.RoundToInt(y * 139));
                Color surface = Color.Lerp(Hex(0xF2ECDE), Hex(0xFFFCF5), light);
                return Color.Lerp(surface, Hex(0xD2C6AB), grain * .042f);
            });
            deliveryShadow = MakeTexture(80, 32, (x, y) =>
            {
                float ellipse = new Vector2(x * 2 - 1, y * 2 - 1).magnitude;
                float density = 1 - Mathf.SmoothStep(0, 1, ellipse);
                return WithAlpha(Hex(0x57452E), density * density * .48f);
            });
            soil = MakeTexture(160, 112, (x, y) =>
            {
                float grain = SurfaceGrain(Mathf.RoundToInt(x * 159), Mathf.RoundToInt(y * 111));
                float light = Mathf.Clamp01(.34f + .34f * y + .18f * (1 - x) + .09f * grain);
                return Color.Lerp(Hex(0xBDB398), Hex(0xE7DDC6), light);
            });
            saucerHull = MakeTexture(130, 44, (x, y) =>
            {
                float radius = new Vector2(x * 2 - 1, y * 2 - 1).magnitude;
                Color alloy = Color.Lerp(Hex(0x254964), Hex(0xC8E7F4), Mathf.SmoothStep(0, 1, y));
                float rim = 1 - Mathf.Clamp01(Mathf.Abs(y - .62f) * 13);
                Color metal = Color.Lerp(alloy, Hex(0xF5FCFF), rim * .67f);
                metal = Color.Lerp(metal, Hex(0x28465E), Mathf.InverseLerp(.84f, .99f, radius) * .54f);
                metal.a = EllipseAlpha(x, y);
                return metal;
            });
            saucerDome = MakeTexture(78, 52, (x, y) =>
            {
                float radius = new Vector2(x * 2 - 1, y * 2 - 1).magnitude;
                float glow = 1 - Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(.37f, .71f)) * 1.48f);
                Color glass = Color.Lerp(Hex(0x204867), Hex(0x81DAF2), glow);
                float shine = 1 - Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(.32f, .76f)) * 7);
                glass = Color.Lerp(glass, Hex(0xEFFDFF), shine * .9f);
                glass = Color.Lerp(glass, Hex(0x224560), Mathf.InverseLerp(.86f, 1, radius) * .56f);
                glass.a = EllipseAlpha(x, y);
                return glass;
            });
            beam = MakeTexture(64, 64, (x, y) =>
            {
                float width = Mathf.Lerp(.49f, .12f, y);
                float softness = Mathf.SmoothStep(0, 1, (width - Mathf.Abs(x - .5f)) * 12);
                return new Color(.29f, .83f, 1, softness * Mathf.Sqrt(y) * .6f);
            });

            PrepareAntPoses();
            PrepareExitArt();
        }

        private void PrepareAntPoses()
        {
            const int frameSize = 96;
            Color32[] pixels = RenderAntPoses(frameSize);
            bool fallback = pixels == null;
            int sourceRows = AntColors.Length;
            if (fallback)
            {
                Texture2D sheet = LoadInterfaceTexture("glossy-ants", readable: true);
                pixels = sheet.GetPixels32();
                sourceRows = sheet.height / frameSize;
                Release(sheet);
            }
            int sheetWidth = (GaitFrameCount + 1) * frameSize;
            var frame = new Color32[frameSize * frameSize];
            for (int row = 0; row < AntColors.Length; row++)
            {
                char color = AntColors[row];
                int y = (sourceRows - row % sourceRows - 1) * frameSize;
                var gait = new Texture2D[GaitFrameCount];
                for (int column = 0; column <= gait.Length; column++)
                {
                    for (int line = 0; line < frameSize; line++)
                    {
                        int offset = (y + line) * sheetWidth + column * frameSize;
                        Array.Copy(pixels, offset, frame, line * frameSize, frameSize);
                    }
                    if (fallback && row >= sourceRows) MatchTintPixels(frame, Ink(color), 1.12f, .12f);
                    Texture2D pose = Upload(frameSize, frameSize, frame);
                    if (column == 0) ants[color] = pose;
                    else gait[column - 1] = pose;
                }
                antGait[color] = gait;
            }
        }

        private static float SurfaceGrain(int x, int y)
        {
            ulong bits = unchecked((uint)(x * 374761393 + y * 668265263));
            bits = unchecked((bits ^ (bits >> 13)) * 1274126177u);
            return (bits & 255u) / 255f;
        }

        private static float EllipseAlpha(float x, float y) =>
            Mathf.Clamp01((1 - new Vector2(x * 2 - 1, y * 2 - 1).magnitude) * 28);

        private static Texture2D MakeTexture(int width, int height, Func<float, float, Color> sample, bool mipmaps = false)
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = sample(x / (width - 1f), y / (height - 1f));
            return Upload(width, height, pixels, mipmaps);
        }

        private static Texture2D MatchTint(Texture2D source, Color match, float richness, float lift)
        {
            Color32[] pixels = source.GetPixels32();
            MatchTintPixels(pixels, match, richness, lift);
            return Upload(source.width, source.height, pixels);
        }

        private static void MatchTintPixels(Color32[] pixels, Color match, float richness, float lift)
        {
            Color.RGBToHSV(match, out float hue, out float targetSaturation, out float targetValue);
            float saturationScale = Mathf.Lerp(.12f, 1, targetSaturation);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color original = pixels[i];
                Color.RGBToHSV(original, out _, out float saturation, out float value);
                value = Mathf.Lerp(value, Mathf.Sqrt(value), lift * saturation);
                value *= Mathf.Lerp(targetValue, 1, (1 - saturation) * .65f);
                Color tinted = Color.HSVToRGB(hue, Mathf.Clamp01(saturation * richness * saturationScale), value);
                tinted.a = original.a;
                pixels[i] = tinted;
            }
        }

        private static Texture2D Upload(int width, int height, Color32[] pixels, bool mipmaps = false)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipmaps)
            {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
                filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(mipmaps, true);
            return texture;
        }
    }
}
