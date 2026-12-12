using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal static class AntPassageLayout
    {
        internal const float Width = 390, Height = 824;
        internal const float BoardTopShift = 32;
        internal const float FormationTop = 328 + BoardTopShift, FormationTrayWidth = 72, FormationTrayHeight = 67;
        internal const float ArenaTop = 72 + BoardTopShift, ArenaBottom = 406 + BoardTopShift;
        internal const float CellPitchX = 45, CellPitchY = 42.5f - BoardTopShift / Rows, YardAntSize = 34;
        internal static readonly Rect Ground = new(12, ArenaBottom + 10, 366, 390 - BoardTopShift);
        internal static Rect CellRect(int index) => new(Ground.x + 3.8f + index % Columns * CellPitchX,
            Ground.y + 4 + index / Columns * CellPitchY, 44, CellPitchY - 1);
        internal const int VisibleFormationSeats = 6;
        internal const float FormationAntSize = 19f;
        private static readonly int[] FormationFiles = { 0, -1, 1 };
        internal static Vector2 FormationPoint(int slot, int position) => FormationSeat(slot, position, SlotCount);

        internal static Vector2 FormationSeat(int slot, int position, int waitingSlotCount)
        {
            float center = waitingSlotCount > SlotCount ? 60 + slot * 90 : 96 + slot * 99;
            float x = center + FormationFiles[position % FormationFiles.Length] * 21;
            float y = FormationTop + 14 + position / FormationFiles.Length * 21;
            return new Vector2(x, y);
        }
        internal static readonly Vector2 CollectionHoleCenter = new(195, 305 + BoardTopShift);
        internal static readonly Rect CollectionHoleFrame = new(CollectionHoleCenter.x - 17.5f, CollectionHoleCenter.y - 17.5f, 35, 35);
        internal static Vector2 FigurePoint(int pixel, Rect frame) => frame.position + new Vector2(pixel % ArtSize + .5f,
            ArtSize - pixel / ArtSize - .5f) * (frame.width / ArtSize);
        internal const int ArtSize = 128;
        internal const float GroundTravelDurationScale = 1.18f;
        internal const float DeliveryFloorY = FormationTop + 27;
        internal const float DeliverySideClearance = 38;
        internal const float DeliveryPortOffset = 6;
    }
}
