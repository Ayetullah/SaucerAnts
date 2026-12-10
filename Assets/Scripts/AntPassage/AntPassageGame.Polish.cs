using System;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private enum ExitCue { None, Sent, NoPath, NoRoom }
        private const float ExitCueDuration = .42f;
        private const float ExitDenialHintDuration = 1.42f;
        private readonly ExitCue[] exitCues = new ExitCue[AntColors.Length];
        private readonly float[] exitCueTimes = new float[AntColors.Length];
        private readonly int[] exitCueTrays = new int[AntColors.Length];
        private static readonly Color BlockedAmber = Hex(0xA75B39);
        private static readonly Color TrayCueInk = Hex(0x78756B);
        private int deniedExit = -1;

        private void ResetBoardCues()
        {
            Array.Clear(exitCues, 0, exitCues.Length);
            Array.Clear(exitCueTimes, 0, exitCueTimes.Length);
            Array.Clear(exitCueTrays, 0, exitCueTrays.Length);
            deniedExit = -1;
        }

        private void SetExitCue(int exit, ExitCue cue)
        {
            exitCues[exit] = cue;
            exitCueTimes[exit] = animationTime;
            deniedExit = cue is ExitCue.NoRoom or ExitCue.NoPath ? exit : -1;
            if (cue == ExitCue.NoRoom)
            {
                int slot = puzzle.WaitingSlot(exit);
                exitCueTrays[exit] = slot < 0 ? (1 << puzzle.WaitingSlotCount) - 1 : 1 << slot;
            }
        }

        private float CueProgress(int exit) => exitCues[exit] == ExitCue.None ? 1 :
            Mathf.Clamp01((animationTime - exitCueTimes[exit]) / ExitCueDuration);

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
                float width = art.width * .96f + Ease(t) * 8;
                Color gleam = Color.Lerp(Ink(AntColors[exit]), Hex(0xFFE4A2), .62f);
                Stroke(Centered(art.center + new Vector2(0, 1), width, width * .78f),
                    WithAlpha(gleam, .8f * (1 - t)), width * .5f);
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
            if (exitCues[deniedExit] == ExitCue.NoRoom)
            {
                int trays = exitCueTrays[deniedExit];
                return (trays & (trays - 1)) != 0 ? "No bay for this color" : "Waiting bay is full";
            }
            return Array.IndexOf(puzzle.Cells, AntColors[deniedExit]) >= 0
                ? "No path to this exit" : "No ants left for this exit";
        }

        private bool DrawExitDenialHint()
        {
            string text = ExitDenialHint(out float alpha);
            if (text == null || alpha <= 0) return false;
            bool noRoom = exitCues[deniedExit] == ExitCue.NoRoom;
            Color fill = noRoom ? Hex(0xFFF0D1) : Hex(0xFBE9DF);
            Color ink = noRoom ? Hex(0x75491D) : Hex(0x803D2D);
            Rect hint = new(162 + (1 - alpha) * 5, ArenaTop + 6, 205, 24);
            Box(hint, WithAlpha(fill, alpha), WithAlpha(Color.Lerp(ink, fill, .55f), alpha), 12);
            Label(hint, text, WithAlpha(ink, alpha), 13, true, TextAnchor.MiddleCenter);
            return true;
        }

        private static Rect FormationTray(int slot) => new(FormationPoint(slot, 0).x - FormationTrayWidth * .5f,
            FormationTop, FormationTrayWidth, FormationTrayHeight);

        private Rect ActiveFormationTray(int slot)
        {
            if (puzzle.WaitingSlotCount == SlotCount) return FormationTray(slot);
            return new Rect(FormationSeat(slot, 0, puzzle.WaitingSlotCount).x - FormationTrayWidth * .5f,
                FormationTop, FormationTrayWidth, FormationTrayHeight);
        }

        private static Color BayAccent(char color) => Color.Lerp(Ink(color), Navy, .36f);

        private void DrawTrayCues()
        {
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
                float emphasis = Mathf.Max(full * .55f, denied);
                if (emphasis <= 0) continue;
                Rect tray = ActiveFormationTray(slot);
                Color edge = Color.Lerp(TrayCueInk, Hex(0xA66E2D), denied);
                Stroke(tray, WithAlpha(edge, emphasis), FormationTrayRadius);
                PanelRect(new Rect(tray.x + 9, tray.y + 2, tray.width - 18, 2),
                    WithAlpha(edge, emphasis * .8f), 1);
            }

            foreach (DispatchMotion flight in flights)
                for (int ant = flight.LandedCount; ant < flight.Landings.Length; ant++)
                {
                    float untilContact = flight.DropAt(ant) + DispatchMotion.DescentTime - flight.Elapsed;
                    if (untilContact <= 0) continue;
                    float opacity = Mathf.Lerp(.72f, .38f, Ease(flight.Elapsed / .26f)) * Ease(untilContact / .09f);
                    Stroke(Centered(flight.Landings[ant], 6.5f, 6.5f), WithAlpha(BayAccent(flight.Color), opacity), 3.25f);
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
            if (!CanUseBoard || pointerHeld || puzzle.Level != 0 || puzzle.Moves != 0 || IsCompleted(0) || viewTime < firstPulseAt)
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
            Color rim = Color.Lerp(Ink(AntColors[exit]), Hex(0xFFEDB2), .64f);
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
                    if (puzzle.Reach(exit).Ants.Count == 0) continue;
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
