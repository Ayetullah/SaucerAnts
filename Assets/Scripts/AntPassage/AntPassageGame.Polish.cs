using System;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private enum ExitCue { None, Sent, NoPath, NoRoom, Locked }
        private const float ExitCueDuration = .42f;
        private const float ExitRingDuration = .33f;
        private const float ExitDenialHintDuration = 1.42f;
        private const float BayPressureDuration = 1.8f;
        private readonly ExitCue[] exitCues = new ExitCue[AntColors.Length];
        private readonly float[] exitCueTimes = new float[AntColors.Length];
        private readonly int[] exitCueTrays = new int[AntColors.Length];
        private static readonly Color BlockedAmber = Hex(0xA75B39);
        private static readonly Color TrayCueInk = Hex(0x78756B);
        private static readonly Color LockSilver = Hex(0xBBC5CE);
        private static readonly Color LockGlint = Hex(0xF2F7FC);
        private int deniedExit = -1;
        private float lastBayReservedAt;
        private readonly bool[] obstacleWasActive = new bool[Columns * Rows];
        private readonly float[] obstacleOpenedAt = new float[Columns * Rows];
        private BoardObstacle inspectedObstacle;
        private float obstacleInspectedAt;

        private void ResetBoardCues()
        {
            Array.Clear(exitCues, 0, exitCues.Length);
            Array.Clear(exitCueTimes, 0, exitCueTimes.Length);
            Array.Clear(exitCueTrays, 0, exitCueTrays.Length);
            deniedExit = -1;
            lastBayReservedAt = float.NegativeInfinity;
            Array.Fill(obstacleOpenedAt, float.NegativeInfinity);
            inspectedObstacle = default;
        }

        private void SetExitCue(int exit, ExitCue cue)
        {
            exitCues[exit] = cue;
            exitCueTimes[exit] = animationTime;
            deniedExit = cue is ExitCue.NoRoom or ExitCue.NoPath or ExitCue.Locked ? exit : -1;
            if (cue == ExitCue.NoRoom)
            {
                int slot = puzzle.WaitingSlot(exit);
                exitCueTrays[exit] = slot < 0 ? (1 << puzzle.WaitingSlotCount) - 1 : 1 << slot;
            }
        }

        private float CueProgress(int exit) => exitCues[exit] == ExitCue.None ? 1 :
            Mathf.Clamp01((animationTime - exitCueTimes[exit]) /
                (exitCues[exit] == ExitCue.Sent ? ExitRingDuration : ExitCueDuration));

        private float ExitNudge(int exit)
        {
            if (exitCues[exit] != ExitCue.NoPath) return 0;
            float t = CueProgress(exit);
            return Mathf.Sin(t * Mathf.PI * 4) * (1 - t) * (1 - t) * 4;
        }

        private static void DrawReadyExitRim(Rect art, Color accent, float pressAmount)
        {
            float width = art.width * .98f;
            float height = width * .78f;
            Vector2 center = art.center + new Vector2(0, 1);
            Color rim = Color.Lerp(accent, Hex(0xFFECB6), Mathf.Lerp(.48f, .74f, pressAmount));
            GUI.DrawTexture(Centered(center, width, height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                WithAlpha(rim, Mathf.Lerp(.86f, 1, pressAmount)), Mathf.Lerp(1.45f, 2, pressAmount), height * .5f);
        }

        private void DrawExitCue(int exit, Rect rect, Rect art)
        {
            float t = CueProgress(exit);
            if (t >= 1) return;
            if (exitCues[exit] == ExitCue.Sent)
            {
                float remaining = 1 - t;
                float expansion = 1 - remaining * remaining * remaining;
                float width = rect.width * Mathf.Lerp(.67f, 1.2f, expansion);
                float height = width * .80f;
                Color ink = WithAlpha(DisplayInk(AntColors[exit]), .88f * remaining);
                GUI.DrawTexture(Centered(art.center + new Vector2(0, 1), width, height), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0, ink, 2, height * .5f);
                return;
            }

            float spread = Ease(t) * 12;
            Rect pulse = Centered(rect.center, rect.width + spread, rect.height + spread);
            Stroke(pulse, WithAlpha(BlockedAmber, .9f * (1 - t)), 9 + spread * .5f);
            Stroke(rect, WithAlpha(BlockedAmber, .72f * (1 - t)), 9);
        }

        private string ExitDenialHint(out float alpha)
        {
            alpha = 0;
            if (!CanUseBoard || deniedExit < 0) return null;
            float age = animationTime - exitCueTimes[deniedExit];
            if (age >= ExitDenialHintDuration || puzzle.CanSend(deniedExit)) return null;
            alpha = Ease((age + .025f) / .12f) * (1 - Ease((age - ExitDenialHintDuration + .30f) / .30f));
            if (exitCues[deniedExit] == ExitCue.Locked) return "Use the exit with the matching key";
            if (exitCues[deniedExit] == ExitCue.NoRoom)
            {
                int trays = exitCueTrays[deniedExit];
                return (trays & (trays - 1)) != 0 ? "No bay for this color" : "Waiting bay is full";
            }
            return puzzle.HasYardAnts(AntColors[deniedExit])
                ? "No path to this exit" : "No ants left for this exit";
        }

        private bool DrawExitDenialHint()
        {
            string text = ExitDenialHint(out float alpha);
            if (text == null || alpha <= 0) return false;
            bool noRoom = exitCues[deniedExit] == ExitCue.NoRoom;
            Color fill = noRoom ? Hex(0xFFF0D1) : Hex(0xFBE9DF);
            Color ink = noRoom ? Hex(0x75491D) : Hex(0x803D2D);
            DrawBoardHint(text, WithAlpha(fill, alpha), WithAlpha(Color.Lerp(ink, fill, .55f), alpha),
                WithAlpha(ink, alpha), 13, (1 - alpha) * 5);
            return true;
        }

        private void InspectObstacle(Vector2 first, Vector2 last)
        {
            foreach (BoardObstacle obstacle in puzzle.Definition.Obstacles)
            {
                if (puzzle.ObstacleRemaining(obstacle) == 0 || !Hit(CellRect(obstacle.Cell), first, last)) continue;
                inspectedObstacle = obstacle;
                obstacleInspectedAt = animationTime;
                deniedExit = -1;
                return;
            }
        }

        private bool DrawObstacleHint()
        {
            var obstacles = puzzle.Definition.Obstacles;
            if (!CanUseBoard || obstacles.Length == 0) return false;

            BoardObstacle obstacle = inspectedObstacle;
            bool tapped = obstacle.Kind != ObstacleKind.None && animationTime - obstacleInspectedAt < 2.6f;
            if (!tapped && puzzle.Moves != 0) return false;
            if (!tapped) obstacle = obstacles[0];
            int remaining = puzzle.ObstacleRemaining(obstacle);
            if (remaining == 0) return false;

            string text = !tapped && obstacles.Length > 1 ? "Check the marked ants and exits" : obstacle.Kind switch
            {
                ObstacleKind.Hidden => "Send an adjacent ant to reveal",
                ObstacleKind.Frozen => remaining == 1 ? "Send 1 adjacent ant to thaw" : $"Send {remaining} adjacent ants to thaw",
                _ => "Use the exit with the key"
            };
            DrawBoardHint(text, Hex(0xF2F1E6), Hex(0xC8C9B6), Navy, 12);
            return true;
        }

        private void DrawBoardHint(string text, Color fill, Color edge, Color ink, int fontSize, float slide = 0)
        {
            const float arenaInset = 11, horizontalPadding = 12, minHeight = 24;
            var content = new GUIContent(text);
            type.fontSize = fontSize;
            type.fontStyle = FontStyle.Bold;
            type.alignment = TextAnchor.MiddleCenter;
            type.normal.textColor = ink;
            type.wordWrap = false;

            float textWidth = Mathf.Ceil(type.CalcSize(content).x) + 2;
            float maxTextWidth = ArenaPanel.width - 2 * (arenaInset + horizontalPadding);
            float innerWidth = Mathf.Min(textWidth, maxTextWidth);
            type.wordWrap = textWidth > maxTextWidth;
            float height = type.wordWrap ? Mathf.Max(minHeight, Mathf.Ceil(type.CalcHeight(content, innerWidth)) + 8) : minHeight;
            float width = innerWidth + 2 * horizontalPadding;
            Rect hint = new(ArenaPanel.xMax - arenaInset - width + slide, ArenaTop + 6, width, height);
            Box(hint, fill, edge, 12);
            GUI.Label(new Rect(hint.x + horizontalPadding, hint.y, innerWidth, height), content, type);
        }

        private void CaptureObstacleState()
        {
            foreach (BoardObstacle obstacle in puzzle.Definition.Obstacles)
                obstacleWasActive[obstacle.Cell] = puzzle.ObstacleRemaining(obstacle) > 0;
        }

        private void ShowOpenedObstacles()
        {
            foreach (BoardObstacle obstacle in puzzle.Definition.Obstacles)
            {
                if (!obstacleWasActive[obstacle.Cell] || puzzle.ObstacleRemaining(obstacle) > 0) continue;
                obstacleOpenedAt[obstacle.Cell] = animationTime;
                if (obstacle.Kind == ObstacleKind.Key && exitCues[obstacle.Target] == ExitCue.Locked &&
                    !puzzle.IsExitLocked(obstacle.Target))
                    exitCues[obstacle.Target] = ExitCue.None;
            }
        }

        private void DrawObstaclePulses()
        {
            foreach (BoardObstacle obstacle in puzzle.Definition.Obstacles)
            {
                float age = animationTime - obstacleOpenedAt[obstacle.Cell];
                const float duration = .48f;
                if (age >= duration) continue;
                bool key = obstacle.Kind == ObstacleKind.Key;
                if (key && puzzle.IsExitLocked(obstacle.Target)) continue;
                Rect cell = key ? ExitRect(obstacle.Target) : CellRect(obstacle.Cell);
                float progress = Ease(age / duration);
                float spread = 7 * progress;
                Color ink = key ? DisplayInk(AntColors[obstacle.Target]) : Hex(0x66B7CE);
                Stroke(Centered(cell.center, cell.width - 3 + spread, cell.height - 3 + spread),
                    WithAlpha(ink, .9f * (1 - progress)), 8);
            }
        }

        private void DrawAntBackMark(Vector2 center, bool frozen, int remaining)
        {
            // The idle ant's abdomen is centered at 28.6% of the sprite height from the bottom.
            Vector2 back = center + new Vector2(0, YardAntSize * .214f);
            Rect mark = Centered(back, 10, 11);
            PanelRect(mark, frozen ? Hex(0x236C8B) : Hex(0x434854), 5);
            Label(mark, frozen ? remaining.ToString() : "?", Color.white, 10, true, TextAnchor.MiddleCenter);
        }

        private static void DrawExitKey(Rect art, Color targetColor)
        {
            Vector2 center = art.center + new Vector2(0, art.height * ExitMouthOffsetY);
            DrawKeyIcon(center, art.width * ExitMouthRadius, Color.Lerp(targetColor, Color.white, .32f));
        }

        private static void DrawKeyIcon(Vector2 center, float size, Color ink)
        {
            Vector2 bow = center + new Vector2(-.23f, -.07f) * size;
            float bowWidth = .40f * size;
            GUI.DrawTexture(Centered(bow, bowWidth, bowWidth), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, ink, .10f * size, bowWidth * .5f);
            Vector2 stemStart = center + new Vector2(-.065f, -.02f) * size;
            Vector2 stemTip = center + new Vector2(.34f, .085f) * size;
            Vector2 innerTooth = Vector2.Lerp(stemStart, stemTip, .55f);
            DrawLine(stemStart, stemTip, ink, .115f * size);
            DrawLine(innerTooth, innerTooth + new Vector2(-.04f, .13f) * size, ink, .095f * size);
            DrawLine(stemTip, stemTip + new Vector2(-.042f, .16f) * size, ink, .095f * size);
        }

        private static void DrawExitLock(Rect art)
        {
            Vector2 center = art.center + new Vector2(0, art.height * ExitMouthOffsetY);
            Rect shackle = Centered(center + new Vector2(0, -4), 12, 12);
            GUI.DrawTexture(shackle, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Navy, 3.7f, 6);
            shackle = Centered(shackle.center, 10, 10);
            GUI.DrawTexture(shackle, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, LockGlint, 1.7f, 5);
            Box(Centered(center + new Vector2(0, 4), 17, 12), LockSilver, Navy, 4);
            PanelRect(Centered(center + new Vector2(0, 0), 10, 1), LockGlint, .5f);
            PanelRect(Centered(center + new Vector2(-.25f, 3), 4, 4), Navy, 2);
            PanelRect(Centered(center + new Vector2(-.25f, 5.4f), 2, 3.5f), Navy, 1);
        }

        private static Rect FormationTray(int slot) => new(FormationPoint(slot, 0).x - FormationTrayWidth * .5f,
            FormationTop, FormationTrayWidth, FormationTrayHeight);

        private Rect ActiveFormationTray(int slot)
        {
            if (puzzle.WaitingSlotCount == SlotCount) return FormationTray(slot);
            return new Rect(FormationSeat(slot, 0, puzzle.WaitingSlotCount).x - FormationTrayWidth * .5f,
                FormationTop, FormationTrayWidth, FormationTrayHeight);
        }

        private Color BayAccent(char color) => Color.Lerp(DisplayInk(color), Navy, .36f);

        private int LastFreeWaitingBay()
        {
            int last = -1;
            for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
            {
                if (puzzle.SlotColor(slot) != Empty) continue;
                if (last >= 0) return -1;
                last = slot;
            }
            return last;
        }

        private float BayPressureAlpha => !AllWaitingBaysOccupied() ? 0 :
            1 - Ease((animationTime - lastBayReservedAt - (BayPressureDuration - .35f)) / .35f);

        private bool DrawBayPressureHint()
        {
            if (!CanUseBoard) return false;
            float alpha = BayPressureAlpha;
            if (alpha <= 0) return false;
            DrawBoardHint("Last bay reserved", WithAlpha(Hex(0xFFF0D1), alpha),
                WithAlpha(Hex(0xCB984F), alpha), WithAlpha(Hex(0x75491D), alpha), 13);
            return true;
        }

        private void DrawTrayCues()
        {
            int lastFreeBay = LastFreeWaitingBay();
            float pressure = BayPressureAlpha;
            for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
            {
                int remaining = puzzle.FreeWaitingSpace(slot);
                float full = 1 - Mathf.InverseLerp(0, 4, remaining);
                float denied = 0;
                for (int exit = 0; exit < ExitCount; exit++)
                    if (exitCues[exit] == ExitCue.NoRoom && (exitCueTrays[exit] & (1 << slot)) != 0)
                    {
                        float age = animationTime - exitCueTimes[exit];
                        if (age < ExitDenialHintDuration && puzzle.FreeWaitingSpace(puzzle.WaitingSlot(exit)) == 0)
                            denied = Mathf.Max(denied, 1 - Ease(age / ExitDenialHintDuration));
                    }
                float warning = slot == lastFreeBay ? .74f : pressure * .92f;
                float emphasis = Mathf.Max(full * .55f, Mathf.Max(denied, warning));
                if (emphasis <= 0) continue;
                Rect tray = ActiveFormationTray(slot);
                Color edge = Color.Lerp(TrayCueInk, Hex(0xA66E2D), Mathf.Max(denied, warning));
                Stroke(Centered(tray.center, tray.width + 3, tray.height + 3),
                    WithAlpha(edge, emphasis), FormationTrayRadius + 1.5f);
            }

            foreach (DispatchMotion flight in flights)
                for (int ant = flight.LandedCount; ant < flight.Dispatch.Arrivals.Count; ant++)
                {
                    float untilContact = flight.DropAt(ant) + DispatchMotion.DescentTime - flight.Elapsed;
                    if (untilContact <= 0 ||
                        !TryVisibleFormationPoint(flight.Dispatch.Arrivals[ant], out Vector2 landing)) continue;
                    float opacity = Mathf.Lerp(.72f, .38f, Ease(flight.Elapsed / .26f)) * Ease(untilContact / .09f);
                    Stroke(Centered(landing, 6.5f, 6.5f), WithAlpha(BayAccent(flight.Color), opacity), 3.25f);
                }
        }

        private bool AllWaitingBaysOccupied()
        {
            for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
                if (puzzle.SlotColor(slot) == Empty) return false;
            return true;
        }

        private int OpeningHint(out ulong grains, out float strength)
        {
            grains = 0;
            strength = 0;
            const float firstPulseAt = .88f, interval = 2.7f, pulseDuration = .74f;
            if (!CanUseBoard || pointerHeld || puzzle.Level != 0 || puzzle.Moves != 0 || campaign.IsCompleted(0) || viewTime < firstPulseAt)
                return -1;
            float phase = Mathf.Repeat(viewTime - firstPulseAt, interval) / pulseDuration;
            if (phase >= 1) return -1;

            EnsureFigure(puzzle.Level);
            for (int exit = 0; exit < ExitCount; exit++)
            {
                if (!puzzle.CanSend(exit)) continue;
                grains = animalLayers[puzzle.Level].PreviewContacts(puzzle.RemainingGrains, exit, reservedGrains, 0, 1);
                if (grains == 0) continue;
                strength = Mathf.Sin(Mathf.PI * phase);
                return exit;
            }
            return -1;
        }

        private void DrawOpeningHint(int exit, float strength)
        {
            Rect art = exitArtRects[exit];
            float width = art.width * .96f + strength * 7;
            Color rim = Color.Lerp(DisplayInk(AntColors[exit]), Hex(0xFFEDB2), .64f);
            Stroke(Centered(art.center + new Vector2(0, 1), width, width * .78f), WithAlpha(rim, strength), width * .5f);
        }

        private void DrawFailureCue()
        {
            float alpha = .91f * (1 - Ease(resultTime / .58f));
            if (alpha <= 0) return;
            if (puzzle.Result == Outcome.Overflow)
            {
                int allTrays = (1 << puzzle.WaitingSlotCount) - 1;
                int blockedTrays = AllWaitingBaysOccupied() ? allTrays : 0;
                for (int exit = 0; exit < ExitCount && blockedTrays != allTrays; exit++)
                {
                    if (!puzzle.HasReachableAnt(exit)) continue;
                    int slot = puzzle.WaitingSlot(exit);
                    if (puzzle.FreeWaitingSpace(slot) == 0) blockedTrays |= slot < 0 ? allTrays : 1 << slot;
                }
                for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
                    if ((blockedTrays & (1 << slot)) != 0)
                        Stroke(ActiveFormationTray(slot), WithAlpha(TrayCueInk, alpha), FormationTrayRadius);
            }
            else
                foreach (int cell in puzzle.Definition.ExitCells) Stroke(CellRect(cell), WithAlpha(BlockedAmber, alpha * .85f), 8);
        }
    }
}
