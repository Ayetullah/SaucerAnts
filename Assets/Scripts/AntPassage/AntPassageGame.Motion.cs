using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private AntPassageMotionState motion;
        private MotionItems<DispatchMotion> flights => motion.Flights;
        private MotionItems<GrainWalk> walks => motion.Walks;
        private MotionItems<Placement> landedAnts => motion.LandedAnts;
        private MotionItems<float> holeDustTimes => motion.HoleDustTimes;
        private ulong reservedGrains => motion.ReservedGrains;
        private float animationTime => motion.Time;
        private bool IsAnimating => motion.IsAnimating;

        private void ResetAnimations()
        {
            motion.Reset();
            Array.Fill(exitCoverLevels, float.NaN);
            Array.Clear(grainRevealedUntil, 0, grainRevealedUntil.Length);
            ResetPictureProgress();
        }

        private void UpdateAnimations(float delta)
        {
            GrainLayers layers = animalLayers?[puzzle.Level];
            Rect pictureFrame = animalPictureFrames?[puzzle.Level] ?? default;
            MotionEvents events = motion.Advance(delta, puzzle, layers, pictureFrame);
            if (events.FirstLanding) PlayBoardTone(BoardTone.Arrival);
            if (events.NewlyExposed != 0) MarkRevealedGrains(events.NewlyExposed);
            if (events.FirstBite) PlayPickupFeedback();
        }

        private void DrawFlights()
        {
            // Cover only the ants that are already entering a hole, then draw airborne ants above the lip.
            int coveredExits = 0;
            foreach (DispatchMotion flight in flights)
                if (DrawFlightAnts(flight, behindLip: true)) coveredExits |= 1 << flight.Exit;
            for (int exit = 0; exit < ExitCount; exit++)
                if ((coveredExits & (1 << exit)) != 0)
                    Texture(exitArtRects[exit], exitForegrounds[DisplayAntColor(AntColors[exit])]);
            foreach (DispatchMotion flight in flights)
                if (ShouldDrawShip(flight)) DrawDeliveryShip(flight, hull: false);
            foreach (DispatchMotion flight in flights)
            {
                DrawFlightAnts(flight, behindLip: false);
                for (int i = 0; i < flight.Dispatch.Arrivals.Count; i++)
                {
                    float elapsed = flight.Elapsed - flight.DropAt(i);
                    if (elapsed >= 0 && elapsed < DispatchMotion.DropTime &&
                        TryVisibleFormationPoint(flight.Dispatch.Arrivals[i], out Vector2 landing))
                        DrawLanding(flight, i, elapsed, landing);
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
            bool modeled = exitForegrounds.ContainsKey(DisplayAntColor(scene.Color));
            if (behindLip && !modeled) return false;
            Rect holeArt = exitArtRects[scene.Exit];
            Vector2 mouth = modeled ? holeArt.center + new Vector2(0, holeArt.height * ExitMouthOffsetY) : scene.Hole;
            float sink = modeled ? holeArt.height * .34f : 5;
            bool drewJump = false;
            for (int i = 0; i < scene.Runs.Length; i++)
            {
                float elapsed = scene.Elapsed - scene.RunStarts[i];
                float run = scene.RunDurations[i];
                if (!behindLip) DrawFootstepDust(scene.Runs[i], elapsed, run, 1, 1);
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
                        gait: progress * scene.Runs[i].Distance / 23,
                        antennaTurn: launch * Mathf.Clamp(Mathf.DeltaAngle(heading, ahead), -20, 20));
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
            float alpha = scene.ShipOpacity;
            float size = scene.ShipDrawScale;
            Vector2 ship = scene.ShipPosition;
            if (hull) DrawShipHull(ship, scene.Color, alpha, size, beamPower, dropPulse);
            else DrawShipBeam(ship, alpha, size, beamPower, scene.Elapsed - scene.ShipParked, dropPulse);
        }

        private void DrawFlightShadow(DispatchMotion scene)
        {
            if (!ShouldDrawShip(scene)) return;
            float grounded = scene.ShipOpacity;
            Vector2 center = new(scene.ShipPosition.x, scene.TouchdownY);
            Texture(Centered(center, Mathf.Lerp(73, 55, grounded) * scene.ShipBaseScale,
                Mathf.Lerp(23, 14, grounded) * scene.ShipBaseScale),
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

        private bool TryVisibleFormationPoint(Placement ant, out Vector2 point)
        {
            int seat = motion.VisibleSeat(ant);
            point = seat < 0 ? default : FormationSeat(ant.Slot, seat, puzzle.WaitingSlotCount);
            return seat >= 0;
        }

        private void DrawLanding(DispatchMotion scene, int index, float elapsed, Vector2 landing)
        {
            const float dustDuration = .15f, seatSettleDuration = .08f;
            Vector2 origin = scene.ShipPort;
            Vector2 touchdown = new(origin.x + Mathf.Clamp((landing.x - origin.x) * .3f, -11, 11), scene.TouchdownY);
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
                DrawFootstepDust(walk.Route, animationTime - walk.StartedAt, walk.Duration, walk.Approach, .78f);
                DrawFootstepDust(walk.ReturnRoute, animationTime - walk.ReturnAt, walk.DiveAt - walk.ReturnAt, 1, .78f);
                float firstImpact = (animationTime - walk.Bites[0].HitAt) / .18f;
                if (firstImpact >= 0 && firstImpact < 1)
                    DrawBiteCrumbs(walk.Bites[0].Target, firstImpact, DisplayInk(walk.Ant.Color), first: true);
                if (animationTime < walk.DiveAt) DrawWalk(walk);
                else if (animationTime < walk.SinkAt) DrawCollectionDive(walk);
            }
            DrawHoleEntryFeedback();
        }

        private void DrawWalk(GrainWalk walk)
        {
            if (animationTime >= walk.ReturnAt)
            {
                DrawReturnWalk(walk);
                return;
            }
            if (animationTime >= walk.StartedAt + walk.Duration)
            {
                DrawEatingAnt(walk);
                return;
            }

            float t = Mathf.Max(0, animationTime - walk.StartedAt);
            AntMotionPath route = walk.Route;
            float approach = Mathf.Clamp01(t / walk.Duration);
            Vector2 point = route.At(approach * walk.Approach, out float heading);
            float reachPose = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.90f, 1, approach));
            heading = Mathf.LerpAngle(heading, walk.Bites[0].Heading, reachPose);
            heading = Mathf.LerpAngle(0, heading, Ease(t / .075f));
            float gait = approach * walk.Approach * route.Distance / 12;
            route.At((approach + .047f) * walk.Approach, out float ahead);
            float antenna = Mathf.Clamp(Mathf.DeltaAngle(heading, ahead), -22, 22) * (1 - reachPose);
            float size = Mathf.Lerp(FormationAntSize, GrainWalk.WalkingAntSize, Ease(approach / .16f));
            DrawArenaAnt(point, walk.Ant.Color, size, heading, gait, antenna);
        }

        private void DrawEatingAnt(GrainWalk walk)
        {
            int index = walk.BitesEaten;
            if (index > 0 && animationTime < walk.Bites[index - 1].EndsAt) index--;
            TileBite bite = walk.Bites[index];
            float growth = Ease((animationTime - walk.Bites[0].ArrivesAt) / GrainWalk.EatingSizeTransition);
            float size = Mathf.Lerp(GrainWalk.WalkingAntSize, GrainWalk.EatingAntSize, growth);
            if (animationTime < bite.ArrivesAt)
            {
                float step = Ease(Mathf.InverseLerp(bite.StartsAt, bite.ArrivesAt, animationTime));
                Vector2 walking = bite.Walk.At(step, out float stepHeading);
                stepHeading = Mathf.LerpAngle(stepHeading, bite.Heading, Ease(Mathf.InverseLerp(.7f, 1, step)));
                DrawArenaAnt(walking, walk.Ant.Color, size, stepHeading, step * bite.Walk.Distance / 12);
                return;
            }

            Vector2 forward = AntForward(bite.Heading);
            float reach = Ease(Mathf.InverseLerp(bite.LungeAt, bite.HitAt, animationTime));
            float swallow = Mathf.InverseLerp(bite.HitAt, bite.EndsAt, animationTime);
            float biteSize = size * (1 + .09f * reach * (1 - Ease(swallow)));
            float lungeDistance = Mathf.Min(2, Vector2.Distance(bite.Stance, bite.Target) * .22f);
            Vector2 point = Vector2.Lerp(bite.Stance + forward * reach * lungeDistance, bite.Target, Ease(swallow));
            int grain = walk.Contact.Grain;
            if (index == 0 && animationTime < bite.HitAt)
            {
                float focus = Ease(Mathf.InverseLerp(bite.ArrivesAt, bite.ArrivesAt + .045f, animationTime));
                DrawPictureBiteCue(grain, bite.TileIndex, focus);
            }
            if (animationTime >= bite.HitAt)
            {
                DrawBittenTile(grain, bite.TileIndex, point + forward * (.365f * biteSize), swallow);
                if (index != 0) DrawBiteCrumbs(bite.Target, swallow, DisplayInk(walk.Ant.Color));
            }
            float nod = reach * (1 - swallow);
            float heading = bite.Heading;
            if (index > 0 && animationTime < bite.LungeAt)
            {
                float turn = Ease(Mathf.InverseLerp(bite.ArrivesAt, bite.LungeAt, animationTime));
                heading = Mathf.LerpAngle(walk.Bites[index - 1].Heading, heading, turn);
            }
            DrawArenaAnt(point, walk.Ant.Color, biteSize, heading, -1, nod * 8);
        }

        private void DrawReturnWalk(GrainWalk walk)
        {
            float time = animationTime - walk.ReturnAt;
            float progress = Mathf.InverseLerp(walk.ReturnAt, walk.DiveAt, animationTime);
            float approachLength = Mathf.Min(.30f, 11 / walk.ReturnRoute.Distance);
            float plant = Mathf.InverseLerp(1 - approachLength, 1, progress);
            float distance = progress + .45f * approachLength * plant * plant * (1 - plant);
            Vector2 point = walk.ReturnRoute.At(distance, out float heading);
            heading = Mathf.LerpAngle(walk.Bites[walk.Bites.Length - 1].Heading, heading, Ease(time / .10f));
            walk.ReturnRoute.At(distance + .06f, out float ahead);
            float antenna = Mathf.Clamp(Mathf.DeltaAngle(heading, ahead), -22, 22);
            float size = Mathf.Lerp(GrainWalk.EatingAntSize, GrainWalk.WalkingAntSize,
                Ease(time / GrainWalk.EatingSizeTransition));
            DrawArenaAnt(point, walk.Ant.Color, size, heading,
                distance * walk.ReturnRoute.Distance / 12, antenna);
        }

        private void DrawArenaAnt(Vector2 point, char color, float size, float heading, float gait, float antenna = 0)
        {
            Texture(Centered(point + new Vector2(0, 2.2f), size * .72f, size * .33f), deliveryShadow, .49f);
            DrawAnt(point, color, size, heading, 1, gait, antenna);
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
            float exposedHeight = Mathf.Clamp(clip - point.y + height * .5f, 0, height);
            if (exposedHeight == 0) return;
            float gait = walk.ReturnRoute.Distance / 12 + .7f * Mathf.Min(flight, .24f);
            Rect uv = AntPoseUv(DisplayAntColor(walk.Ant.Color), gait, 180, out float rotation);
            float visibleFraction = exposedHeight / height;
            Rect exposed = new(point.x - width * .5f, point.y - height * .5f, width, exposedHeight);
            Matrix4x4 original = GUI.matrix;
            Color oldTint = GUI.color;
            if (directionalAntPoses) uv.yMin = uv.yMax - uv.height * visibleFraction;
            else
            {
                uv.height *= visibleFraction;
                exposed.y = point.y + height * .5f - exposedHeight;
                GUI.matrix = RotateInDesignSpace(original, point, rotation);
            }
            GUI.color = new Color(brightness, brightness, brightness);
            GUI.DrawTextureWithTexCoords(exposed, antPoseAtlas, uv);
            GUI.color = oldTint;
            GUI.matrix = original;
        }

        private static Vector2 AntForward(float heading)
        {
            float radians = heading * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
        }

        private void DrawHoleEntryFeedback()
        {
            float now = animationTime + resultTime;
            foreach (float startedAt in holeDustTimes)
            {
                float progress = (now - startedAt) / AntPassageMotionState.HoleDustDuration;
                if (progress >= 1) continue;
                float spread = Ease(progress);
                float alpha = 1 - Ease(progress);
                for (int i = 0; i < 7; i++)
                {
                    float angle = i * (2 * Mathf.PI / 7) + startedAt * 3;
                    Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle) * .6f);
                    float distance = 10 + spread * (9 + i % 3 * 3);
                    Vector2 point = CollectionHoleCenter + direction * distance + Vector2.down * (6 * spread);
                    float size = Mathf.Lerp(3.7f - i % 3 * .6f, .9f, progress);
                    Color grain = i % 3 == 0 ? Hex(0xF2D5A3) : Hex(0xBC8958);
                    PanelRect(Centered(point, size + 2, size + 2), WithAlpha(grain, .24f * alpha), size);
                    PanelRect(Centered(point, size, size), WithAlpha(grain, .87f * alpha), size * .5f);
                }
            }
        }

        private static void DrawBiteCrumbs(Vector2 center, float progress, Color color, bool first = false)
        {
            float spread = Ease(progress);
            float distance = 2 + spread * (first ? 6 : 4);
            float alpha = (1 - progress) * (first ? .89f : .68f);
            if (first)
            {
                float width = 8 + spread * 7;
                Color halo = Color.Lerp(color, Hex(0xFFF0B2), .52f);
                Stroke(Centered(center, width, width * .85f), WithAlpha(halo, alpha * .78f), width * .44f);
            }
            for (int i = 0; i < 3; i++)
            {
                float angle = (i * (2f / 3f) + .25f) * Mathf.PI;
                Vector2 offset = new(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * .62f);
                float size = (first ? 2.4f : 1.7f) - progress;
                PanelRect(Centered(center + offset, size, size), WithAlpha(color, alpha), 0);
            }
        }

        private static void DrawFootstepDust(AntMotionPath path, float elapsed, float duration, float travel, float scale)
        {
            const float lifetime = .22f;
            const float stepInterval = .075f;
            if (elapsed < stepInterval || elapsed >= duration + lifetime || path.Distance * travel < 1) return;

            // Place each puff on a past footfall so it stays on the ground as the ant moves away.
            int latestStep = Mathf.FloorToInt(Mathf.Min(elapsed, duration) / stepInterval);
            for (int step = latestStep; step > 0; step--)
            {
                float stepTime = step * stepInterval;
                float age = (elapsed - stepTime) / lifetime;
                if (age >= 1) break;
                Vector2 point = path.At(travel * stepTime / duration, out float heading);
                Vector2 forward = AntForward(heading);
                Vector2 side = new Vector2(-forward.y, forward.x) * (step % 2 == 0 ? 1 : -1);
                point += (side * (5 + 3 * age) - forward * 3) * scale + Vector2.up * (2 * age);
                float size = Mathf.Lerp(3, 5.8f, Ease(age)) * scale;
                float opacity = Ease(age * 9) * (1 - Ease(age));
                PanelRect(Centered(point, size, size * .74f), WithAlpha(Hex(0xCEA574), opacity * .56f), size * .5f);
                Vector2 fleck = point + (side * 2.3f - forward * 1.2f) * scale;
                PanelRect(Centered(fleck, 1.6f * scale, 1.5f * scale),
                    WithAlpha(Hex(0xAC8258), opacity * .68f), 1);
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
            DrawDeliveryBeam(point + new Vector2(0, DeliveryPortOffset), beamTime, beamPower, dropPulse, alpha);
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
            PanelRect(Centered(point + new Vector2(0, DeliveryPortOffset), 14, 5), port, 3);
            if (beamPower > 0)
            {
                Color light = Color.Lerp(Hex(0x75D8F3), Hex(0xDBFCFF), dropPulse);
                light.a = alpha * beamPower;
                PanelRect(Centered(point + new Vector2(0, DeliveryPortOffset), 10, 2.5f), light, 2);
            }

            Color marker = DisplayInk(color);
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
                float distance = new Vector2((x - .49f) * 1.12f, (y - .60f) * .85f).magnitude;
                float light = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.03f, .58f, distance));
                float grain = SurfaceGrain(Mathf.RoundToInt(x * 325), Mathf.RoundToInt(y * 139));
                Color surface = Color.Lerp(Hex(0xEEE6D2), Hex(0xFFFDF5), light);
                return Color.Lerp(surface, Hex(0xCCBFA0), grain * .029f);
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
            Color32[] pixels = RenderAntPoses(AntPoseSize);
            directionalAntPoses = pixels != null;
            antPoseSize = directionalAntPoses ? AntPoseSize : LegacyAntPoseSize;
            int width = PosesPerHeading * antPoseSize;
            if (directionalAntPoses)
            {
                antPoseAtlas = Upload(width * AntHeadingCount, antPoseSize * DisplayAntColors.Length, pixels);
                return;
            }

            Texture2D sheet = LoadInterfaceTexture("glossy-ants", readable: true);
            Color32[] source = sheet.GetPixels32();
            int sourceRows = sheet.height / antPoseSize;
            Release(sheet);
            int rowSize = width * antPoseSize;
            var rowPixels = new Color32[rowSize];
            pixels = new Color32[rowSize * DisplayAntColors.Length];
            for (int row = 0; row < DisplayAntColors.Length; row++)
            {
                Array.Copy(source, (sourceRows - row % sourceRows - 1) * rowSize, rowPixels, 0, rowSize);
                if (row >= sourceRows) MatchTintPixels(rowPixels, Ink(DisplayAntColors[row]), 1.12f, .12f);
                Array.Copy(rowPixels, 0, pixels, (DisplayAntColors.Length - row - 1) * rowSize, rowSize);
            }
            antPoseAtlas = Upload(width, antPoseSize * DisplayAntColors.Length, pixels);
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
