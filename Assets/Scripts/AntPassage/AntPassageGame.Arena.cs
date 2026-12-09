using UnityEngine;

namespace SaucerAnts
{
    public sealed partial class AntPassageGame
    {
        private const float CollectionHoleLipOffset = 8.5f;
        private static readonly Vector2 CollectionHoleCenter = new(195, 305 + BoardTopShift);
        private static readonly Rect CollectionHoleFrame = Centered(CollectionHoleCenter, 35, 35);
        private static readonly Rect ArenaPanel = new(12, ArenaTop, 366, ArenaBottom - ArenaTop);
        private Texture2D collectionHole, collectionHoleLip;

        private void DrawArenaSurface()
        {
            GUI.DrawTexture(ArenaPanel, arenaSurface, ScaleMode.StretchToFill, true, 0, Color.white, 0, 13);
            DrawGardenLight(ArenaPanel);
            Stroke(ArenaPanel, Hex(0xE3DED2), 13);
        }

        private void DrawCollectionHole()
        {
            collectionHole ??= MakeTexture(ExitArtSize, ExitArtSize, (x, y) => CollectionHoleFallbackAt(x, y, false));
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
            Color cavity = Color.Lerp(Hex(0x292929), Hex(0x6D6D6D), depth);
            Color rim = Color.Lerp(Hex(0x777777), Hex(0xDDDDDD), lower);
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
            collectionHole = collectionHoleLip = null;
        }
    }
}
