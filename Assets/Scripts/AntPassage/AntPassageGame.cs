using System;
using System.Collections.Generic;
using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    [ExecuteAlways]
    public sealed partial class AntPassageGame : MonoBehaviour
    {
        private const float Width = 390, Height = 824;
        private const float BoardTopShift = 32;
        private const float FormationTop = 328 + BoardTopShift, FormationTrayWidth = 72, FormationTrayHeight = 67;
        private const float FormationAntSize = 11.5f;
        private const float ArenaTop = 72 + BoardTopShift, ArenaBottom = 406 + BoardTopShift;
        private const float CellPitchX = 45, CellPitchY = 42.5f - BoardTopShift / Rows, YardAntSize = 34;
        private static readonly Color Page = Hex(0xF7F2E7), Panel = Hex(0xFFFBF3), Line = Hex(0xC8BBA4),
            TextColor = Hex(0x19383E), Muted = Hex(0x506863), WarmGold = Hex(0xF4CD88);
        private static readonly Rect ResetButton = new(12, 10, 44, 44);
        private static readonly Rect BoardLevelLabel = new(128, 10, 134, 36);
        private static readonly Rect ArenaFloor = new(23, 104 + BoardTopShift, 344, 170);
        private static readonly Rect Ground = new(12, ArenaBottom + 10, 366, 390 - BoardTopShift);

        private AntPassagePuzzle puzzle;
        private readonly Dictionary<int, Vector2> touchPresses = new();
        private readonly Rect[] exitArtRects = new Rect[AntColors.Length];
        private const int GaitFrameCount = 8;
        private const float AntHeadFraction = .365f;
        private readonly Dictionary<char, Texture2D> ants = new(), exits = new();
        private readonly Dictionary<char, Texture2D[]> antGait = new();
        private Texture2D background, arenaSurface, soil, saucerHull, saucerDome, beam, deliveryShadow;
        private GUIStyle type;
        private float scale = 1;
        private Vector2 origin;
        private int keyboardExit = -1, pressedExit = -1, touchPreviewId = -1;
        private Vector2 press, pointerPosition;
        private bool playSession, pressInside, pointerHeld;
        private int ExitCount => puzzle.Definition.ExitCells.Length;

        private void OnEnable()
        {
            playSession = Application.IsPlaying(gameObject);
            InitializeInterface();
        }

        private void OnDisable()
        {
            ReleaseFeedback();
            ReleaseSplashAnimation();
            ReleaseChapterArt();
            ReleaseFrontEndArt();
            Release(splashArtwork);
            Release(splashMasks);
            splashArtwork = splashMasks = null;
            foreach (Texture2D texture in ants.Values) Release(texture);
            foreach (Texture2D[] poses in antGait.Values)
                foreach (Texture2D pose in poses) Release(pose);
            ReleaseExitArt();
            ReleaseSandArt();
            ReleaseArenaArt();
            Release(coinIcon);
            coinIcon = null;
            ants.Clear();
            antGait.Clear();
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
            ResetAnimations();
            ResetBoardCues();
            ResetBoardGuide();
            touchPresses.Clear();
            keyboardExit = -1;
            EndPress();
            if (pickupAudio != null) pickupAudio.Stop();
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

            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    Vector2 point = ToDesign(touch.position);
                    if (touch.phase == TouchPhase.Began && BeginPress(point))
                    {
                        touchPresses[touch.fingerId] = point;
                        touchPreviewId = touch.fingerId;
                    }
                    if (!touchPresses.TryGetValue(touch.fingerId, out Vector2 start)) continue;
                    if (touch.phase == TouchPhase.Ended) Activate(start, point);
                    if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                    {
                        touchPresses.Remove(touch.fingerId);
                        if (touch.fingerId == touchPreviewId) EndPress();
                    }
                    else if (touch.fingerId == touchPreviewId) TrackPress(point);
                }
                return;
            }
            if (Application.isMobilePlatform) return;

            Vector2 cursor = ToDesign(Input.mousePosition);
            if (Input.GetMouseButtonDown(0)) BeginPress(cursor);
            if (Input.GetMouseButton(0)) TrackPress(cursor);
            if (Input.GetMouseButtonUp(0))
            {
                if (pointerHeld) Activate(press, cursor);
                EndPress();
            }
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
            touchPresses.Clear();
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
            touchPreviewId = -1;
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
            CaptureObstacleState();
            Dispatch dispatch = puzzle.Send(exit);
            if (dispatch == null)
            {
                SetExitCue(exit, puzzle.IsExitLocked(exit) ? ExitCue.Locked :
                    puzzle.Reach(exit).Ants.Count > 0 ? ExitCue.NoRoom : ExitCue.NoPath);
                PlayBoardTone(BoardTone.Denied);
                return false;
            }
            ShowOpenedObstacles();
            EnsureFigure(puzzle.Level);
            float earliestJump = 0;
            foreach (DispatchMotion active in flights)
                if (active.Exit == exit)
                    earliestJump = Mathf.Max(earliestJump, active.LastJumpAt + DispatchMotion.JumpHeadway - active.Elapsed);
            var flight = new DispatchMotion(dispatch, exit, puzzle.Definition.ExitCells[exit], earliestJump,
                puzzle.WaitingSlotCount);
            flights.Add(flight);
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
            DrawRoundControl(ResetButton);
            DrawResetGlyph(ResetButton.center, Navy);

            Label(BoardLevelLabel, $"Level {puzzle.Level + 1}", Navy, 25, true, TextAnchor.MiddleCenter);

            if (showSettings)
            {
                DrawRoundControl(BoardSettingsButton);
                DrawSettingsGlyph(BoardSettingsButton.center);
            }
            DrawBoardStatus();
        }

        private void DrawRoundControl(Rect rect, float alpha = 1)
        {
            Color fill = Hex(IsHolding(rect) ? 0xD9E2CCu : 0xE8EDDFu);
            RaisedPanel(rect, WithAlpha(fill, alpha), WithAlpha(Hex(0xC6CFB9), alpha),
                WithAlpha(Hex(0xD6CEB8), alpha), rect.width * .5f);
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
            if (group != null) PreviewDispatch(exit, group, out grains, out trays);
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
            if (!DrawExitDenialHint() && !DrawObstacleHint()) DrawBoardGuide(guideExit);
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

        private void PreviewDispatch(int exit, Group group, out ulong grains, out int trays)
        {
            EnsureFigure(puzzle.Level);
            int waiting = 0;
            foreach (Placement ant in puzzle.Waiting)
                if (ant.Color == AntColors[exit]) waiting++;
            grains = animalLayers[puzzle.Level].PreviewContacts(puzzle.RemainingGrains, exit,
                reservedGrains, waiting, group.Ants.Count);
            int collecting = 0;
            for (ulong grainsLeft = grains; grainsLeft != 0; grainsLeft &= grainsLeft - 1) collecting++;
            int slot = puzzle.WaitingSlot(exit);
            trays = slot >= 0 && collecting < group.Ants.Count ? 1 << slot : 0;
        }

        private void DrawArena(ulong previewGrains, int previewTrays, float previewStrength)
        {
            DrawArenaSurface();
            Label(new Rect(25, ArenaTop + 3, 201, 27), AntPassageLevels.FigureName(puzzle.Level), TextColor, 20, true);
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
                DrawAnt(FormationSeat(ant.Slot, ant.Seat, slotCount), ant.Color, FormationAntSize);
            for (int slot = 0; slot < slotCount; slot++)
            {
                Rect tray = ActiveFormationTray(slot);
                Rect badge = Centered(new Vector2(tray.center.x, tray.yMax - 6), 48, 11);
                int remaining = puzzle.FreeWaitingSpace(slot);
                Color fill = remaining == 0 ? Hex(0x8C5133) : Hex(0xFAF5E8);
                PanelRect(badge, fill, 5);
                Label(badge, remaining.ToString(), remaining == 0 ? Panel : TextColor,
                    10, true, TextAnchor.MiddleCenter);
            }
        }

        private void DrawYard(Group highlight)
        {
            RaisedPanel(Ground, Hex(0xE0D4BC), Hex(0xC9BCA4), Hex(0xD9C8AB), 12);
            Rect bed = new(Ground.x + 3, Ground.y + 3, Ground.width - 6, Ground.height - 6);
            GUI.DrawTexture(bed, soil, ScaleMode.StretchToFill, true, 0, WithAlpha(Color.white, .5f), 0, 12);

            for (int cell = 0; cell < puzzle.Cells.Length; cell++)
            {
                Rect rect = CellRect(cell);
                char color = puzzle.Cells[cell];
                bool occupied = color != Empty;
                BoardObstacle obstacle = puzzle.ObstacleAt(cell);
                int remaining = puzzle.ObstacleRemaining(obstacle);
                bool hidden = remaining > 0 && obstacle.Kind == ObstacleKind.Hidden;
                bool frozen = remaining > 0 && obstacle.Kind == ObstacleKind.Frozen;
                bool preview = occupied && highlight != null && highlight.Ants.Contains(cell);
                Color tile = Hex(0xFCF8EE);
                if (hidden) tile = Hex(0xE7E9ED);
                else if (frozen) tile = Hex(0xDBF2FA);
                else if (occupied) tile = Color.Lerp(tile, Ink(color), preview ? .20f : .07f);
                Color edge = preview ? Color.Lerp(Hex(0xB29A71), Ink(color), .64f) : Hex(0xE4DCCC);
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
                Color accent = Ink(color);
                Color fill = Color.Lerp(Hex(0xFFF7E5), accent, Mathf.Lerp(.22f, .38f, pressAmount));
                Color edge = enabled
                    ? Color.Lerp(Hex(0xBE9961), accent, Mathf.Lerp(.33f, .65f, pressAmount))
                    : Color.Lerp(Hex(0xC4BEB1), accent, sending ? .30f : 0);
                Box(rect, fill, edge, 5);
                float size = 41 + pressAmount * 6;
                Vector2 offset = new(ExitNudge(exit), 0);
                Rect art = Centered(rect.center + offset, size, size);
                exitArtRects[exit] = art;
                Texture(art, exits[color]);
                DrawExitCover(exit, art, accent, enabled || sending);
                if (enabled && CanUseBoard) DrawReadyExitRim(art, accent, pressAmount);
                BoardObstacle key = puzzle.ObstacleAt(puzzle.Definition.ExitCells[exit]);
                if (key.Kind == ObstacleKind.Key && puzzle.ObstacleRemaining(key) > 0)
                    DrawExitKey(art, Ink(AntColors[key.Target]));
                if (puzzle.IsExitLocked(exit)) DrawExitLock(art);
                DrawExitCue(exit, rect, art);
            }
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
        private static Rect CellRect(int index) => new(Ground.x + 3.8f + index % Columns * CellPitchX,
            Ground.y + 4 + index / Columns * CellPitchY, 44, CellPitchY - 1);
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

        private static readonly int[] FormationFiles = { 0, -1, 1, -2, 2 };
        private static Vector2 FormationPoint(int slot, int position) => FormationSeat(slot, position, SlotCount);

        private static Vector2 FormationSeat(int slot, int position, int waitingSlotCount)
        {
            float center = waitingSlotCount > SlotCount ? 60 + slot * 90 : 96 + slot * 99;
            float x = center + FormationFiles[position % FormationFiles.Length] * 12;
            float y = FormationTop + 7 + position / FormationFiles.Length * 10.6f;
            return new Vector2(x, y);
        }
        private static readonly Color[] MatchColors =
        {
            Hex(0xEE7734), Hex(0x56B9F2), Hex(0x79CB3B), Hex(0xDC3A52), Hex(0x985BD9),
            Hex(0x44D8BF), Hex(0xEEC743), Hex(0x19644A), Hex(0x4B4A57), Hex(0xF5E6AE),
            Hex(0x303E9F), Hex(0x8B5339), Hex(0xF498B6)
        };
        private static Color Ink(char color) => MatchColors[AntColors.IndexOf(color)];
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
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = RotateInDesignSpace(old, point, angle);
            Texture2D art = gait < 0 ? ants[ink] : antGait[ink][(int)(Mathf.Repeat(gait, 1) * GaitFrameCount)];
            Rect rect = Centered(point, size, size);
            if (Mathf.Abs(antennaTurn) < .5f)
                Texture(rect, art, alpha);
            else
            {
                const float head = AntHeadFraction;
                float neck = rect.y + size * head;
                Color tint = GUI.color;
                GUI.color = WithAlpha(Color.white, alpha);
                GUI.DrawTextureWithTexCoords(new Rect(rect.x, neck, size, size * (1 - head)),
                    art, new Rect(0, 0, 1, 1 - head));
                GUI.matrix = RotateInDesignSpace(GUI.matrix, new Vector2(point.x, neck), antennaTurn);
                GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, size, size * head + .4f),
                    art, new Rect(0, 1 - head - .4f / size, 1, head + .4f / size));
                GUI.color = tint;
            }
            GUI.matrix = old;
        }
    }
}
