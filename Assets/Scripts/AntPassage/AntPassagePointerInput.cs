using System;
using System.Collections.Generic;
using UnityEngine;

namespace SaucerAnts
{
    internal sealed class AntPassagePointerInput
    {
        private readonly Func<Vector2, Vector2> toDesign;
        private readonly Func<Vector2, bool> begin;
        private readonly Action<Vector2> track;
        private readonly Action<Vector2, Vector2> activate;
        private readonly Action end;
        private readonly Func<Vector2?> desktopPress;
        private readonly Dictionary<int, Vector2> touchPresses = new();
        private int previewFinger = -1;

        internal AntPassagePointerInput(Func<Vector2, Vector2> toDesign, Func<Vector2, bool> begin,
            Action<Vector2> track, Action<Vector2, Vector2> activate, Action end, Func<Vector2?> desktopPress)
        {
            this.toDesign = toDesign;
            this.begin = begin;
            this.track = track;
            this.activate = activate;
            this.end = end;
            this.desktopPress = desktopPress;
        }

        internal bool Poll()
        {
            int touchCount = Input.touchCount;
            if (touchCount > 0)
            {
                for (int i = 0; i < touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    TrackTouch(touch.fingerId, touch.phase, toDesign(touch.position));
                }
                return true;
            }
            if (Application.isMobilePlatform) return true;

            Vector2 cursor = toDesign(Input.mousePosition);
            if (Input.GetMouseButtonDown(0)) begin(cursor);
            if (Input.GetMouseButton(0)) track(cursor);
            if (Input.GetMouseButtonUp(0))
            {
                if (desktopPress() is Vector2 start) activate(start, cursor);
                end();
            }
            return false;
        }

        internal void TrackTouch(int finger, TouchPhase phase, Vector2 point)
        {
            if (phase == TouchPhase.Began && begin(point))
            {
                touchPresses[finger] = point;
                previewFinger = finger;
            }
            if (!touchPresses.TryGetValue(finger, out Vector2 start)) return;
            if (phase == TouchPhase.Ended) activate(start, point);
            if (phase is TouchPhase.Ended or TouchPhase.Canceled)
            {
                touchPresses.Remove(finger);
                if (finger == previewFinger) end();
            }
            else if (finger == previewFinger) track(point);
        }

        internal void ClearTouches() => touchPresses.Clear();
        internal void ClearPreview() => previewFinger = -1;
    }
}
