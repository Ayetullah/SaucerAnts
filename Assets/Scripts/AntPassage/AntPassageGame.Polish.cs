using System;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private enum ExitCue { None, Sent, NoPath, NoRoom }
        private const float ExitCueDuration = .42f;
        private readonly ExitCue[] exitCues = new ExitCue[AntColors.Length];
        private readonly float[] exitCueTimes = new float[AntColors.Length];
        private readonly int[] exitCueTrays = new int[AntColors.Length];
        private static readonly Color BlockedAmber = Hex(0xA75B39);
        private static readonly Color TrayCueInk = Hex(0x78756B);

        private void ResetBoardCues()
        {
            Array.Clear(exitCues, 0, exitCues.Length);
            Array.Clear(exitCueTimes, 0, exitCueTimes.Length);
            Array.Clear(exitCueTrays, 0, exitCueTrays.Length);
        }

        private void SetExitCue(int exit, ExitCue cue)
        {
            exitCues[exit] = cue;
            exitCueTimes[exit] = animationTime;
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
            if (exitCues[exit] != ExitCue.NoPath && exitCues[exit] != ExitCue.NoRoom) return 0;
            float t = CueProgress(exit);
            return Mathf.Sin(t * Mathf.PI * 4) * (1 - t) * (1 - t) * 4;
        }

        private void DrawExitCue(int exit, Rect rect)
        {
            float t = CueProgress(exit);
            if (t >= 1) return;
            bool sent = exitCues[exit] == ExitCue.Sent;
            float spread = Ease(t) * 12;
            Rect pulse = Centered(rect.center, rect.width + spread, rect.height + spread);
            Color tint = sent ? Ink(AntColors[exit]) : BlockedAmber;
            Stroke(pulse, WithAlpha(tint, .9f * (1 - t)), 9 + spread * .5f);
            Stroke(rect, WithAlpha(tint, .72f * (1 - t)), 9);
        }

        private static Rect FormationTray(int slot) => new(FormationPoint(slot, 0).x - FormationTrayWidth * .5f,
            FormationTop, FormationTrayWidth, FormationTrayHeight);

        private Rect ActiveFormationTray(int slot)
        {
            if (puzzle.WaitingSlotCount == SlotCount) return FormationTray(slot);
            return new Rect(FormationSeat(slot, 0, puzzle.WaitingSlotCount).x - FormationTrayWidth * .5f,
                FormationTop, FormationTrayWidth, FormationTrayHeight);
        }

        private void DrawTrayCues()
        {
            for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
            {
                int remaining = puzzle.FreeWaitingSpace(slot);
                float full = 1 - Mathf.InverseLerp(0, 4, remaining);
                float denied = 0;
                for (int exit = 0; exit < ExitCount; exit++)
                    if (exitCues[exit] == ExitCue.NoRoom && (exitCueTrays[exit] & (1 << slot)) != 0)
                        denied = Mathf.Max(denied, 1 - CueProgress(exit));
                float emphasis = Mathf.Max(full * .55f, denied);
                if (emphasis <= 0) continue;
                Rect tray = ActiveFormationTray(slot);
                Stroke(tray, WithAlpha(TrayCueInk, emphasis), 9);
                PanelRect(new Rect(tray.x + 9, tray.yMax - 2, tray.width - 18, 1.5f),
                    WithAlpha(TrayCueInk, emphasis * .63f), 1);
            }

            foreach (DispatchMotion flight in flights)
                for (int ant = flight.LandedCount; ant < flight.Landings.Length; ant++)
                {
                    float untilSeated = flight.DropAt(ant) + DispatchMotion.DropTime - flight.Elapsed;
                    float opacity = Ease(flight.Elapsed / .16f) * Ease(untilSeated / .18f) * .4f;
                    PanelRect(Centered(flight.Landings[ant], 4.5f, 4.5f), WithAlpha(TrayCueInk, opacity), 2.25f);
                }
        }

        private void DrawOpeningHint()
        {
            if (!CanUseBoard || pointerHeld || puzzle.Level != 0 || puzzle.Moves != 0 || viewTime < 3.6f) return;
            EnsureFigure(puzzle.Level);
            for (int exit = 0; exit < ExitCount; exit++)
            {
                if (!puzzle.CanSend(exit) ||
                    animalLayers[puzzle.Level].PreviewContacts(puzzle.RemainingGrains, exit, 0, 0, 1) == 0) continue;
                float t = Mathf.Repeat((viewTime - 3.6f) / 2.7f, 1);
                float envelope = Mathf.Sin(Mathf.Min(t / .53f, 1) * Mathf.PI);
                Rect rect = ExitRect(exit);
                float span = 34 + t * 18;
                Stroke(Centered(rect.center, span, span), WithAlpha(Hex(0xFFEDB2), envelope * .85f), span * .5f);
                break;
            }
        }

        private void DrawFailureCue()
        {
            float alpha = .91f * (1 - Ease(resultTime / ResultRevealTime));
            if (alpha <= 0) return;
            if (puzzle.Result == Outcome.Overflow)
            {
                int blockedTrays = 0;
                for (int exit = 0; exit < ExitCount; exit++)
                {
                    if (puzzle.Reach(exit).Ants.Count == 0) continue;
                    int slot = puzzle.WaitingSlot(exit);
                    blockedTrays |= slot < 0 ? (1 << puzzle.WaitingSlotCount) - 1 : 1 << slot;
                }
                for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
                    if ((blockedTrays & (1 << slot)) != 0) Stroke(ActiveFormationTray(slot), WithAlpha(TrayCueInk, alpha), 9);
            }
            else
                foreach (int cell in puzzle.Definition.ExitCells) Stroke(CellRect(cell), WithAlpha(BlockedAmber, alpha * .85f), 8);
        }
    }
}
