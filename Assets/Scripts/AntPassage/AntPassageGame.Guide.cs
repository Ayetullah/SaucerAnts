using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const string GuideSeenKey = "AntPassage.GuideSeen.v1";
        private static readonly Rect PauseClose = new(302, 247, 44, 44),
            PauseRestart = new(48, 368, 294, 46), PauseMenu = new(48, 426, 294, 46),
            RestartConfirmClose = new(302, 270, 44, 44), RestartConfirmPrimary = new(46, 409, 298, 50);
        private enum BoardGuideStep { Send, Deliver, Eat, Home }
        private bool guideSeen, restartConfirmationOpen;
        private float restartConfirmationTime, guideStepAt, guideCompletedAt;
        private BoardGuideStep guideStep;
        private DispatchMotion guideFlight;
        private GrainWalk guideWalk;
        private bool GuideLevelActive => playSession && view == GameView.Play && puzzle.Level == 0;
        private float BoardGuideOpacity => !GuideLevelActive || !CanUseBoard ? 0 : guideSeen
            ? 1 - Ease((animationTime - guideCompletedAt) / .24f) : Ease((animationTime - guideStepAt) / .18f);

        private void ResetBoardGuide()
        {
            guideStep = BoardGuideStep.Send;
            guideStepAt = BoardEntryFade;
            guideCompletedAt = float.NegativeInfinity;
            guideFlight = null;
            guideWalk = null;
        }

        private void BeginBoardGuideDispatch(DispatchMotion dispatch)
        {
            if (!GuideLevelActive || guideSeen || guideStep != BoardGuideStep.Send) return;
            guideFlight = dispatch;
            SetBoardGuideStep(BoardGuideStep.Deliver);
        }

        private void SetBoardGuideStep(BoardGuideStep step)
        {
            guideStep = step;
            guideStepAt = animationTime;
        }

        private void AdvanceBoardGuide()
        {
            if (!GuideLevelActive || guideSeen) return;
            if (guideStep == BoardGuideStep.Deliver)
            {
                foreach (GrainWalk walk in walks)
                {
                    if (walk.Ant.Color != guideFlight.Color || walk.Ant.Slot != guideFlight.Slot) continue;
                    guideWalk = walk;
                    break;
                }
                if (guideWalk != null) SetBoardGuideStep(BoardGuideStep.Eat);
                else if (!flights.Contains(guideFlight))
                {
                    guideFlight = null;
                    SetBoardGuideStep(BoardGuideStep.Send);
                }
            }
            if (guideStep == BoardGuideStep.Send && walks.Count > 0)
            {
                guideWalk = walks[0];
                SetBoardGuideStep(BoardGuideStep.Eat);
            }
            if (guideStep == BoardGuideStep.Eat && animationTime >= guideWalk.ReturnAt)
                SetBoardGuideStep(BoardGuideStep.Home);
            if (guideStep != BoardGuideStep.Home || animationTime < guideWalk.FinishedAt) return;

            guideSeen = true;
            guideCompletedAt = animationTime;
            guideFlight = null;
            guideWalk = null;
            PlayerPrefs.SetInt(GuideSeenKey, 1);
            PlayerPrefs.Save();
        }

        private int BoardGuideHint(out ulong grains, out float strength)
        {
            grains = 0;
            strength = 0;
            if (guideSeen || guideStep != BoardGuideStep.Send || pointerHeld || BoardGuideOpacity <= 0) return -1;

            EnsureFigure(puzzle.Level);
            int fallback = -1;
            for (int exit = 0; exit < ExitCount; exit++)
            {
                if (!puzzle.CanSend(exit)) continue;
                if (fallback < 0) fallback = exit;
                grains = animalLayers[puzzle.Level].PreviewContacts(puzzle.RemainingGrains, exit, reservedGrains, 0, 1);
                if (grains == 0) continue;
                fallback = exit;
                break;
            }
            float pulse = Mathf.Sin(Mathf.Repeat((animationTime - guideStepAt) / 1.45f, 1) * Mathf.PI);
            strength = BoardGuideOpacity * (.52f + .48f * pulse);
            return fallback;
        }

        private void DrawBoardGuide(int suggestedExit)
        {
            float alpha = BoardGuideOpacity;
            if (alpha <= 0) return;
            string instruction = guideStep switch
            {
                BoardGuideStep.Deliver => "The UFO drops ants in a bay",
                BoardGuideStep.Eat => "Ants eat matching outer tiles",
                BoardGuideStep.Home => "Ants head home through the hole",
                _ => puzzle.Moves == 0 ? "Tap a glowing exit" : "Try another glowing exit"
            };
            Rect strip = new(125 + (1 - alpha) * 5, ArenaTop + 6, 242, 24);
            Box(strip, WithAlpha(Hex(0xFFF3D9), .97f * alpha), WithAlpha(Hex(0xDAC292), alpha), 12);
            Label(strip, instruction, WithAlpha(Navy, alpha), 13, true, TextAnchor.MiddleCenter);

            float age = animationTime - guideStepAt;
            float beat = Mathf.Repeat(age / 1.45f, 1);
            switch (guideStep)
            {
                case BoardGuideStep.Send when suggestedExit >= 0:
                    DrawGuideTap(exitArtRects[suggestedExit], beat, alpha);
                    break;
                case BoardGuideStep.Deliver when guideFlight.ShipVisible:
                    Rect tray = ActiveFormationTray(guideFlight.Slot);
                    Stroke(tray, WithAlpha(Hex(0xBD7D32), alpha * (.55f + .3f * Mathf.Sin(beat * Mathf.PI))), FormationTrayRadius);
                    break;
                case BoardGuideStep.Eat when animationTime < guideWalk.Bites[0].HitAt:
                    DrawGuideRipple(Centered(guideWalk.Bites[0].Target, 12, 12), beat, alpha * .76f);
                    break;
                case BoardGuideStep.Home:
                    DrawGuideRipple(CollectionHoleFrame, beat, alpha);
                    break;
            }
        }

        private static void DrawGuideTap(Rect exit, float beat, float alpha)
        {
            float press = Mathf.Sin(beat * Mathf.PI);
            Vector2 tip = new(exit.center.x, exit.yMin - 4 - 8 * (1 - press));
            Vector2 left = tip + new Vector2(-6, -5), right = tip + new Vector2(6, -5);
            DrawLine(left, tip, WithAlpha(Navy, alpha), 4);
            DrawLine(tip, right, WithAlpha(Navy, alpha), 4);
            DrawLine(left, tip, WithAlpha(Hex(0xFFE7AC), alpha), 2.1f);
            DrawLine(tip, right, WithAlpha(Hex(0xFFE7AC), alpha), 2.1f);
            DrawGuideRipple(exit, Mathf.Repeat(beat + .53f, 1), alpha);
        }

        private static void DrawGuideRipple(Rect target, float beat, float alpha)
        {
            float spread = Ease(beat) * 12;
            float width = target.width + spread;
            float height = target.height * .8f + spread * .8f;
            Stroke(Centered(target.center, width, height), WithAlpha(Hex(0xBE7D2B), alpha * (1 - beat) * .9f), height * .5f);
        }

        private void DrawPause()
        {
            DrawHeader(showSettings: false);
            DrawGame();
            if (restartConfirmationOpen) return;
            float alpha = Ease((viewTime + .045f) / .18f);
            DrawVeil(MenuNight, .62f * alpha);
            Rect card = new(24, 230, 342, 267);
            RaisedPanel(card, WithAlpha(MenuNight, .98f * alpha), WithAlpha(Hex(0x7F8E72), alpha),
                WithAlpha(Hex(0x061B21), alpha), 24);
            Label(new Rect(45, 264, 197, 46), "Paused", WithAlpha(WarmGold, alpha), 33, true);
            Label(new Rect(46, 319, 298, 26), $"Level {puzzle.Level + 1} · {AntPassageLevels.AnimalName(puzzle.Level)}",
                WithAlpha(Panel, alpha), 16);
            DrawCloseButton(PauseClose, alpha);
            DrawOutcomeButton(PauseRestart, "Restart level", false, alpha);
            DrawOutcomeButton(PauseMenu, "Main menu", false, alpha);
        }

        private void OpenRestartConfirmation()
        {
            restartConfirmationOpen = true;
            restartConfirmationTime = 0;
            touchPresses.Clear();
            EndPress();
        }

        private void CloseRestartConfirmation()
        {
            restartConfirmationOpen = false;
            touchPresses.Clear();
            EndPress();
        }

        private void ConfirmRestart()
        {
            if (CostsLife && puzzle.Moves > 0 && !SpendAttemptLife()) return;
            RestartLevel();
            PlayBoardTone(BoardTone.Send);
        }

        private void DrawRestartConfirmation()
        {
            float alpha = Ease((restartConfirmationTime + .035f) / .18f);
            DrawVeil(MenuNight, .59f * alpha);
            Rect card = new(24, 251, 342, 231);
            RaisedPanel(card, WithAlpha(MenuNight, alpha), WithAlpha(Hex(0x7F8E72), alpha),
                WithAlpha(Hex(0x061B21), alpha), 24);
            Label(new Rect(46, 270, 240, 44), "Restart level?", WithAlpha(WarmGold, alpha), 28, true);
            bool costsLife = CostsLife && puzzle.Moves > 0;
            string detail = costsLife ? "Restarting costs one life. Your current attempt will end."
                : "Current progress in this level will be lost.";
            Label(new Rect(46, 335, 298, 50), detail,
                WithAlpha(Panel, alpha), 16, false, TextAnchor.UpperLeft, true);
            DrawCloseButton(RestartConfirmClose, alpha);
            DrawOutcomeButton(RestartConfirmPrimary, costsLife ? "Restart level · −1 life" : "Restart level", true, alpha);
        }

    }
}
