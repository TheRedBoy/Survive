using System;
using UnityEngine;

namespace Survive.Cutscenes
{
    [Serializable]
    public sealed class ComicTimeline
    {
        [Serializable]
        private struct Shot
        {
            public double Time;
            [Tooltip("Page pixels from the top left (X, Y), followed by zoom (Z).")]
            public Vector3 Camera;
            [Tooltip("Zero-based panel index, or -1 to light the whole page.")]
            public int Panel;

            public Shot(double time, float x, float y, float zoom, int panel)
            {
                Time = time;
                Camera = new Vector3(x, y, zoom);
                Panel = panel;
            }

            public bool IsLit(int panel) => Panel < 0 || Panel == panel;
        }

        [SerializeField, Range(0, 1)] private float _maxDim = 0.34f;
        [SerializeField, Tooltip("Ordered by increasing time in seconds.")]
        private Shot[] _shots;

        public static ComicTimeline OpeningPage1() => new ComicTimeline
        {
            _shots = new[]
            {
                new Shot(0, 802, 235, 1.24f, 0),
                new Shot(3.40, 818, 225, 1.35f, 0),
                new Shot(3.85, 888, 500, 1.48f, 1),
                new Shot(10.12, 906, 510, 1.54f, 1),
                new Shot(10.55, 456, 500, 1.48f, 2),
                new Shot(16.85, 441, 508, 1.53f, 2),
                new Shot(17.35, 672, 378, 1f, -1)
            }
        };

        public Vector3 CameraAt(double time)
        {
            float blend = Sample(time, out Shot from, out Shot to);
            return Vector3.Lerp(from.Camera, to.Camera, blend);
        }

        public float Dim(int panel, double time)
        {
            float blend = Sample(time, out Shot from, out Shot to);
            return Mathf.Lerp(from.IsLit(panel) ? 0 : _maxDim, to.IsLit(panel) ? 0 : _maxDim, blend);
        }

        private float Sample(double time, out Shot from, out Shot to)
        {
            int index = 0;
            while (index + 1 < _shots.Length && time >= _shots[index + 1].Time)
                index++;

            from = _shots[index];
            to = index + 1 < _shots.Length ? _shots[index + 1] : from;
            if (time <= from.Time || from.Time == to.Time)
                return 0;

            double t = (time - from.Time) / (to.Time - from.Time);
            // Use quintic easing across panels and cubic easing within a panel.
            return from.Panel == to.Panel
                ? (float)(t * t * (3 - 2 * t))
                : (float)(t * t * t * (t * (6 * t - 15) + 10));
        }
    }

    [Serializable]
    public sealed class OverlayTiming
    {
        public double Start;
        [SerializeField] private double _entranceDuration = 0.20;
        [SerializeField] private float _initialScale = 0.84f;
        [SerializeField] private float _initialOffsetY;
        [SerializeField] private double _fadeOutStart;
        [SerializeField] private double _fadeOutDuration;
        [SerializeField] private double _returnStart;
        [SerializeField] private double _returnDuration;

        public static OverlayTiming OpeningPage1(int panel)
        {
            switch (panel)
            {
                case 0:
                    return new OverlayTiming
                    {
                        Start = 0.18, _entranceDuration = 0.64, _initialScale = 1, _initialOffsetY = -4
                    };
                case 1:
                    return new OverlayTiming
                    {
                        Start = 3.65, _fadeOutStart = 10.12, _fadeOutDuration = 0.30,
                        _returnStart = 16.85, _returnDuration = 0.35
                    };
                case 2:
                    return new OverlayTiming { Start = 10.41 };
                default:
                    throw new ArgumentOutOfRangeException(nameof(panel));
            }
        }

        public float Alpha(double time)
        {
            if (_fadeOutDuration <= 0 || time < _fadeOutStart)
                return Mathf.SmoothStep(0, 1, Entrance(time));
            if (_returnDuration > 0 && time >= _returnStart)
                return Mathf.SmoothStep(0, 1, (float)((time - _returnStart) / _returnDuration));
            return Mathf.SmoothStep(1, 0, (float)((time - _fadeOutStart) / _fadeOutDuration));
        }

        public float Scale(double time)
        {
            float t = Entrance(time) - 1;
            const float overshoot = 0.85f;
            float easeOutBack = 1 + t * t * ((1 + overshoot) * t + overshoot);
            return Mathf.LerpUnclamped(_initialScale, 1, easeOutBack);
        }

        public float OffsetY(double time) => Mathf.SmoothStep(_initialOffsetY, 0, Entrance(time));

        private float Entrance(double time)
        {
            if (time < Start)
                return 0;
            return _entranceDuration <= 0 ? 1 : Mathf.Clamp01((float)((time - Start) / _entranceDuration));
        }
    }
}
