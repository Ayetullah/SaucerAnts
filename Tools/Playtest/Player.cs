using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        // This file is injected only into the isolated QA build.
        private static readonly (string Name, float Step)[] PlaytestProfiles =
        {
            ("First-time", 1f / 60), ("Fast tapper", 1f / 90), ("Planner", 1f / 60),
            ("Explorer", 1f / 60), ("Low precision", 1f / 60), ("Interrupted", 1f / 60),
            ("Low frame rate", 1f / 30), ("Completionist", 1f / 60)
        };

        [RuntimeInitializeOnLoadMethod]
        private static void LaunchPlaytest()
        {
            var game = FindFirstObjectByType<AntPassageGame>();
            game.StartCoroutine(game.DrivePlaytest());
        }

        private string playtestOutput;

        private IEnumerator DrivePlaytest()
        {
            // Surface exceptions as process failures instead of leaving an unattended player open.
            var routine = RunPlaytest();
            while (true)
            {
                object current;
                try
                {
                    if (!routine.MoveNext()) break;
                    current = routine.Current;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    Application.Quit(1);
                    yield break;
                }
                yield return current;
            }
            Application.Quit(0);
        }

        private IEnumerator RunPlaytest()
        {
            playtestOutput = Environment.GetEnvironmentVariable("ANTPASSAGE_PLAYTEST_OUTPUT");
            float initialTime = viewTime;
            yield return new WaitForEndOfFrame();
            SavePlaytestFrame("01-splash");
            using var report = new StreamWriter(Path.Combine(playtestOutput, "campaign.tsv")) { AutoFlush = true };
            report.WriteLine("profile\tlevel\tmoves\tgrains\tboard_seconds\tmax_waiting\tpeak_flights\tgap_after_tap\toutcome");
            using var retries = new StreamWriter(Path.Combine(playtestOutput, "retries.tsv")) { AutoFlush = true };
            retries.WriteLine("profile\tlevel\tattempt\tmoves\toutcome\tlives_before_retry");
            bool capturedBayPressure = false, checkedFailureClose = false;
            for (int profile = 0; profile < PlaytestProfiles.Length; profile++)
            {
                campaign.Load(false);
                economy.Load("", 0, DateTime.UtcNow.Ticks, out _);
                ClearLastAttempt();
                relaunchLevel = -1;
                resumeMatch = false;
                guideSeen = false;
                StartLevel(0);
                ChangeView(GameView.Splash);
                TickPlaytest(Mathf.Max(initialTime, SplashDuration) + .05f, .10f, () => view == GameView.Menu);
                RequirePlaytest(view == GameView.Menu, profile, 0, "splash did not finish");
                TickPlaytest(1, .1f);
                if (profile == 0)
                {
                    yield return new WaitForEndOfFrame();
                    SavePlaytestFrame("02-menu");
                }
                if (profile == 3 || profile == 7)
                {
                    Activate(LevelsButton.center, LevelsButton.center);
                    RequirePlaytest(view == GameView.Levels, profile, 0, "Levels button");
                    TickPlaytest(.8f, .1f);
                    if (profile == 3)
                    {
                        yield return new WaitForEndOfFrame();
                        SavePlaytestFrame("03-level-list");
                    }
                    Activate(LevelRowHitArea(0).center, LevelRowHitArea(0).center);
                    TickPlaytest(.2f, .025f);
                }
                else Activate(PlayButton.center, PlayButton.center);
                RequirePlaytest(view == GameView.Transition, profile, 0, "play entry");

                for (int level = 0; level < LevelCount; level++)
                {
                    float step = PlaytestProfiles[profile].Step;
                    if (profile == 0 && level == 0)
                    {
                        TickPlaytest(1.25f, .07f);
                        yield return new WaitForEndOfFrame();
                        SavePlaytestFrame("04-transition");
                    }
                    // Cinematic frames are drawn at selected checkpoints. Board timing is stepped below.
                    if (view == GameView.Transition) AdvanceInterface(TransitionDuration);
                    RequirePlaytest(view == GameView.Play && puzzle.Level == level, profile, level, "wrong board opened");
                    TickPlaytest(.3f, step);
                    EnsureFigure(level);
                    if (profile == 0)
                    {
                        yield return new WaitForEndOfFrame();
                        SavePlaytestFrame($"board-{level + 1:00}");
                    }

                    if (profile == 3 && level == 11)
                    {
                        int locked = Enumerable.Range(0, ExitCount).First(puzzle.IsExitLocked);
                        Activate(ExitRect(locked).center, ExitRect(locked).center);
                        TickPlaytest(.18f, step);
                        RequirePlaytest(ExitDenialHint(out _) != null, profile, level, "locked exit gave no hint");
                        yield return new WaitForEndOfFrame();
                        SavePlaytestFrame("05-locked-exit");
                    }
                    if (profile == 5 && level % 5 == 0)
                    {
                        Activate(ResetButton.center, ResetButton.center);
                        RequirePlaytest(restartConfirmationOpen, profile, level, "restart confirmation");
                        Activate(RestartConfirmClose.center, RestartConfirmClose.center);
                        RequirePlaytest(!restartConfirmationOpen, profile, level, "restart cancel");
                        Activate(BoardSettingsButton.center, BoardSettingsButton.center);
                        RequirePlaytest(settingsOpen, profile, level, "settings open");
                        if (level == 0)
                        {
                            TickPlaytest(.3f, step);
                            yield return new WaitForEndOfFrame();
                            SavePlaytestFrame("06-settings");
                        }
                        Activate(SettingsClose.center, SettingsClose.center);
                        TickPlaytest(.24f, step);
                        RequirePlaytest(CanUseBoard, profile, level, "settings close");
                    }

                    for (int attempt = 0; ; attempt++)
                    {
                        var route = new List<int>();
                        RequirePlaytest(FindPlaytestRoute(level, attempt == 0 ? profile : attempt - 1, animalLayers[level], route, new HashSet<string>()),
                            profile, level, "no route found");
                        int maxWaiting = 0, peakFlights = 0;
                        float maxGap = 0;
                        bool sampleAnimation = profile == 0 && level == 0;
                        for (int move = 0; move < route.Count; move++)
                        {
                            int exit = route[move];
                            Rect cell = ExitRect(exit);
                            Vector2 point = profile == 4 ? cell.center + cell.size * .40f : cell.center;
                            int before = puzzle.Moves;
                            float tappedAt = animationTime;
                            int lastFreeBay = LastFreeWaitingBay();
                            bool reservesLastBay = lastFreeBay >= 0 && lastFreeBay == puzzle.WaitingSlot(exit);
                            Activate(point, point);
                            RequirePlaytest(puzzle.Moves == before + 1, profile, level, $"valid tap rejected at exit {exit + 1}");
                            if (reservesLastBay)
                            {
                                RequirePlaytest(BayPressureAlpha > 0, profile, level, "last waiting bay gave no warning");
                                if (!capturedBayPressure)
                                {
                                    yield return new WaitForEndOfFrame();
                                    SavePlaytestFrame("10-last-bay");
                                    capturedBayPressure = true;
                                }
                            }
                            if (attempt == 0 && profile == 1 && level < 3 && move + 1 < route.Count &&
                                route[move + 1] != exit && puzzle.CanSend(route[move + 1]))
                            {
                                Vector2 next = ExitRect(route[move + 1]).center;
                                Activate(next, next);
                                if (puzzle.Moves == before + 2) move++;
                            }
                            float firstBiteAt = -1;
                            int hitsBefore = puzzle.Hits;
                            for (int tick = 0; IsAnimating && tick < 7500; tick++)
                            {
                                AdvanceInterface(step);
                                int waiting = 0;
                                for (int slot = 0; slot < puzzle.WaitingSlotCount; slot++)
                                    waiting += SlotCapacity - puzzle.FreeWaitingSpace(slot);
                                maxWaiting = Math.Max(maxWaiting, waiting);
                                peakFlights = Math.Max(peakFlights, flights.Count);
                                if (firstBiteAt < 0 && puzzle.Hits > hitsBefore) firstBiteAt = animationTime;
                                if (sampleAnimation && move == 0 && tick is 10 or 40 or 85 or 150 or 230 or 310)
                                {
                                    yield return new WaitForEndOfFrame();
                                    SavePlaytestFrame($"motion-{tick:D3}");
                                }
                            }
                            if (firstBiteAt >= 0) maxGap = Math.Max(maxGap, firstBiteAt - tappedAt);
                            RequirePlaytest(!IsAnimating, profile, level, "motion timed out");
                            if (puzzle.Result != Outcome.Playing) break;
                        }

                        if (puzzle.Result is Outcome.Overflow or Outcome.Blocked)
                        {
                            retries.WriteLine(FormattableString.Invariant(
                                $"{PlaytestProfiles[profile].Name}\t{level + 1}\t{attempt + 1}\t{puzzle.Moves}\t{puzzle.Result}\t{Lives}"));
                            RequirePlaytest(attempt < 3 && Lives > 1, profile, level, "retry budget exhausted");
                            TickPlaytest(ResultRevealTime + .08f, step);
                            if (attempt == 0)
                            {
                                yield return new WaitForEndOfFrame();
                                SavePlaytestFrame($"failure-{profile + 1}-{level + 1}");
                            }
                            if (!checkedFailureClose && CostsLife)
                            {
                                int previousLives = Lives;
                                Activate(ResultClose.center, ResultClose.center);
                                RequirePlaytest(view == GameView.Levels && Lives == previousLives - 1,
                                    profile, level, "failure close did not spend exactly one life");
                                Vector2 row = LevelRowHitArea(level).center;
                                Activate(row, row);
                                TickPlaytest(.20f, step, () => view == GameView.Transition);
                                RequirePlaytest(view == GameView.Transition, profile, level, "reopen after failure close");
                                AdvanceInterface(TransitionDuration);
                                checkedFailureClose = true;
                            }
                            else
                            {
                                Vector2 retry = (HasContinueOffer ? ResultRetry : ResultPrimaryButton).center;
                                Activate(retry, retry);
                            }
                            TickPlaytest(.35f, step);
                            RequirePlaytest(CanUseBoard && puzzle.Moves == 0, profile, level, "retry button");
                            continue;
                        }

                        report.WriteLine(FormattableString.Invariant(
                            $"{PlaytestProfiles[profile].Name}\t{level + 1}\t{puzzle.Moves}\t{puzzle.Hits}\t{animationTime:F2}\t{maxWaiting}\t{peakFlights}\t{maxGap:F2}\t{puzzle.Result}"));
                        RequirePlaytest(puzzle.Result == Outcome.Won && puzzle.RemainingGrains == 0,
                            profile, level, "level did not complete");
                        break;
                    }
                    TickPlaytest(WinBeatDuration + ResultRevealTime + .04f, step);
                    if (profile == 0 && level == 0)
                    {
                        yield return new WaitForEndOfFrame();
                        SavePlaytestFrame("07-win");
                    }
                    if (level < LevelCount - 1)
                    {
                        Vector2 next = ResultPrimaryButton.center;
                        Activate(next, next);
                        RequirePlaytest(CoinFlightActive, profile, level, "Next level or coin flight");
                        if (profile == 0 && level == 0)
                        {
                            TickPlaytest(.36f, step);
                            yield return new WaitForEndOfFrame();
                            SavePlaytestFrame("08-coin-flight");
                        }
                    }
                    TickPlaytest(CoinFlightDuration + .6f, step, () => view != GameView.Play);
                    RequirePlaytest(view == (level == LevelCount - 1 ? GameView.Finale : GameView.Transition),
                        profile, level, "wrong view after win");
                    if (level % 5 == 4) yield return null;
                }
                RequirePlaytest(campaign.IsComplete, profile, LevelCount - 1, "campaign not complete");
                TickPlaytest(FinaleControlsAt + .1f, .08f);
                if (profile == 0)
                {
                    yield return new WaitForEndOfFrame();
                    SavePlaytestFrame("09-finale");
                }
                Activate(FinalePrimary.center, FinalePrimary.center);
                RequirePlaytest(view == GameView.Levels, profile, LevelCount - 1, "finale button");
                Debug.Log($"PLAYTEST_PASS {PlaytestProfiles[profile].Name}: {LevelCount} levels");
            }
            if (!capturedBayPressure || !checkedFailureClose)
                throw new InvalidOperationException("The waiting bay and failure close probes did not run.");
        }

        private void TickPlaytest(float duration, float step, Func<bool> stop = null)
        {
            for (float remaining = duration; remaining > .0001f; remaining -= step)
            {
                if (stop?.Invoke() == true) break;
                AdvanceInterface(Math.Min(remaining, step));
            }
        }

        private void SavePlaytestFrame(string name)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(playtestOutput, name + ".png"), image.EncodeToPNG());
            Destroy(image);
        }

        private static void RequirePlaytest(bool condition, int profile, int level, string message)
        {
            if (!condition)
                throw new InvalidOperationException($"{PlaytestProfiles[profile].Name}, level {level + 1}: {message}");
        }

        private static bool FindPlaytestRoute(int level, int profile, GrainLayers layers, List<int> route, HashSet<string> seen)
        {
            var board = new AntPassagePuzzle(level);
            var waiting = new List<Placement>();
            foreach (int exit in route)
            {
                var dispatch = board.Send(exit);
                if (dispatch == null) return false;
                waiting.AddRange(dispatch.Arrivals);
                bool advanced;
                do
                {
                    advanced = false;
                    for (int i = 0; i < waiting.Count; i++)
                    {
                        var ant = waiting[i];
                        if (!layers.TryGetContact(board.RemainingGrains, AntColors.IndexOf(ant.Color), out var target)) continue;
                        board.Collect(target.Grain);
                        board.ReleaseWaitingAnt(ant);
                        waiting.RemoveAt(i--);
                        advanced = true;
                    }
                } while (advanced);
                board.Finish(layers);
            }
            if (board.Result == Outcome.Won) return true;
            if (board.Result != Outcome.Playing) return false;

            var cells = new char[Columns * Rows];
            for (int i = 0; i < cells.Length; i++) cells[i] = board.ColorAt(i);
            string obstacleState = string.Join(",", board.Definition.Obstacles.ToArray().Select(board.ObstacleRemaining));
            string key = new string(cells) + ":" + board.RemainingGrains + ":" + obstacleState + ":" +
                new string(waiting.Select(ant => ant.Color).ToArray());
            if (!seen.Add(key)) return false;

            var options = Enumerable.Range(0, board.Definition.ExitCells.Length).Where(board.CanSend)
                .Select(exit => (Exit: exit, Count: board.PreviewExit(exit).Ants.Count,
                    Exposed: layers.HasContact(board.RemainingGrains, exit), Waiting: board.WaitingCount(AntColors[exit])))
                .OrderBy(option => profile switch
                {
                    1 => -option.Count,
                    2 => option.Exposed ? -option.Count : option.Count,
                    3 => (option.Exit + level) % board.Definition.ExitCells.Length,
                    4 => option.Count,
                    5 => -option.Waiting,
                    6 => -option.Exit,
                    7 => option.Exposed ? option.Exit : option.Exit + 20,
                    _ => option.Exit
                });
            foreach (var option in options)
            {
                route.Add(option.Exit);
                if (FindPlaytestRoute(level, profile, layers, route, seen)) return true;
                route.RemoveAt(route.Count - 1);
            }
            return false;
        }
    }
}
