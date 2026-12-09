using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const string GuideSeenKey = "AntPassage.GuideSeen.v1";
        private static readonly Rect PauseClose = new(302, 247, 44, 44),
            PauseRestart = new(48, 368, 294, 46), PauseMenu = new(48, 426, 294, 46),
            RestartConfirmClose = new(302, 270, 44, 44), RestartConfirmPrimary = new(46, 409, 298, 50),
            GuideContinue = new(24, 675, 342, 56);
        private bool guideSeen, restartConfirmationOpen;
        private float restartConfirmationTime;
        private int guideLevel;
        private float GuideButtonOpacity => Ease((viewTime - .82f) / .18f);
        private bool GuideReady => GuideButtonOpacity >= .78f;

        private void FinishGuide()
        {
            guideSeen = true;
            PlayerPrefs.SetInt(GuideSeenKey, 1);
            PlayerPrefs.Save();
            OpenLevel(guideLevel);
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

        private void DrawGuide()
        {
            Label(new Rect(24, 101, 342, 57), "How to play", Navy, 38, true);
            Rect story = new(24, 174, 342, 123);
            RaisedPanel(story, MenuNight, Hex(0x657D72), Hex(0xCAB99B), 17);
            Label(new Rect(40, 186, 310, 27), "The way home", WarmGold, 20, true);
            Label(new Rect(40, 222, 304, 60), "With the saucer's help, guide the ants across the garden and back to their nest.",
                Panel, 16, false, TextAnchor.UpperLeft, true);

            DrawGuideStep(320, "Send a group", "Tap a colored hole. Ants that can reach it jump in.", 0);
            DrawGuideStep(429, "Make room", "New colors use the first empty bay. Each bay holds up to 25 ants of one color.", 1);
            DrawGuideStep(538, "Clear the picture", "Ants carry matching tiles into the center hole. Clear outer tiles to reach the inner layers.", 2);
            if (GuideButtonOpacity > 0) DrawOutcomeButton(GuideContinue, "Start playing", true, GuideButtonOpacity);
        }

        private void DrawGuideStep(float top, string title, string detail, int illustration)
        {
            float elapsed = viewTime - illustration * .21f - .10f;
            if (elapsed <= 0) return;
            float reveal = Ease(elapsed / .30f);
            top += 13 * (1 - reveal);
            RaisedPanel(new Rect(24, top, 342, 96), WithAlpha(Panel, reveal), WithAlpha(Line, reveal),
                WithAlpha(Hex(0xDED0B9), reveal), 14);
            Vector2 icon = new(59, top + 48);
            PanelRect(Centered(icon, 46, 53), WithAlpha(Frost, reveal), 11);
            if (illustration == 0)
            {
                Texture(Centered(icon + new Vector2(0, 8), 25, 25), exits['P'], reveal);
                float jump = Mathf.Repeat(elapsed / 1.5f, 1);
                DrawAnt(icon + new Vector2(0, Mathf.Lerp(-16, 8, jump) - 6 * Mathf.Sin(jump * Mathf.PI)),
                    'P', Mathf.Lerp(15, 5, jump), 180, reveal * (1 - Ease((jump - .72f) / .28f)));
            }
            else if (illustration == 1)
            {
                DrawShip(icon - new Vector2(0, 10), 'M', reveal, .60f, .62f, elapsed, 0);
                float drop = Mathf.Repeat(elapsed / 1.6f, 1);
                DrawAnt(icon + new Vector2(0, Mathf.Lerp(-5, 17, Ease(drop))), 'M', 11, 0,
                    reveal * Ease(drop / .15f) * (1 - Ease((drop - .75f) / .25f)));
            }
            else
                DrawAnimalPreview(0, icon, 40, reveal);
            Label(new Rect(93, top + 10, 259, 25), title, WithAlpha(Navy, reveal), 18, true);
            Label(new Rect(93, top + 38, 252, 54), detail, WithAlpha(Muted, reveal), 14, false, TextAnchor.UpperLeft, true);
        }
    }
}
