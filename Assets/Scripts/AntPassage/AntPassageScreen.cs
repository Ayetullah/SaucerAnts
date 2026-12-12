using System;
using UnityEngine;

namespace SaucerAnts
{
    internal enum GameView { Splash, Menu, Levels, Transition, Play, Pause, Finale }

    internal readonly struct AntPassageScreen
    {
        private readonly Action draw;
        private readonly Action<float> advance;
        private readonly Func<Vector2, Vector2, bool> tap;
        private readonly Func<bool, bool, bool> keys;

        internal AntPassageScreen(Action draw, Action<float> advance = null, Func<Vector2, Vector2, bool> tap = null,
            Func<bool, bool, bool> keys = null)
        {
            this.draw = draw;
            this.advance = advance;
            this.tap = tap;
            this.keys = keys;
        }

        internal void Draw() => draw();
        internal void Advance(float delta) => advance?.Invoke(delta);
        internal bool Tap(Vector2 first, Vector2 last) => tap?.Invoke(first, last) ?? true;
        internal bool Keys(bool confirm, bool back) => keys?.Invoke(confirm, back) ?? true;
    }
}
