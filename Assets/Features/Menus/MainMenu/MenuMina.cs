using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(MenuBackdrop))]
    public sealed class MenuMina : MonoBehaviour
    {
        private static readonly int Pose = Shader.PropertyToID("_MinaPose");
        private static readonly int Face = Shader.PropertyToID("_MinaFace");
        private static readonly int Hands = Shader.PropertyToID("_MinaHands");

        [SerializeField, Min(1f)] private float _breathSeconds = 2.4f;
        [SerializeField, Min(0f)] private float _firstBlink = 1.8f;
        [SerializeField] private Vector2 _blinkInterval = new Vector2(3f, 7f);
        [SerializeField] private Vector2 _glanceInterval = new Vector2(6f, 11f);
        [SerializeField] private Vector2 _gripInterval = new Vector2(9f, 16f);
        [SerializeField] private Vector2 _mapFlexInterval = new Vector2(7f, 13f);

        private readonly System.Random _random = new System.Random();
        private MenuBackdrop _backdrop;
        private float _start;
        private float _blink;
        private float _glance;
        private float _grip;
        private float _mapFlex;
        private bool _secondBlink;
        private Vector2 _target;

        private void Awake() => _backdrop = GetComponent<MenuBackdrop>();

        private void OnEnable()
        {
            _start = Time.unscaledTime;
            _blink = _firstBlink;
            _secondBlink = false;
            _glance = 3.2f;
            _target = new Vector2(2f, -.8f);
            _grip = 5.75f;
            _mapFlex = 1.15f;
        }

        private void Update()
        {
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;

            float t = Time.unscaledTime - _start;
            if (t >= _blink + .27f)
            {
                _secondBlink = !_secondBlink && _random.NextDouble() < .15;
                _blink = _secondBlink ? t + .12f : t + Interval(_blinkInterval, .27f);
            }
            if (t >= _glance + 1.15f)
            {
                _glance = t + Interval(_glanceInterval, 1.15f);
                _target = _random.Next(2) == 0 ? new Vector2(-1f, 2f) : new Vector2(2f, -.8f);
            }
            if (t >= _grip + 1.45f)
                _grip = t + Interval(_gripInterval, 1.45f);
            if (t >= _mapFlex + 1.45f)
                _mapFlex = t + Interval(_mapFlexInterval, 1.45f);

            // The eyes lead a small turn of the head, then return to the broadcast.
            Vector2 gaze = _target * Pulse(t - _glance, .09f, .68f, .8f);
            float attention = Pulse(t - _glance - .08f, .32f, .65f, 1.07f);
            float grip = Pulse(t - _grip, .36f, .67f, 1.45f);
            float blink = Pulse(t - _blink, .07f, .14f, .27f);

            // Tighten the fingers before lifting the mic. The map hand flexes independently.
            float squeeze = Pulse(t - _grip + .16f, .26f, .56f, 1.42f);
            float index = Pulse(t - _mapFlex, .38f, .57f, 1.15f);
            float middle = Pulse(t - _mapFlex - .18f, .44f, .62f, 1.27f);
            _backdrop.RuntimeMaterial.SetVector(Pose, new Vector4(Breath(t), Breath(t - .14f), grip, attention));
            _backdrop.RuntimeMaterial.SetVector(Face, new Vector4(blink, gaze.x, gaze.y, 0f));
            _backdrop.RuntimeMaterial.SetVector(Hands, new Vector4(squeeze, index, middle, 0f));
        }

        private float Breath(float seconds)
        {
            // Vary the pace continuously so the trailing cloth follows the same inhale.
            float cycle = Mathf.Max(0f, seconds) / _breathSeconds;
            float phase = cycle + .04f * Mathf.Sin(cycle * 3.4f) - .035f * Mathf.Sin(cycle * 1.9f);
            float depth = .92f + .08f * Mathf.Sin(cycle * 2.2f);
            return depth * Pulse(phase % 1f, .37f, .41f, 1f);
        }

        private float Interval(Vector2 range, float elapsed) =>
            Mathf.Max(0f, Mathf.Lerp(range.x, range.y, (float)_random.NextDouble()) - elapsed);

        private static float Pulse(float time, float peak, float release, float end) =>
            time < peak ? Mathf.SmoothStep(0f, 1f, time / peak)
                        : Mathf.SmoothStep(1f, 0f, (time - release) / (end - release));

        private void OnDisable()
        {
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;
            _backdrop.RuntimeMaterial.SetVector(Pose, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Face, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Hands, Vector4.zero);
        }
    }
}
