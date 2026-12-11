using UnityEngine;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const float CollectionHoleLipOffset = 8.5f;
        private const float FormationTrayRadius = 12;
        private static readonly Vector2 CollectionHoleCenter = new(195, 305 + BoardTopShift);
        private static readonly Rect CollectionHoleFrame = Centered(CollectionHoleCenter, 35, 35);
        private static readonly Rect ArenaPanel = new(12, ArenaTop, 366, ArenaBottom - ArenaTop);
        private Texture2D collectionHole, collectionHoleLip, formationWell;

        private void DrawArenaSurface()
        {
            GUI.DrawTexture(ArenaPanel, arenaSurface, ScaleMode.StretchToFill, true, 0, Color.white, 0, 13);
            DrawGardenLight(ArenaPanel);
            Stroke(ArenaPanel, Hex(0xDDD0B5), 13);
        }

        private void DrawFormationWell(Rect tray, bool highlighted, bool extra, char occupant)
        {
            formationWell ??= MakeTexture(96, 88, FormationWellAt, mipmaps: true);
            GUI.DrawTexture(tray, formationWell, ScaleMode.StretchToFill, true, 0, Color.white, 0, FormationTrayRadius);
            if (highlighted) PanelRect(tray, WithAlpha(Hex(0xFFF6D9), .46f), FormationTrayRadius);
            bool occupied = occupant != Empty;
            Color edge = occupied ? Ink(occupant) : extra ? Hex(0xC49B56) : highlighted ? Hex(0xB39D70) : Hex(0xCDBFA1);
            GUI.DrawTexture(tray, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                edge, occupied ? 1.6f : 1, FormationTrayRadius);
        }

        private static Color FormationWellAt(float x, float y)
        {
            float sides = Ease(Mathf.InverseLerp(.26f, .5f, Mathf.Abs(x - .5f)));
            float inset = Mathf.Max(sides * .44f, Ease(Mathf.InverseLerp(.58f, 1, y)) * .76f);
            Color floor = Color.Lerp(Hex(0xF6EFDC), Hex(0xD2BF9D), inset);
            float lowerRim = 1 - Ease(Mathf.InverseLerp(.02f, .08f, y));
            return Color.Lerp(floor, Hex(0xFFFAEC), lowerRim * .55f);
        }

        private void DrawCollectionHole()
        {
            collectionHole ??= MakeTexture(ExitArtSize, ExitArtSize, (x, y) => CollectionHoleFallbackAt(x, y, false));
            Texture(Centered(CollectionHoleCenter + new Vector2(0, 7), 29, 8), deliveryShadow, .65f);
            Texture(CollectionHoleFrame, collectionHole);
        }

        private void DrawCollectionHoleLip()
        {
            collectionHoleLip ??= MakeTexture(ExitArtSize, ExitArtSize, (x, y) => CollectionHoleFallbackAt(x, y, true));
            Texture(CollectionHoleFrame, collectionHoleLip);
        }

        private static Color CollectionHoleFallbackAt(float x, float y, bool frontLip)
        {
            Vector2 p = new(x * 2 - 1, y * 2 - 1);
            float radius = new Vector2(p.x, p.y * 1.42f).magnitude;
            float alpha = 1 - Ease(Mathf.InverseLerp(.87f, .99f, radius));
            float lower = Ease(Mathf.InverseLerp(-.20f, -.70f, p.y));
            float bevel = Ease(Mathf.InverseLerp(.72f, .92f, radius));
            float depth = Ease(Mathf.InverseLerp(.53f, -.66f, p.y));
            Color cavity = Color.Lerp(Hex(0x211D18), Hex(0x594D3F), depth);
            Color rim = Color.Lerp(Hex(0x8B7961), Hex(0xE9DBC4), lower);
            if (frontLip)
            {
                float lipDepth = CollectionHoleLipOffset * 2 / CollectionHoleFrame.height;
                float foreground = Ease(Mathf.InverseLerp(lipDepth - .22f, lipDepth - .04f, -p.y));
                alpha *= foreground * Ease(Mathf.InverseLerp(.58f, .70f, radius));
            }
            return WithAlpha(Color.Lerp(cavity, rim, bevel), alpha);
        }

        private void ReleaseArenaArt()
        {
            Release(collectionHole);
            Release(collectionHoleLip);
            Release(formationWell);
            collectionHole = collectionHoleLip = formationWell = null;
        }
    }
}
