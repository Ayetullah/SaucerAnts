using System.Globalization;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private enum GameView { Splash, Menu, Levels, Transition, Play, Pause, Finale }

        private const string GameTitle = "Ant Passage";
        private const string LegacyProgressKey = "KarincaGecidi.CompletedLevels";
        private const string PreviousProgressKey = "AntPassage.CompletedLevels.v2";
        private const string PreviousCampaignProgressKey = "AntPassage.CampaignProgress.v3";
        private const string ProgressKey = "AntPassage.CampaignProgress.v4";
        private const string LastAttemptKey = "AntPassage.LastAttemptSpecimen.v1";
        private const string LevelRevealsKey = "AntPassage.LevelReveals.v1";
        private const int LevelsPerPage = 5;
        private const int PracticeLevelCount = 3;
        private const float LevelRowSlide = 9, LevelPressDuration = .10f;
        private const float TransitionDuration = 1.90f, BoardEntryFade = .22f;
        private const float WinBeatDuration = .36f, ResultRevealTime = .28f;
        private const float FinaleNestEnd = 1.76f, FinaleControlsAt = 1.90f;
        private const int CoinsPerLevel = 10, CoinFlightCount = 5;
        private const float CoinFlightInterval = .065f, CoinTravelTime = .48f;
        private const float CoinFlightDuration = CoinTravelTime + (CoinFlightCount - 1) * CoinFlightInterval + .13f;
        private static readonly Color Navy = Hex(0x193C42), Frost = Hex(0xE5EADC);
        private static readonly Vector2 CoinRewardCenter = new(195, 453);
        private static readonly Rect PlayButton = new(24, 658, 342, 57),
            LevelsButton = new(24, 728, 342, 50),
            BackButton = new(24, 27, 116, 42),
            LevelsLivesButton = new(269, 26, 59, 44),
            PreviousPageButton = new(24, 732, 120, 43), NextPageButton = new(246, 732, 120, 43),
            ResultPrimary = new(46, 468, 298, 53), ResultClose = new(302, 242, 44, 44),
            ResultContinue = new(46, 461, 298, 53), ResultRetry = new(46, 528, 298, 48),
            FinalePrimary = new(45, 702, 300, 49), FinaleClose = new(302, 593, 44, 44);
        private GameView view;
        private float viewTime, resultTime, pageRevealedAt, levelSelectionAt;
        private float coinFlightElapsed = -1;
        private Color menuFadeColor, transitionFadeColor, playFadeColor;
        private ulong completedLevels, previouslyUnlockedLevels, archivedCompletions;
        private ulong pendingLevelCompletions, pendingLevelUnlocks, pageLevelCompletions, pageLevelUnlocks;
        private int pendingCoinReward;
        private int focusedLevel, levelPage, selectedLevel = -1;
        private int relaunchLevel = -1;
        private bool resumeMatch, retrySweep, pauseReturnFade;

        private bool CanUseBoard => !PopupVisible && !restartConfirmationOpen && view == GameView.Play &&
                                    puzzle.Result == Outcome.Playing &&
                                    viewTime >= BoardEntryFade;
        private bool CampaignComplete => completedLevels == LevelProgressMask;
        private bool WonLevel => puzzle.Result == Outcome.Won;
        private bool FinalLevelWon => WonLevel && CampaignComplete && (pendingCoinReward > 0 || puzzle.Level + 1 == LevelCount);
        private bool CoinFlightActive => coinFlightElapsed >= 0;
        private int EarnedCoins => (CountCompletedLevels() + CountLevelBits(archivedCompletions)) * CoinsPerLevel;
        private int CoinBalance => Mathf.Max(0, EarnedCoins - spentCoins);
        private int VisibleCoinBalance => CoinBalance - pendingCoinReward +
            pendingCoinReward * CoinsArrived(coinFlightElapsed) / CoinFlightCount;
        private float ResultIntro => WonLevel ? WinBeatDuration : 0;
        private bool ResultButtonsReady => !FinalLevelWon && !CoinFlightActive && resultTime >= ResultIntro + ResultRevealTime;
        private bool ResultCanClose => !WonLevel && ResultButtonsReady;
        private bool HasContinueOffer => !WonLevel && puzzle.CanOpenExtraBay;
        private int ExtraBayCoinShortfall => Mathf.Max(0, ContinuePrice - CoinBalance);
        private bool CostsLife => puzzle.Level >= PracticeLevelCount;

        private void InitializeInterface()
        {
            previouslyUnlockedLevels = 0;
            archivedCompletions = 0;
            completedLevels = playSession ? ReadCompletedLevels() : 0;
            LoadEconomy();
            ReadLevelReveals();
            guideSeen = completedLevels != 0 || (playSession && PlayerPrefs.GetInt(GuideSeenKey) != 0);
            soundOff = !playSession || PlayerPrefs.GetInt(SoundOffKey, 1) == 1;
            musicOff = !playSession || PlayerPrefs.GetInt(MusicOffKey, 1) == 1;
            hapticsOff = playSession && PlayerPrefs.GetInt(HapticsOffKey) == 1;
            int specimen = playSession ? PlayerPrefs.GetInt(LastAttemptKey, -1) : -1;
            int level = AntPassageLevels.LevelForSpecimen(specimen);
            relaunchLevel = level >= 0 && IsUnlocked(level) ? level : -1;
            resumeMatch = false;
            StartLevel(Mathf.Max(0, relaunchLevel));
            ChangeView(playSession ? GameView.Splash : GameView.Play);
            if (!playSession) viewTime = BoardEntryFade;
        }

        private void ChangeView(GameView next)
        {
            if (next == GameView.Menu) menuFadeColor = view == GameView.Splash ? MenuNight : Page;
            if (next == GameView.Transition) transitionFadeColor = view == GameView.Menu ? MenuNight : Page;
            if (next == GameView.Play) playFadeColor = view == GameView.Menu ? MenuNight : Page;
            if (view == GameView.Splash && next != GameView.Splash) ReleaseSplashAnimation();
            if (view == GameView.Menu && next != GameView.Menu) ReleaseMenuAnimation();
            bool finishedChapter = view == GameView.Transition && next == GameView.Play;
            if (view == GameView.Transition || view == GameView.Finale) ReleaseCinematicFrame(ref chapterFrame);
            view = next;
            settingsOpen = false;
            livesOpen = false;
            closingPopup = Popup.None;
            popupProgress = 0;
            restartConfirmationOpen = false;
            viewTime = finishedChapter ? BoardEntryFade : 0;
            resultTime = 0;
            pendingCoinReward = 0;
            coinFlightElapsed = -1;
            selectedLevel = -1;
            retrySweep = false;
            pauseReturnFade = false;
            touchPresses.Clear();
            EndPress();
            if (next == GameView.Levels)
            {
                focusedLevel = completedLevels == LevelProgressMask ? puzzle.Level : NextUnfinishedLevel();
                levelPage = focusedLevel / LevelsPerPage;
                RevealLevelPage();
            }
            else if (next == GameView.Menu && playSession) UpdateMenuAnimation(0);
        }

        private static ulong LevelProgressMask => (1UL << LevelCount) - 1;

        private ulong ReadCompletedLevels()
        {
            if (TryReadCampaignProgress(ProgressKey, out ulong completed, out ulong unlocked))
            {
                // These two active levels followed archived boards in the previous order.
                if ((completed & (1UL << 41)) != 0) unlocked |= 1UL << 12;
                if ((completed & (1UL << 42)) != 0) unlocked |= 1UL << 18;
                return ApplySavedProgress(completed, unlocked);
            }
            if (TryReadCampaignProgress(PreviousCampaignProgressKey, out completed, out unlocked))
            {
                unlocked |= AntPassageLevels.PreviouslyOpenSpecimens(completed);
                return ApplySavedProgress(completed, unlocked);
            }

            if (!ulong.TryParse(PlayerPrefs.GetString(PreviousProgressKey), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out ulong oldOrder))
                oldOrder = (ulong)(PlayerPrefs.GetInt(LegacyProgressKey) & 7);

            // Earlier saves used the specimen IDs in order. Keep their already-accessible boards.
            return ApplySavedProgress(oldOrder, (oldOrder << 1) & ~oldOrder);
        }

        private ulong ApplySavedProgress(ulong completed, ulong unlocked)
        {
            archivedCompletions = completed & AntPassageLevels.ArchivedSpecimenMask;
            previouslyUnlockedLevels = AntPassageLevels.ToCampaignMask(unlocked);
            return AntPassageLevels.ToCampaignMask(completed);
        }

        private static bool TryReadCampaignProgress(string key, out ulong completed, out ulong unlocked)
        {
            completed = unlocked = 0;
            string[] fields = PlayerPrefs.GetString(key).Split('|');
            return fields.Length == 2 && ulong.TryParse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out completed) &&
                ulong.TryParse(fields[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out unlocked);
        }

        private void ReadLevelReveals()
        {
            pendingLevelCompletions = pendingLevelUnlocks = 0;
            if (!playSession) return;
            string[] fields = PlayerPrefs.GetString(LevelRevealsKey).Split('|');
            if (fields.Length != 2) return;
            if (ulong.TryParse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong completions))
                pendingLevelCompletions = AntPassageLevels.ToCampaignMask(completions) & completedLevels;
            if (ulong.TryParse(fields[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong unlocks))
                pendingLevelUnlocks = AntPassageLevels.ToCampaignMask(unlocks) & ((completedLevels << 1) | previouslyUnlockedLevels) & ~completedLevels;
        }

        private void SaveLevelReveals()
        {
            if (!playSession) return;
            PlayerPrefs.SetString(LevelRevealsKey, string.Format(CultureInfo.InvariantCulture, "{0:X}|{1:X}",
                AntPassageLevels.ToSpecimenMask(pendingLevelCompletions), AntPassageLevels.ToSpecimenMask(pendingLevelUnlocks)));
            PlayerPrefs.Save();
        }

        private bool IsCompleted(int level) => (completedLevels & (1UL << level)) != 0;

        private bool IsUnlocked(int level) => level == 0 || IsCompleted(level) || IsCompleted(level - 1) ||
            (previouslyUnlockedLevels & (1UL << level)) != 0;

        private int CountCompletedLevels() => CountLevelBits(completedLevels);

        private static int CountLevelBits(ulong levels)
        {
            int count = 0;
            for (ulong remaining = levels; remaining != 0; remaining &= remaining - 1) count++;
            return count;
        }

        private static int CoinsArrived(float elapsed) => elapsed < CoinTravelTime ? 0 :
            Mathf.Min(CoinFlightCount, 1 + Mathf.FloorToInt((elapsed - CoinTravelTime) / CoinFlightInterval));

        private int NextUnfinishedLevel()
        {
            for (int level = 0; level < LevelCount; level++)
                if (!IsCompleted(level)) return level;
            return 0;
        }

        private void OpenLevel(int level)
        {
            if (!IsUnlocked(level)) return;
            if (resumeMatch && level == puzzle.Level)
            {
                PlayFromMenu();
                return;
            }
            if (level >= PracticeLevelCount && Lives == 0)
            {
                if (view == GameView.Play && WonLevel)
                {
                    resumeMatch = false;
                    ChangeView(GameView.Levels);
                }
                OpenLives();
                return;
            }
            StartLevel(level);
            if (playSession && PlayerPrefs.GetInt(LastAttemptKey, -1) != puzzle.Definition.Specimen)
            {
                PlayerPrefs.SetInt(LastAttemptKey, puzzle.Definition.Specimen);
                PlayerPrefs.Save();
            }
            relaunchLevel = -1;
            resumeMatch = false;
            ChangeView(GameView.Transition);
        }

        private void PlayFromMenu()
        {
            if (!resumeMatch)
            {
                if (relaunchLevel >= 0) OpenLevel(relaunchLevel);
                else if (CampaignComplete) ChangeView(GameView.Levels);
                else OpenLevel(NextUnfinishedLevel());
                return;
            }

            EnsureFigure(puzzle.Level);
            resumeMatch = false;
            ChangeView(GameView.Play);
        }

        private void ReturnToMenu()
        {
            resumeMatch = true;
            ChangeView(GameView.Menu);
        }

        private void ResumeFromPause()
        {
            ChangeView(GameView.Play);
            viewTime = BoardEntryFade;
            pauseReturnFade = true;
        }

        private void RestartLevel()
        {
            StartLevel(puzzle.Level);
            ChangeView(GameView.Play);
            retrySweep = true;
        }

        private void AdvanceInterface(float delta)
        {
            RefreshLives();
            UpdateMusic(delta);
            if (restartConfirmationOpen)
            {
                restartConfirmationTime += delta;
                return;
            }
            bool freezeBoard = PopupVisible && view == GameView.Play;
            AdvancePopup(delta);
            if (freezeBoard) return;
            viewTime += delta;
            if (view == GameView.Menu)
            {
                UpdateMenuAnimation(viewTime);
                return;
            }
            if (view == GameView.Splash)
            {
                if (viewTime >= 1.32f && viewTime - delta < 1.32f) PlayBoardTone(BoardTone.Arrival);
                if (viewTime >= SplashDuration) ChangeView(GameView.Menu);
                else UpdateSplashAnimation();
                return;
            }
            if (view == GameView.Levels)
            {
                AdvanceLevelSelection();
                return;
            }
            if (view == GameView.Transition)
            {
                if (viewTime >= TransitionDuration) ChangeView(GameView.Play);
                else UpdateChapterAnimation(viewTime);
                return;
            }
            if (view == GameView.Finale)
            {
                UpdateChapterAnimation(Mathf.Min(viewTime, FinaleNestEnd));
                return;
            }
            if (view != GameView.Play) return;
            if (puzzle.Result == Outcome.Playing)
            {
                UpdateAnimations(delta);
                AdvanceBoardGuide();
            }
            AdvanceExitCovers(delta);
            if (puzzle.Result == Outcome.Playing) return;
            if (resultTime == 0)
            {
                PlayBoardTone(WonLevel ? BoardTone.Clear : BoardTone.Stuck);
                touchPresses.Clear();
                EndPress();
                bool clearedAttempt = WonLevel && ClearLastAttempt();
                if (puzzle.Result == Outcome.Won && !IsCompleted(puzzle.Level))
                {
                    ulong level = 1UL << puzzle.Level;
                    if (puzzle.Level + 1 < LevelCount && !IsUnlocked(puzzle.Level + 1)) pendingLevelUnlocks |= level << 1;
                    pendingLevelUnlocks &= ~level;
                    pendingLevelCompletions |= level;
                    completedLevels |= level;
                    pendingCoinReward = CoinsPerLevel;
                    PlayerPrefs.SetString(ProgressKey, string.Format(CultureInfo.InvariantCulture, "{0:X}|{1:X}",
                        AntPassageLevels.ToSpecimenMask(completedLevels) | archivedCompletions,
                        AntPassageLevels.ToSpecimenMask(previouslyUnlockedLevels)));
                    SaveLevelReveals();
                }
                else if (!WonLevel && CostsLife) MarkFailedAttempt();
                else if (clearedAttempt) PlayerPrefs.Save();
            }
            resultTime += delta;
            if (CoinFlightActive)
            {
                bool firstLanding = coinFlightElapsed < CoinTravelTime && coinFlightElapsed + delta >= CoinTravelTime;
                coinFlightElapsed += delta;
                if (firstLanding) PlayCoinLandingTick();
                if (coinFlightElapsed >= CoinFlightDuration) ContinueAfterWin();
            }
            else if (FinalLevelWon)
            {
                if (pendingCoinReward == 0 && resultTime >= WinBeatDuration) ContinueAfterWin();
                else if (pendingCoinReward > 0 && resultTime >= WinBeatDuration + ResultRevealTime + .22f)
                    BeginCoinFlight();
            }
        }

        private static bool Hit(Rect rect, Vector2 first, Vector2 last) => rect.Contains(first) && rect.Contains(last);

        private bool ActivateInterface(Vector2 first, Vector2 last)
        {
            if (closingPopup != Popup.None) return true;
            if (ActivateLives(first, last)) return true;
            if (restartConfirmationOpen)
            {
                if (Hit(RestartConfirmClose, first, last)) CloseRestartConfirmation();
                else if (Hit(RestartConfirmPrimary, first, last)) ConfirmRestart();
                return true;
            }
            if (settingsOpen)
            {
                if (Hit(SettingsClose, first, last)) CloseSettings();
                else if (Hit(MusicToggle, first, last)) ToggleMusic();
                else if (Hit(SoundToggle, first, last)) ToggleBoardSound();
                else if (Hit(HapticsToggle, first, last)) ToggleHaptics();
                else if (view == GameView.Play && Hit(SettingsMenu, first, last)) ReturnToMenu();
                return true;
            }
            switch (view)
            {
                case GameView.Splash:
                    return true;
                case GameView.Menu:
                    if (MenuHeaderHit(MenuLivesButton, first, last)) OpenLives();
                    else if (HomeButtonHit(PlayButton, first, last)) PlayFromMenu();
                    else if (HomeButtonHit(LevelsButton, first, last)) ChangeView(GameView.Levels);
                    else if (MenuHeaderHit(SettingsButton, first, last)) OpenSettings();
                    return true;
                case GameView.Levels:
                    if (selectedLevel >= 0) return true;
                    if (Hit(LevelsLivesButton, first, last)) OpenLives();
                    else if (Hit(BackButton, first, last)) ChangeView(GameView.Menu);
                    else if (Hit(PreviousPageButton, first, last)) ChangeLevelPage(-1);
                    else if (Hit(NextPageButton, first, last)) ChangeLevelPage(1);
                    else
                        for (int level = PageStart; level < PageEnd; level++)
                            if (IsUnlocked(level) && Hit(LevelRowHitArea(level), first, last))
                            {
                                SelectLevel(level);
                                break;
                            }
                    return true;
                case GameView.Transition:
                    return true;
                case GameView.Pause:
                    if (Hit(PauseClose, first, last)) ResumeFromPause();
                    else if (Hit(PauseRestart, first, last)) OpenRestartConfirmation();
                    else if (Hit(PauseMenu, first, last)) ReturnToMenu();
                    return true;
                case GameView.Finale:
                    if (viewTime >= FinaleControlsAt)
                    {
                        if (Hit(FinalePrimary, first, last)) ChangeView(GameView.Levels);
                        else if (Hit(FinaleClose, first, last)) ChangeView(GameView.Menu);
                    }
                    return true;
            }

            if (CanUseBoard)
            {
                if (!Hit(LivesButton, first, last)) return false;
                OpenLives();
                return true;
            }
            if (puzzle.Result != Outcome.Playing && ResultButtonsReady)
            {
                if (HasContinueOffer && ExtraBayCoinShortfall == 0 && Hit(ResultContinue, first, last)) ContinueWithExtraBay();
                else if (Hit(HasContinueOffer ? ResultRetry : ResultPrimary, first, last)) AcceptResult();
                else if (ResultCanClose && Hit(ResultClose, first, last)) EndFailedAttempt(false);
            }
            return true;
        }

        private bool HandleInterfaceKeys()
        {
            if (closingPopup != Popup.None) return true;
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
            bool back = Input.GetKeyDown(KeyCode.Escape);
            if (livesOpen)
            {
                if (back) CloseLives();
                return true;
            }
            if (restartConfirmationOpen)
            {
                if (back) CloseRestartConfirmation();
                else if (confirm) ConfirmRestart();
                return true;
            }
            if (settingsOpen)
            {
                if (back) CloseSettings();
                return true;
            }
            switch (view)
            {
                case GameView.Splash:
                    return true;
                case GameView.Menu:
                    if (confirm && HomeButtonReady(PlayButton)) PlayFromMenu();
                    else if (Input.GetKeyDown(KeyCode.Tab) && HomeButtonReady(LevelsButton)) ChangeView(GameView.Levels);
                    else if (Input.GetKeyDown(KeyCode.M) && viewTime >= .46f) OpenSettings();
                    return true;
                case GameView.Levels:
                    if (selectedLevel >= 0) return true;
                    if (back) ChangeView(GameView.Menu);
                    else if (confirm) SelectLevel(focusedLevel);
                    else if (Input.GetKeyDown(KeyCode.LeftArrow)) ChangeLevelPage(-1);
                    else if (Input.GetKeyDown(KeyCode.RightArrow)) ChangeLevelPage(1);
                    else if (Input.GetKeyDown(KeyCode.UpArrow)) MoveLevelFocus(-1);
                    else if (Input.GetKeyDown(KeyCode.DownArrow)) MoveLevelFocus(1);
                    return true;
                case GameView.Transition:
                    return true;
                case GameView.Pause:
                    if (confirm || back) ResumeFromPause();
                    return true;
                case GameView.Finale:
                    if (viewTime >= FinaleControlsAt)
                    {
                        if (confirm) ChangeView(GameView.Levels);
                        else if (back) ChangeView(GameView.Menu);
                    }
                    return true;
            }

            if (puzzle.Result != Outcome.Playing)
            {
                if (ResultButtonsReady)
                {
                    if (confirm) AcceptResult();
                    else if (back && ResultCanClose) EndFailedAttempt(false);
                }
                return true;
            }
            if (!CanUseBoard) return true;
            if (back)
            {
                ChangeView(GameView.Pause);
                return true;
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                OpenRestartConfirmation();
                return true;
            }
            return false;
        }

        private void AcceptResult()
        {
            if (!WonLevel) EndFailedAttempt(true);
            else if (pendingCoinReward > 0) BeginCoinFlight();
            else ContinueAfterWin();
        }

        private void EndFailedAttempt(bool retry)
        {
            if (!retry && ClearLastAttempt()) PlayerPrefs.Save();
            if (CostsLife && !SpendAttemptLife()) return;
            if (retry) RestartLevel();
            else ChangeView(GameView.Levels);
        }

        private bool ClearLastAttempt()
        {
            if (!playSession || !PlayerPrefs.HasKey(LastAttemptKey)) return false;
            PlayerPrefs.DeleteKey(LastAttemptKey);
            return true;
        }

        private bool SpendAttemptLife()
        {
            if (TryLoseLife() && Lives > 0) return true;
            resumeMatch = false;
            ChangeView(GameView.Levels);
            OpenLives();
            return false;
        }

        private void ContinueWithExtraBay()
        {
            if (!HasContinueOffer || !TryBuyExtraBay()) return;
            resultTime = 0;
            touchPresses.Clear();
            EndPress();
            PlayBoardTone(BoardTone.Send);
        }

        private void BeginCoinFlight()
        {
            coinFlightElapsed = 0;
            touchPresses.Clear();
            EndPress();
        }

        private void ContinueAfterWin()
        {
            if (FinalLevelWon) ChangeView(GameView.Finale);
            else if (!CampaignComplete && (puzzle.Level + 1 == LevelCount || IsCompleted(puzzle.Level + 1)))
                OpenLevel(NextUnfinishedLevel());
            else if (puzzle.Level + 1 < LevelCount) OpenLevel(puzzle.Level + 1);
            else ChangeView(GameView.Levels);
        }

        private void DrawInterface()
        {
            switch (view)
            {
                case GameView.Splash: DrawSplash(); break;
                case GameView.Menu: DrawMenu(); break;
                case GameView.Levels: DrawLevels(); break;
                case GameView.Transition: DrawTransition(); break;
                case GameView.Pause: DrawPause(); break;
                case GameView.Finale: DrawFinale(); break;
                default:
                    DrawHeader();
                    DrawGame();
                    if (puzzle.Result != Outcome.Playing) DrawResult();
                    else if (viewTime < BoardEntryFade)
                    {
                        if (retrySweep) DrawRetrySweep();
                        else DrawVeil(playFadeColor, 1 - Ease(viewTime / BoardEntryFade));
                    }
                    else if (pauseReturnFade && viewTime < BoardEntryFade + .16f)
                        DrawVeil(MenuNight, .32f * (1 - Ease((viewTime - BoardEntryFade) / .16f)));
                    break;
            }
            if (settingsOpen || closingPopup == Popup.Settings) DrawSettings();
            if (restartConfirmationOpen) DrawRestartConfirmation();
            if (livesOpen || closingPopup == Popup.Lives) DrawLives();
            if (CoinFlightActive) DrawCoinFlight();
        }

        private void DrawLevels()
        {
            DrawBackButton();
            DrawCoinCounter(new Rect(201, 31, 59, 34));
            DrawLivesCounter(LevelsLivesButton);
            Label(new Rect(24, 96, 342, 53), "Levels", Navy, 40, true);
            int complete = CountCompletedLevels();
            Label(new Rect(26, 153, 338, 26), $"{complete} of {LevelCount} levels complete", Muted, 15);
            DrawProgress(new Rect(26, 183, 338, 5), complete / (float)LevelCount);

            int nextLevel = CampaignComplete ? -1 : NextUnfinishedLevel();
            for (int level = PageStart; level < PageEnd; level++) DrawLevelCard(level, level == nextLevel);
            DrawPageButton(PreviousPageButton, "Previous", -1, levelPage > 0);
            DrawPageButton(NextPageButton, "Next", 1, levelPage + 1 < PageCount);
            Label(new Rect(144, 732, 102, 43), $"{levelPage + 1} / {PageCount}", Muted, 14, true, TextAnchor.MiddleCenter);
            if (!PopupVisible && viewTime < .22f) DrawVeil(Page, 1 - Ease(viewTime / .22f));
        }

        private void DrawLevelCard(int level, bool next)
        {
            float age = LevelCardAge(level);
            bool unlocked = IsUnlocked(level), completed = IsCompleted(level);
            ulong bit = 1UL << level;
            bool justUnlocked = (pageLevelUnlocks & bit) != 0;
            bool justCompleted = (pageLevelCompletions & bit) != 0;
            float color = !unlocked ? 0 : justUnlocked ? Ease((age - .10f) / .53f) : 1;
            float reveal = next ? Mathf.Clamp01((age - .10f) / .53f) : 1;
            float press = level == selectedLevel ? Ease((viewTime - levelSelectionAt) / LevelPressDuration) :
                unlocked && IsHolding(LevelRowHitArea(level)) ? .75f : 0;
            Rect row = LevelRowFrame(level);
            row.x += 3 * press;
            row.y += 2.8f * press;
            row.width -= 6 * press;

            Color face = Color.Lerp(Hex(0xEFECDD), next ? Hex(0xFAE8BC) : Panel, color);
            Color edge = Color.Lerp(Line, next || level == focusedLevel ? Hex(0xBB9354) : Line, color);
            Rect shadow = row;
            shadow.y += 3 * (1 - press);
            PanelRect(shadow, Hex(0xDBD1BB), 17);
            Box(row, Color.Lerp(face, WarmGold, .18f * press), edge, 17);
            if (next)
            {
                float glow = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - .11f) / .64f));
                if (glow > 0) Stroke(row, WithAlpha(Hex(0xC99347), glow * .85f), 17);
            }

            Rect thumb = new(row.x + 11, row.y + 8, 72, 74);
            PanelRect(thumb, Color.Lerp(Hex(0xE5E4D8), next ? Hex(0xF4DCAA) : Frost, color), 12);
            if (color < 1) DrawMutedAnimalPreview(level, thumb.center, 65, .65f * (1 - color));
            if (unlocked)
            {
                if (reveal < 1) DrawAnimalPreviewReveal(level, thumb.center, 65, reveal, Mathf.Lerp(.45f, 1, color));
                else DrawAnimalPreview(level, thumb.center, 65, color);
            }

            Label(new Rect(row.x + 100, row.y + 10, 180, 18), $"Level {level + 1}", Muted, 12, true);
            Label(new Rect(row.x + 100, row.y + 28, 181, 27), AntPassageLevels.FigureName(level), Navy, 22, true);
            Label(new Rect(row.x + 100, row.y + 60, 179, 20),
                completed ? "Completed" : unlocked ? "Available" : "Locked",
                completed ? Hex(0x34623D) : Muted, 13);

            Vector2 icon = new(row.xMax - 27, row.center.y);
            if (completed)
            {
                float check = justCompleted ? Ease((age - .13f) / .32f) : 1;
                float size = Mathf.Lerp(.56f, 1, check) + .14f * Mathf.Sin(Mathf.PI * check);
                PanelRect(Centered(icon, 26 * size, 26 * size), WithAlpha(Hex(0xE1EBDC), check), 13 * size);
                Color ink = WithAlpha(Hex(0x34623D), check);
                DrawLine(icon + new Vector2(-5, 0) * size, icon + new Vector2(-1, 4) * size, ink, 1.8f);
                DrawLine(icon + new Vector2(-1, 4) * size, icon + new Vector2(6, -4) * size, ink, 1.8f);
                return;
            }

            float arrow = Ease((color - .34f) / .50f);
            if (arrow < 1) DrawLevelLock(icon, Ease(color / .55f), 1 - arrow);
            if (arrow <= 0) return;
            if (next) PanelRect(Centered(icon, 30, 30), WithAlpha(Navy, arrow), 15);
            DrawArrow(icon, WithAlpha(next ? Panel : Navy, arrow));
        }

        private static void DrawLevelLock(Vector2 center, float open, float alpha)
        {
            Color ink = WithAlpha(Muted, alpha);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = RotateInDesignSpace(original, center + new Vector2(-5, 1), -32 * open);
            Stroke(Centered(center + new Vector2(0, -4), 10, 11), ink, 4);
            GUI.matrix = original;
            PanelRect(Centered(center + new Vector2(0, 2), 15, 11), ink, 3);
        }

        private static int PageCount => (LevelCount + LevelsPerPage - 1) / LevelsPerPage;
        private int PageStart => levelPage * LevelsPerPage;
        private int PageEnd => Mathf.Min(PageStart + LevelsPerPage, LevelCount);

        private static Rect LevelRow(int level) => new(24, 209 + level % LevelsPerPage * 101, 342, 90);

        private static Rect LevelRowHitArea(int level)
        {
            Rect row = LevelRow(level);
            row.height += LevelRowSlide;
            return row;
        }

        private float LevelCardAge(int level) => viewTime - pageRevealedAt - level % LevelsPerPage * .026f;

        private Rect LevelRowFrame(int level)
        {
            Rect row = LevelRow(level);
            float enter = Ease(LevelCardAge(level) / .29f);
            row.y += LevelRowSlide * (1 - enter);
            return row;
        }

        private void RevealLevelPage()
        {
            pageRevealedAt = viewTime;
            ulong mask = ((1UL << (PageEnd - PageStart)) - 1) << PageStart;
            pageLevelCompletions = pendingLevelCompletions & mask;
            pageLevelUnlocks = pendingLevelUnlocks & mask;
        }

        private void SelectLevel(int level)
        {
            if (!IsUnlocked(level)) return;
            selectedLevel = focusedLevel = level;
            levelSelectionAt = viewTime;
        }

        private void AdvanceLevelSelection()
        {
            // Give the staggered rows time to start their reveals before recording them as seen.
            if (viewTime - pageRevealedAt >= .27f &&
                ((pendingLevelCompletions & pageLevelCompletions) | (pendingLevelUnlocks & pageLevelUnlocks)) != 0)
            {
                pendingLevelCompletions &= ~pageLevelCompletions;
                pendingLevelUnlocks &= ~pageLevelUnlocks;
                SaveLevelReveals();
            }
            if (selectedLevel >= 0 && viewTime - levelSelectionAt >= LevelPressDuration)
            {
                int level = selectedLevel;
                selectedLevel = -1;
                OpenLevel(level);
            }
        }

        private void ChangeLevelPage(int step)
        {
            int nextPage = Mathf.Clamp(levelPage + step, 0, PageCount - 1);
            if (levelPage == nextPage) return;
            levelPage = nextPage;
            focusedLevel = PageStart;
            RevealLevelPage();
        }

        private void MoveLevelFocus(int step)
        {
            int level = Mathf.Clamp(focusedLevel + step, 0, LevelCount - 1);
            if (!IsUnlocked(level)) return;
            focusedLevel = level;
            int nextPage = focusedLevel / LevelsPerPage;
            if (levelPage == nextPage) return;
            levelPage = nextPage;
            RevealLevelPage();
        }

        private void DrawPageButton(Rect rect, string text, int direction, bool enabled)
        {
            Color ink = enabled ? Navy : Hex(0x7C8274);
            Box(rect, enabled && IsHolding(rect) ? Frost : Panel, Line, 11);
            Label(new Rect(rect.x + 30, rect.y, rect.width - 60, rect.height),
                text, ink, 13, true, TextAnchor.MiddleCenter);
            DrawArrow(new Vector2(direction < 0 ? rect.x + 19 : rect.xMax - 19, rect.center.y), ink, direction);
        }

        private void DrawResult()
        {
            bool won = WonLevel;
            if (won && resultTime < WinBeatDuration)
            {
                DrawLastGrainBeat();
                return;
            }

            float elapsed = resultTime - ResultIntro;
            float enter = Ease(elapsed / ResultRevealTime);
            float reveal = enter * (CoinFlightActive ? 1 - Ease(coinFlightElapsed / .18f) : 1);
            if (reveal <= 0) return;
            if (!won) DrawFailureCue();
            DrawVeil(MenuNight, reveal * .57f);

            float offset = Mathf.Lerp(21, 0, enter);
            bool extraBay = HasContinueOffer;
            int coinsNeeded = extraBay ? ExtraBayCoinShortfall : 0;
            Rect card = new(24, 226, 342, FinalLevelWon ? 261 : extraBay ? 372 : 328);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.Translate(new Vector3(0, offset, 0));
            Color badge = won ? Hex(0xF6D89C) : Hex(0xF4D7CE);
            Color glyph = won ? MenuNight : Hex(0x8D4341);
            RaisedPanel(card, WithAlpha(MenuNight, reveal), WithAlpha(Hex(0x6D7762), reveal),
                WithAlpha(Hex(0x101C20), reveal), 24);
            PanelRect(Centered(new Vector2(195, 302), 77, 77), WithAlpha(badge, reveal), 23);
            glyph = WithAlpha(glyph, reveal);
            if (won)
            {
                Vector2 check = new(195, 302);
                DrawLine(check + new Vector2(-16, 0), check + new Vector2(-5, 11), glyph, 5);
                DrawLine(check + new Vector2(-5, 11), check + new Vector2(17, -12), glyph, 5);
            }
            else
            {
                PanelRect(new Rect(192.5f, 283, 5, 22), glyph, 2.5f);
                PanelRect(Centered(new Vector2(195, 314), 5, 5), glyph, 2.5f);
            }
            bool overflow = puzzle.Result == Outcome.Overflow;
            string title = won ? "Level complete" : overflow ? "Out of space" : "No path available";
            Label(new Rect(36, 353, 318, 64), title, WithAlpha(Panel, reveal), 29, true, TextAnchor.MiddleCenter);
            string detail = won ? "Tiles cleared"
                : !overflow ? "The remaining ants can't reach a matching exit."
                : AllWaitingBaysOccupied() ? "All waiting bays are occupied." : "The matching waiting bay is full.";
            Rect detailRect = pendingCoinReward > 0 ? new Rect(47, 413, 296, 24) : new Rect(47, 417, 296, 32);
            Label(detailRect, detail, WithAlpha(Hex(0xD8E4DE), reveal),
                14, false, TextAnchor.MiddleCenter, true);
            if (pendingCoinReward > 0) DrawCoinReward(reveal);
            string retry = CostsLife ? "Try again · −1 life" : "Try again";
            if (extraBay)
            {
                if (coinsNeeded == 0)
                    DrawOutcomeButton(ResultContinue, $"Add a bay · {ContinuePrice} coins", true, reveal);
                else
                {
                    Box(ResultContinue, WithAlpha(Hex(0x1A3036), reveal), WithAlpha(Hex(0x44615E), reveal), 13);
                    string currency = coinsNeeded == 1 ? "coin" : "coins";
                    Label(ResultContinue, $"Add a bay · Need {coinsNeeded} more {currency}", WithAlpha(Hex(0xD8E4DE), reveal),
                        16, true, TextAnchor.MiddleCenter);
                }
                DrawOutcomeButton(ResultRetry, retry, false, reveal);
            }
            else if (!FinalLevelWon)
            {
                string primary = !won ? retry : CampaignComplete && puzzle.Level + 1 == LevelCount ? "View levels" : "Next level";
                DrawOutcomeButton(ResultPrimary, primary, true, reveal);
            }
            if (!won) DrawCloseButton(ResultClose, reveal);
            GUI.matrix = previous;

            if (won && !CoinFlightActive)
            {
                card.y += offset;
                DrawResultConfetti(elapsed, card);
            }
        }

        private void DrawLastGrainBeat()
        {
            float time = Mathf.Clamp01(resultTime / WinBeatDuration);
            float radius = Mathf.Lerp(15, 57, Ease(time));
            float fade = 1 - Ease(time);
            Stroke(Centered(CollectionHoleCenter, radius * 2, radius * 1.4f), WithAlpha(WarmGold, fade), radius);
            for (int i = 0; i < 11; i++)
            {
                float angle = i * 2.4f;
                Vector2 point = CollectionHoleCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .7f) *
                    radius * (.65f + (i % 4) * .13f);
                float size = 2 + i % 3;
                PanelRect(Centered(point, size, size), WithAlpha(Hex(0xD68E3D), fade), 2);
            }
        }

        private void DrawRetrySweep()
        {
            float reveal = Ease(viewTime / BoardEntryFade);
            float edge = Mathf.Lerp(Ground.yMax + 15, ArenaFloor.y - 26, reveal);
            Rect cover = new(Ground.x, ArenaFloor.y, Ground.width, Mathf.Max(0, edge - ArenaFloor.y));
            if (cover.height > 0)
                PanelRect(cover, WithAlpha(Page, .38f * (1 - reveal)), 10);
            float alpha = Mathf.Sin(reveal * Mathf.PI) * .25f;
            PanelRect(new Rect(Ground.x + 8, edge - 3, Ground.width - 16, 6), WithAlpha(WarmGold, alpha), 3);
        }

        private void DrawResultConfetti(float time, Rect card)
        {
            if (time < 0 || time > 1.22f) return;
            float fade = Ease(time / .15f) * (1 - Ease(Mathf.InverseLerp(.57f, 1.22f, time)));
            for (int i = 0; i < 27; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                Vector2 start = new(card.center.x + side * (38 + i % 6 * 16), card.y - 6);
                Vector2 velocity = new(side * (22 + i % 7 * 12), -74 - i % 9 * 21);
                Vector2 point = start + velocity * time + new Vector2(0, 184 * time * time);
                if (card.Contains(point)) continue;
                Color color = i % 4 == 0 ? WarmGold : MatchColors[i % MatchColors.Length];
                float width = 4 + i % 4;
                PanelRect(Centered(point, width, 3), WithAlpha(color, fade), 2);
            }
        }

        private void DrawAnimalPreview(int level, Vector2 center, float size, float alpha = 1)
        {
            EnsureFigure(level);
            Texture(Centered(center, size, size), animalPreviews[level], alpha);
        }

        private void DrawBackButton()
        {
            Box(BackButton, Panel, Line, 11);
            DrawArrow(new Vector2(44, BackButton.center.y), Navy, -1);
            Label(new Rect(59, BackButton.y, 80, BackButton.height), "Main menu", Navy, 13, true);
        }

        private void DrawOutcomeButton(Rect rect, string text, bool primary, float opacity)
        {
            bool held = IsHolding(rect);
            Color fill = primary ? held ? Hex(0xE5B86F) : WarmGold : held ? Hex(0x315358) : Hex(0x243F46);
            Color ink = WithAlpha(primary ? MenuNight : Panel, opacity);
            if (held) rect.y += 2;
            RaisedPanel(rect, WithAlpha(fill, opacity),
                WithAlpha(primary ? Hex(0xFFEDBC) : Hex(0x617976), opacity),
                WithAlpha(primary ? Hex(0x845F39) : Hex(0x0B1C22), opacity), 13);
            Label(new Rect(rect.x + 17, rect.y, rect.width - 57, rect.height), text, ink, primary ? 18 : 16, true);
            DrawArrow(new Vector2(rect.xMax - 22, rect.center.y), ink);
        }

        private bool IsHolding(Rect rect) => pointerHeld && rect.Contains(press) && rect.Contains(pointerPosition);

        private static void DrawArrow(Vector2 center, Color color, int direction = 1)
        {
            Vector2 tip = center + new Vector2(4 * direction, 0);
            DrawLine(center + new Vector2(-2 * direction, -6), tip, color, 2.3f);
            DrawLine(tip, center + new Vector2(-2 * direction, 6), color, 2.3f);
        }

        private static float Ease(float value) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));

        private static void DrawProgress(Rect track, float progress)
        {
            PanelRect(track, Hex(0xE2D8C2), 3);
            if (progress > 0) PanelRect(new Rect(track.x, track.y, track.width * progress, track.height), Hex(0xB57938), 3);
        }

        private void DrawVeil(Color color, float alpha)
        {
            color.a = alpha;
            PanelRect(new Rect(-origin.x / scale, -origin.y / scale, Screen.width / scale, Screen.height / scale), color, 0);
        }
    }
}
