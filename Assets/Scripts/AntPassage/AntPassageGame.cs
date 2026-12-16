using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;
using static SaucerAnts.AntPassageLayout;

namespace SaucerAnts
{
    [ExecuteAlways]
    public sealed partial class AntPassageGame : MonoBehaviour
    {
        private static readonly Color Page = Hex(0xF7F2E7), Panel = Hex(0xFFFBF3), Line = Hex(0xC8BBA4),
            TextColor = Hex(0x19383E), Muted = Hex(0x506863), WarmGold = Hex(0xF4CD88);
        private static readonly Rect ResetButton = new(12, 10, 44, 44);
        private static readonly Rect BoardLevelLabel = new(128, 10, 134, 36);
        private static readonly string[] SmallNumberText = BuildSmallNumberText();
        private static readonly Rect ArenaFloor = new(23, 104 + BoardTopShift, 344, 170);

        private readonly IAntPassageSave save = new UnityAntPassageSave();
        private AntPassagePuzzle puzzle;
        private string boardLevelText;
        private AntPassagePointerInput pointerInput;
        private AntPassageAudio gameAudio;
        private readonly Rect[] exitArtRects = new Rect[AntColors.Length];
        private const int GaitFrameCount = 8;
        private readonly Dictionary<char, Texture2D> exits = new();
        private Texture2D background, arenaSurface, soil, saucerHull, saucerDome, beam, deliveryShadow;
        private GUIStyle type;
        private float scale = 1;
        private Vector2 origin;
        private int keyboardExit = -1, pressedExit = -1;
        private Vector2 press, pointerPosition;
        private bool playSession, pressInside, pointerHeld;
        private int ExitCount => puzzle.Definition.ExitCells.Length;

        private void OnEnable()
        {
            motion ??= new AntPassageMotionState(grain => animalGrains[puzzle.Level][grain].Tiles);
            gameAudio ??= new AntPassageAudio(gameObject, name => Resources.Load<AudioClip>(AudioPath + name));
            pointerInput ??= new AntPassagePointerInput(ToDesign, BeginPress, TrackPress, Activate, EndPress,
                () => pointerHeld ? press : null);
            playSession = Application.IsPlaying(gameObject);
            InitializeInterface();
        }

        private void OnDisable()
        {
            ReleaseFeedback();
            ReleaseSplashAnimation();
            ReleaseChapterArt();
            ReleaseFrontEndArt();
            Release(levelLockShackle);
            Release(levelLockBody);
            levelLockShackle = levelLockBody = null;
            Release(splashArtwork);
            Release(splashMasks);
            splashArtwork = splashMasks = null;
            Release(antPoseAtlas);
            antPoseAtlas = null;
            ReleaseExitArt();
            ReleaseSandArt();
            ReleaseArenaArt();
            Release(coinIcon);
            coinIcon = null;
            Release(background);
            Release(arenaSurface);
            Release(soil);
            Release(saucerHull);
            Release(saucerDome);
            Release(beam);
            Release(deliveryShadow);
            background = arenaSurface = soil = saucerHull = saucerDome = beam = deliveryShadow = null;
            type = null;
        }

        private void Release(Texture2D texture)
        {
            if (texture == null) return;
            if (Application.IsPlaying(gameObject)) Destroy(texture);
            else DestroyImmediate(texture);
        }

        private void StartLevel(int level)
        {
            puzzle = new AntPassagePuzzle(level);
            boardLevelText = $"Level {level + 1}";
            ResetAnimations();
            ResetBoardCues();
            ResetBoardGuide();
            pointerInput?.ClearTouches();
            keyboardExit = -1;
            EndPress();
            gameAudio?.StopEffects();
        }

        private void Measure()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            scale = Mathf.Max(.01f, Mathf.Min(safe.width / Width, safe.height / Height));
            origin = new Vector2(safe.center.x - Width * scale * .5f,
                Screen.height - safe.yMax + (safe.height - Height * scale) * .44f);
        }

        private Vector2 ToDesign(Vector2 point) => (new Vector2(point.x, Screen.height - point.y) - origin) / scale;

