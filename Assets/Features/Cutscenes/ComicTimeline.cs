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
        [Header("Impact shake")]
        [SerializeField, Min(0)] private double _shakeStart;
        [SerializeField, Min(0)] private double _shakeDuration;
        [SerializeField, Min(0), Tooltip("Seconds from shake start to peak impact.")]
        private double _shakeRise;
        [SerializeField, Min(0), Tooltip("Peak displacement in page pixels.")]
        private float _shakeAmplitude;
        [SerializeField, Min(0), Tooltip("Vertical vibration frequency in Hz.")]
        private float _shakeFrequency;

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

        public static ComicTimeline OpeningPage2(double duration) => new ComicTimeline
        {
            _shots = new[]
            {
                new Shot(0, 672, 350, 1.10f, 0),
                new Shot(4.40, 672, 340, 1.15f, 0),
                new Shot(4.84, 997, 560, 2f, 1),
                new Shot(18.11, 1003, 561, 2.06f, 1),
                new Shot(18.59, 348, 560, 2.01f, 2),
                new Shot(22.80, 343, 562, 2.06f, 2),
                new Shot(duration, 672, 378, 1f, -1)
            },
            _shakeStart = 2.20,
            _shakeDuration = 1.35,
            _shakeRise = .22475, // Master audio peaks at 2.42475 seconds.
            _shakeAmplitude = 11,
            _shakeFrequency = 8
        };

        public static ComicTimeline OpeningPage3(double duration) => new ComicTimeline
        {
            _shots = new[]
            {
                new Shot(0, 672, 202, 1.14f, 0),
                new Shot(4.65, 646, 208, 1.22f, 0),
                new Shot(5.15, 998, 560, 1.98f, 1),
                new Shot(10.05, 1004, 558, 2.06f, 1),
                new Shot(10.50, 346, 560, 1.98f, 2),
                new Shot(17.50, 340, 560, 2.06f, 2),
                new Shot(duration, 672, 378, 1f, -1)
            },
            _shakeStart = 10.20,
            _shakeDuration = 1.45,
            _shakeRise = .72088, // Master audio collapse peaks at 10.92088 seconds (sample 262,101).
            _shakeAmplitude = 12,
            _shakeFrequency = 8
        };

        public Vector2 ShakeAt(double time)
        {
            double elapsed = time - _shakeStart;
            if (_shakeAmplitude <= 0 || elapsed <= 0 || elapsed >= _shakeDuration)
                return Vector2.zero;

            double sincePeak = elapsed - _shakeRise;
            float envelope = sincePeak < 0
                ? Mathf.SmoothStep(0, 1, (float)(elapsed / _shakeRise))
                : 1 - (float)(sincePeak / (_shakeDuration - _shakeRise));
            if (sincePeak >= 0) envelope *= envelope;

            // Both axes crest at impact, then drift apart at different frequencies.
            float phase = (float)sincePeak * (2 * Mathf.PI * _shakeFrequency);
            var motion = new Vector2(.6f * Mathf.Cos(.73f * phase), .8f * Mathf.Cos(phase));
            return motion * (_shakeAmplitude * envelope);
        }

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

        public static OverlayTiming Speech(double start, double fadeOutStart, double fadeOutDuration) =>
            new OverlayTiming
            {
                Start = start, _entranceDuration = .14,
                _fadeOutStart = fadeOutStart, _fadeOutDuration = fadeOutDuration
            };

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
