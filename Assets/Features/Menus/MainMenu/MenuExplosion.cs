using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(MenuBackdrop))]
    public sealed class MenuExplosion : MonoBehaviour
    {
        private static readonly int Blast = Shader.PropertyToID("_Blast");
        private static readonly int BlastAftermath = Shader.PropertyToID("_BlastAftermath");

        [SerializeField] private MenuMina _mina;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = .63f;
        [SerializeField, Range(0f, 1f)] private float _broadcastVolume = .30f;
        [SerializeField, Range(10f, 22000f)] private float _cutoffHz = 2200f;
        [Header("Timing (seconds)")]
        [SerializeField] private Vector2 _firstDelay = new Vector2(10f, 16f);
        [SerializeField] private Vector2 _interval = new Vector2(25f, 50f);
        [SerializeField, Min(0f)] private float _onset = .16f;
        [SerializeField, Min(.01f)] private float _shakeDuration = 1.1f;
        [SerializeField, Min(.01f)] private float _reboundDelay = .24f;
        [SerializeField, Min(.01f)] private float _powerDipDuration = .15f;
        [SerializeField, Min(.01f)] private float _dustDuration = 2.4f;
        [SerializeField, Min(0f)] private float _rattleDelay = .045f;
        [SerializeField, Min(0f)] private float _flinchDelay = .09f;
        [SerializeField, Min(.01f)] private float _flinchRise = .085f;
        [SerializeField, Min(.01f)] private float _recovery = .67f;

        [Header("Motion in artwork pixels")]
        [SerializeField] private Vector2 _shakePixels = new Vector2(5f, 6f);
        [SerializeField, Min(0f)] private float _rattlePixels = 4f;
        [SerializeField, Range(0f, 1f)] private float _reboundStrength = .55f;

        private MenuBackdrop _backdrop;
        private AudioSource _source;
        private AudioLowPassFilter _filter;
        private float _appliedCutoff;
        private float _next;
        private float _dustSeed;
        private bool _moving;

        private float TargetVolume => _mina && _mina.IsBroadcasting
            ? Mathf.Min(_volume, _broadcastVolume) : _volume;

        public void Configure(MenuMina mina, AudioClip clip)
        {
            _mina = mina;
            _clip = clip;
        }

        private void Awake()
        {
            _backdrop = GetComponent<MenuBackdrop>();
            var child = new GameObject("Explosion");
            child.transform.SetParent(transform, false);
            _source = child.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _filter = child.AddComponent<AudioLowPassFilter>();
            ApplyCutoff();
        }

        private void ApplyCutoff()
        {
            if (_appliedCutoff == _cutoffHz) return;
            _filter.cutoffFrequency = _cutoffHz;
            _appliedCutoff = _cutoffHz;
        }

        private void OnEnable() => _next = Time.unscaledTime + Random.Range(_firstDelay.x, _firstDelay.y);

        public void Trigger()
        {
            if (!isActiveAndEnabled || !_clip) return;
            SetBlast(Vector4.zero, Vector4.zero);
            _dustSeed = Random.value;
            _source.clip = _clip;
            _source.volume = TargetVolume;
            _source.Play();
            _moving = true;
            _next = Time.unscaledTime + Random.Range(_interval.x, _interval.y);
        }

        private void LateUpdate()
        {
            ApplyCutoff();
            if (!_source.isPlaying)
            {
                if (_moving) SetBlast(Vector4.zero, Vector4.zero);
                _moving = false;
                if (Time.unscaledTime >= _next) Trigger();
                return;
            }

            _source.volume = Mathf.MoveTowards(_source.volume, TargetVolume, 2f * Time.unscaledDeltaTime);
            if (!_moving) return;

            float t = (float)_source.timeSamples / _source.clip.frequency - _onset;
            if (t <= 0f) return;
            float reaction = t - _flinchDelay;
            float flinch = Mathf.SmoothStep(0f, 1f, reaction / _flinchRise)
                * Mathf.SmoothStep(1f, 0f, (reaction - _flinchRise) / _recovery);
            // Camera and loose objects oscillate at different frequencies in artwork pixels.
            var motion = new Vector4(_shakePixels.x * Shake(t, 6f), -_shakePixels.y * Shake(t, 8f),
                _rattlePixels * Shake(t - _rattleDelay, 11f), flinch);
            float dip = Mathf.Max(PowerDip(t), PowerDip(t - _reboundDelay));
            var aftermath = t < _dustDuration || dip > 0f
                ? new Vector4(dip, Mathf.Clamp01(t / _dustDuration), _dustSeed, 0f)
                : Vector4.zero;
            SetBlast(motion, aftermath);
            _moving = t < _shakeDuration + _rattleDelay || reaction < _flinchRise + _recovery
                || t < _dustDuration || t < _reboundDelay + _powerDipDuration;
        }

        private float PowerDip(float seconds)
        {
            if (seconds <= 0f || seconds >= _powerDipDuration) return 0f;
            float progress = seconds / _powerDipDuration;
            return Mathf.SmoothStep(0f, 1f, progress * 6f)
                * Mathf.SmoothStep(1f, 0f, (progress - .5f) * 2f);
        }

        private float Shake(float seconds, float hz)
        {
            if (seconds <= 0f || seconds >= _shakeDuration) return 0f;
            float remaining = 1f - seconds / _shakeDuration;
            float wave = Mathf.Sin(2f * Mathf.PI * hz * seconds);
            float rebound = seconds - _reboundDelay;
            if (rebound > 0f)
                wave -= _reboundStrength * Mathf.Sin(2f * Mathf.PI * (hz + 2f) * rebound);
            return remaining * remaining * remaining * wave;
        }

        private void SetBlast(Vector4 value, Vector4 aftermath)
        {
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;
            _backdrop.RuntimeMaterial.SetVector(Blast, value);
            _backdrop.RuntimeMaterial.SetVector(BlastAftermath, aftermath);
        }

        private void OnDisable()
        {
            if (_source) _source.Stop();
            _moving = false;
            SetBlast(Vector4.zero, Vector4.zero);
        }
    }
}