        private void Update()
        {
            bool playing = Application.IsPlaying(gameObject);
            if (playSession != playing || puzzle == null)
            {
                playSession = playing;
                InitializeInterface();
            }
            if (!playing) return;
            Measure();
            AdvanceInterface(Time.unscaledDeltaTime);

            if (pointerInput.Poll()) return;
            if (HandleInterfaceKeys()) return;
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                for (int step = 1; step <= ExitCount; step++)
                {
                    int candidate = (keyboardExit + step) % ExitCount;
                    if (!puzzle.CanSend(candidate)) continue;
                    keyboardExit = candidate;
                    break;
                }
            }
            if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.Space)) return;
            if (keyboardExit >= 0) ChooseExit(keyboardExit);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            pointerInput?.ClearTouches();
            EndPress();
        }

        private bool BeginPress(Vector2 point)
        {
            EndPress();
            if (closingPopup != Popup.None) return false;
            press = pointerPosition = point;
            if (!PopupVisible && view == GameView.Menu && !HomeButtonHit(PlayButton, point, point) &&
                !HomeButtonHit(LevelsButton, point, point) &&
                !MenuHeaderHit(SettingsButton, point, point) && !MenuHeaderHit(MenuLivesButton, point, point)) return false;
            pointerHeld = true;
            if (!CanUseBoard) return true;
            int exit = ExitAt(point);
            if (exit >= 0 && puzzle.CanSend(exit))
            {
                pressedExit = exit;
                pressInside = true;
            }
            return true;
        }

        private void TrackPress(Vector2 point)
        {
            pointerPosition = point;
            pressInside = pressedExit >= 0 && ExitAt(point) == pressedExit;
        }

        private void EndPress()
        {
            pressedExit = -1;
            pointerInput?.ClearPreview();
            pressInside = false;
            pointerHeld = false;
        }

        private void Activate(Vector2 first, Vector2 last)
        {
            if (ActivateInterface(first, last)) return;
            if (Hit(ResetButton, first, last))
            {
                OpenRestartConfirmation();
                return;
            }
            if (Hit(BoardSettingsButton, first, last))
            {
                OpenSettings();
                return;
            }
            int exit = ExitAt(first);
            if (exit >= 0 && ExitAt(last) == exit) ChooseExit(exit);
            else InspectObstacle(first, last);
        }

        private bool ChooseExit(int exit)
        {
            if (exit < 0 || exit >= ExitCount) return false;
            int lastFreeBay = LastFreeWaitingBay();
            CaptureObstacleState();
            Dispatch dispatch = puzzle.Send(exit);
            if (dispatch == null)
            {
                SetExitCue(exit, puzzle.IsExitLocked(exit) ? ExitCue.Locked :
                    puzzle.HasReachableAnt(exit) ? ExitCue.NoRoom : ExitCue.NoPath);
                PlayBoardTone(BoardTone.Denied);
                return false;
            }
            if (dispatch.Arrivals[0].Slot == lastFreeBay) lastBayReservedAt = animationTime;
            ShowOpenedObstacles();
            EnsureFigure(puzzle.Level);
            float earliestJump = 0;
            foreach (DispatchMotion active in flights)
                if (active.Exit == exit)
                    earliestJump = Mathf.Max(earliestJump, active.LastJumpAt + DispatchMotion.JumpHeadway - active.Elapsed);
            var flight = new DispatchMotion(dispatch, exit, puzzle.Definition.ExitCells[exit], earliestJump,
                puzzle.WaitingSlotCount);
            motion.AddFlight(flight);
            BeginBoardGuideDispatch(flight);
            SetExitCue(exit, ExitCue.Sent);
            PlayBoardTone(BoardTone.Send);
            PreparePickupHaptic();
            return true;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || puzzle == null) return;
            PrepareArt();
            Measure();
            type ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), clipping = TextClipping.Clip };
            Matrix4x4 old = GUI.matrix;
            Texture(new Rect(0, 0, Screen.width, Screen.height), background);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));
            DrawInterface();
            GUI.matrix = old;
        }

        private void DrawHeader(bool showSettings = true)
        {
            PrepareBoardControlGlyphs();
            Vector2 restartCenter = DrawHeaderButtonFace(ResetButton);
            if (boardRestartGlyph != null)
                Texture(Centered(restartCenter, 25, 27), boardRestartGlyph);
            else
                DrawResetGlyph(restartCenter, HeaderGlyphFill);

            Label(BoardLevelLabel, boardLevelText, Navy, 25, true, TextAnchor.MiddleCenter);

            if (showSettings) DrawSettingsGlyph(BoardSettingsButton);
            DrawBoardStatus();
        }

        private void DrawGame()
        {
            DrawBoardTrail();
            int exit = SelectedExit();
            Group group = exit < 0 ? null : puzzle.PreviewExit(exit);
            int guideExit = BoardGuideHint(out ulong guideGrains, out float guideStrength);
            ulong grains = 0;
            int trays = 0;
            int hint = -1;
            float hintStrength = 1;
            if (group != null) trays = PreviewWaitingTray(exit, group);
            else if (guideExit >= 0)
            {
                hint = guideExit;
                grains = guideGrains;
                hintStrength = guideStrength;
            }
            else hint = OpeningHint(out grains, out hintStrength);
            DrawArena(grains, trays, hintStrength);
            DrawYard(group);
            if (hint >= 0) DrawOpeningHint(hint, hintStrength);
            DrawFlights();
            DrawGrainWalks();
            DrawDeliveryHulls();
            if (!DrawExitDenialHint() && !DrawBayPressureHint() && !DrawObstacleHint()) DrawBoardGuide(guideExit);
        }

        private int SelectedExit()
        {
            if (!CanUseBoard) return -1;
            if (pointerHeld) return pressInside ? pressedExit : -1;
            if (!Application.isMobilePlatform)
            {
                int hover = ExitAt(ToDesign(Input.mousePosition));
                if (hover >= 0) return hover;
            }
            return keyboardExit;
        }

        private int PreviewWaitingTray(int exit, Group group)
        {
            EnsureFigure(puzzle.Level);
            int waiting = puzzle.WaitingCount(AntColors[exit]);
            ulong grains = animalLayers[puzzle.Level].PreviewContacts(puzzle.RemainingGrains, exit,
                reservedGrains, waiting, group.Ants.Count);
            int collecting = 0;
            for (ulong grainsLeft = grains; grainsLeft != 0; grainsLeft &= grainsLeft - 1) collecting++;
            int slot = puzzle.WaitingSlot(exit);
            return slot >= 0 && collecting < group.Ants.Count ? 1 << slot : 0;
        }

        private void DrawArena(ulong previewGrains, int previewTrays, float previewStrength)
        {
            DrawArenaSurface();
            DrawAnimalTiles(puzzle.RemainingGrains, previewGrains, previewStrength);
            DrawCollectionHole();
            DrawFormation(previewTrays);
        }

        private void DrawFormation(int previewTrays)
        {
            int slotCount = puzzle.WaitingSlotCount;
            for (int slot = 0; slot < slotCount; slot++)
            {
                bool highlighted = (previewTrays & (1 << slot)) != 0;
                Rect tray = ActiveFormationTray(slot);
                char occupant = Empty;
                foreach (Placement ant in landedAnts)
                {
                    if (ant.Slot != slot) continue;
                    occupant = ant.Color;
                    break;
                }
                DrawFormationWell(tray, highlighted, slot >= SlotCount, occupant);
            }
            foreach (DispatchMotion flight in flights) DrawFlightShadow(flight);
            DrawTrayCues();
            foreach (Placement ant in landedAnts)
                if (TryVisibleFormationPoint(ant, out Vector2 point))
                {
                    float reveal = Ease(Mathf.InverseLerp(.07f, .18f, motion.SeatRevealAge(ant)));
                    if (reveal > 0) DrawAnt(point, ant.Color, FormationAntSize, alpha: reveal);
                }
            for (int slot = 0; slot < slotCount; slot++)
            {
                Rect tray = ActiveFormationTray(slot);
                Rect badge = Centered(new Vector2(tray.center.x, tray.yMax - 6), 48, 11);
                int remaining = puzzle.FreeWaitingSpace(slot);
                Color fill = remaining == 0 ? Hex(0x8C5133) : Hex(0xFAF5E8);
                PanelRect(badge, fill, 5);
                Label(badge, SmallNumberText[remaining], remaining == 0 ? Panel : TextColor,
                    10, true, TextAnchor.MiddleCenter);
            }
        }

        private static string[] BuildSmallNumberText()
        {
            var labels = new string[SlotCapacity + 1];
            for (int count = 0; count < labels.Length; count++)
                labels[count] = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return labels;
        }

        private void DrawYard(Group highlight)
        {
            RaisedPanel(Ground, Hex(0xE0D4BC), Hex(0xC9BCA4), Hex(0xD9C8AB), 12);
            Rect bed = new(Ground.x + 3, Ground.y + 3, Ground.width - 6, Ground.height - 6);
            GUI.DrawTexture(bed, soil, ScaleMode.StretchToFill, true, 0, WithAlpha(Color.white, .5f), 0, 12);

            for (int cell = 0; cell < Columns * Rows; cell++)
            {
                Rect rect = CellRect(cell);
                char color = puzzle.ColorAt(cell);
                bool occupied = color != Empty;
                BoardObstacle obstacle = puzzle.ObstacleAt(cell);
                int remaining = puzzle.ObstacleRemaining(obstacle);
                bool hidden = remaining > 0 && obstacle.Kind == ObstacleKind.Hidden;
                bool frozen = remaining > 0 && obstacle.Kind == ObstacleKind.Frozen;
                bool preview = occupied && highlight != null && highlight.Contains(cell);
                Color tile = Hex(0xFCF8EE);
                if (hidden) tile = Hex(0xE7E9ED);
                else if (frozen) tile = Hex(0xDBF2FA);
                else if (occupied) tile = Color.Lerp(tile, DisplayInk(color), preview ? .20f : .07f);
                Color edge = preview ? Color.Lerp(Hex(0xB29A71), DisplayInk(color), .64f) : Hex(0xE4DCCC);
                if (frozen) edge = Hex(0x78B5CF);
                Box(rect, tile, edge, 4);
                if (occupied) DrawAnt(rect.center, hidden ? 'K' : color, preview ? YardAntSize + 2 : YardAntSize,
                    alpha: hidden || frozen ? .72f : 1);
                if (hidden || frozen) DrawAntBackMark(rect.center, frozen, remaining);
            }

            for (int exit = 0; exit < ExitCount; exit++)
            {
                char color = AntColors[exit];
                Rect rect = ExitRect(exit);
                bool enabled = puzzle.CanSend(exit);
                DispatchMotion flight = null;
                for (int i = flights.Count - 1; i >= 0; i--)
                {
                    if (flights[i].Exit != exit) continue;
                    flight = flights[i];
                    break;
                }
                bool sending = flight != null && flight.Elapsed < flight.RunsEnd;
                float pressAmount = enabled && pressInside && pressedExit == exit ? 1 : flight?.ExitExpansion ?? 0;
                Color accent = DisplayInk(color);
                Color fill = Color.Lerp(Hex(0xFFF7E5), accent, Mathf.Lerp(.22f, .38f, pressAmount));
                Color edge = enabled
                    ? Color.Lerp(Hex(0xBE9961), accent, Mathf.Lerp(.33f, .65f, pressAmount))
                    : Color.Lerp(Hex(0xC4BEB1), accent, sending ? .30f : 0);
                Box(rect, fill, edge, 5);
                float size = 41 + pressAmount * 6;
                Vector2 offset = new(ExitNudge(exit), 0);
                Rect art = Centered(rect.center + offset, size, size);
                exitArtRects[exit] = art;
                Texture(art, exits[DisplayAntColor(color)]);
                DrawExitCover(exit, art, accent, enabled || sending);
                if (enabled && CanUseBoard) DrawReadyExitRim(art, accent, pressAmount);
                BoardObstacle key = puzzle.ObstacleAt(puzzle.Definition.ExitCells[exit]);
                if (key.Kind == ObstacleKind.Key && puzzle.ObstacleRemaining(key) > 0)
                    DrawExitKey(art, DisplayInk(AntColors[key.Target]));
                if (puzzle.IsExitLocked(exit)) DrawExitLock(art);
            }

            for (int exit = 0; exit < ExitCount; exit++)
                DrawExitCue(exit, ExitRect(exit), exitArtRects[exit]);
            DrawObstaclePulses();
        }

        private static void RaisedPanel(Rect rect, Color fill, Color stroke, Color shadow, float radius)
        {
            PanelRect(new Rect(rect.x, rect.y + 3, rect.width, rect.height), shadow, radius);
            Box(rect, fill, stroke, radius);
        }

        private static void DrawLine(Vector2 start, Vector2 end, Color color, float width)
        {
            Matrix4x4 previous = GUI.matrix;
            Vector2 difference = end - start;
            float angle = Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg;
            GUI.matrix = RotateInDesignSpace(previous, start, angle);
            PanelRect(new Rect(start.x - .4f, start.y - width * .5f, difference.magnitude + .8f, width), color, width * .5f);
            GUI.matrix = previous;
        }

        private static void DrawResetGlyph(Vector2 center, Color color)
        {
            const float radius = 7.5f, stroke = 1.9f;
            Vector2 previous = center + new Vector2(0, -radius);
            for (int i = 1; i <= 11; i++)
            {
                float angle = i * Mathf.PI / 7;
                Vector2 next = center + radius * new Vector2(-Mathf.Sin(angle), -Mathf.Cos(angle));
                DrawLine(previous, next, color, stroke);
                previous = next;
            }
            Vector2 tip = center + new Vector2(2.5f, -radius);
            DrawLine(center + new Vector2(-.3f, -radius), tip, color, stroke);
            DrawLine(tip + new Vector2(-3.4f, -3.4f), tip, color, stroke);
            DrawLine(tip, tip + new Vector2(-3.4f, 3.4f), color, stroke);
        }

        private static Rect Centered(Vector2 center, float w, float h) => new(center.x - w * .5f, center.y - h * .5f, w, h);
        private Rect ExitRect(int exit) => CellRect(puzzle.Definition.ExitCells[exit]);

        private int ExitAt(Vector2 point)
        {
            int nearest = -1;
            float distance = float.MaxValue;
            for (int exit = 0; exit < ExitCount; exit++)
            {
                Vector2 center = ExitRect(exit).center;
                if (!Centered(center, CellPitchX, CellPitchY + 4).Contains(point)) continue;
                float candidate = (center - point).sqrMagnitude;
                if (candidate >= distance) continue;
                nearest = exit;
                distance = candidate;
            }
            return nearest;
        }

        private const string DisplayAntColors = AntColors + "A";
        private static readonly Color[] MatchColors =
        {
            Hex(0xEE7734), Hex(0x367FE3), Hex(0x98D539), Hex(0xD6293A), Hex(0x985BD9),
            Hex(0x32DBC3), Hex(0xEEC743), Hex(0x18583F), Hex(0x4B4A57), Hex(0xF5E6AE),
            Hex(0x303E9F), Hex(0x8B5339), Hex(0xF6A8DC), Hex(0xF5F5F1)
        };
        private char DisplayAntColor(char color) => puzzle.Definition.DisplayColor(color);
        private Color DisplayInk(char color) => Ink(DisplayAntColor(color));
        private static Color Ink(char color) => MatchColors[DisplayAntColors.IndexOf(color)];
        private static Color Hex(uint color) => new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);

        private static void PanelRect(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        private static void Stroke(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 1, radius);
        private static void Box(Rect rect, Color fill, Color stroke, float radius)
        {
            PanelRect(rect, fill, radius);
            Stroke(rect, stroke, radius);
        }

        private static void Texture(Rect rect, Texture2D texture, float alpha = 1)
        {
            if (texture == null || alpha <= 0) return;
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        private void Label(Rect rect, string content, Color color, int size, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            type.normal.textColor = color;
            type.fontSize = size;
            type.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            type.alignment = align;
            type.wordWrap = wrap;
            GUI.Label(rect, content, type);
        }

        private static Matrix4x4 RotateInDesignSpace(Matrix4x4 matrix, Vector2 point, float angle)
        {
            Quaternion rotation = Quaternion.Euler(0, 0, angle);
            Vector3 pivot = point;
            return matrix * Matrix4x4.TRS(pivot - rotation * pivot, rotation, Vector3.one);
        }

        private void DrawAnt(Vector2 point, char ink, float size, float angle = 0, float alpha = 1,
            float gait = -1, float antennaTurn = 0)
        {
            Rect uv = AntPoseUv(DisplayAntColor(ink), gait, angle + antennaTurn * .13f, out float rotation);
            Matrix4x4 old = GUI.matrix;
            Color tint = GUI.color;
            GUI.matrix = RotateInDesignSpace(old, point, rotation);
            GUI.color = WithAlpha(Color.white, alpha);
            GUI.DrawTextureWithTexCoords(Centered(point, size, size), antPoseAtlas, uv);
            GUI.color = tint;
            GUI.matrix = old;
        }
    }
}
