using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public sealed class MenuStreetAmbience : MonoBehaviour
    {
        [SerializeField] private MenuBroadcast _broadcast;
        [SerializeField] private MenuAudioConfig _config;
        [SerializeField, Range(0f, 1f)] private float _volume = .65f;
        [SerializeField, Range(0f, 1f)] private float _broadcastVolume = .36f;
        [SerializeField, Range(10f, 22000f)] private float _cutoffHz = 1800f;
        [SerializeField, Min(.01f)] private float _duckSeconds = .15f;
        [SerializeField, Min(.01f)] private float _fadeSeconds = .75f;

        private AudioSource _street;
        private AudioLowPassFilter _filter;
        private float _appliedCutoff;
        private float _level;

        public void Configure(MenuBroadcast broadcast, MenuAudioConfig config)
        {
            _broadcast = broadcast;
            _config = config;
        }

        private void Awake()
        {
            _street = GetComponent<AudioSource>();
            _filter = GetComponent<AudioLowPassFilter>();
            ApplyCutoff();
        }

        private void ApplyCutoff()
        {
            if (_appliedCutoff == _cutoffHz) return;
            _filter.cutoffFrequency = _cutoffHz;
            _appliedCutoff = _cutoffHz;
        }

        private void OnEnable()
        {
            if (!_config || !_config.Street) return;
            _street.clip = _config.Street;
            _level = _volume;
            _street.volume = 0f;
            _street.Play();
        }

        private void LateUpdate()
        {
            ApplyCutoff();
            if (!_street.clip) return;
            bool duck = _broadcast && _broadcast.IsBroadcasting;
            float target = duck ? Mathf.Min(_broadcastVolume, _volume) : _volume;
            float seconds = target < _level ? _duckSeconds : _fadeSeconds;
            _level = Mathf.MoveTowards(_level, target, _volume * Time.unscaledDeltaTime / seconds);
            // The recording ends in silence and starts on a burst. Soften every wrap.
            float elapsed = (float)_street.timeSamples / _street.clip.frequency;
            _street.volume = _level * Mathf.SmoothStep(0f, 1f, elapsed / _fadeSeconds);
        }

        private void OnDisable()
        {
            if (_street) _street.Stop();
        }
    }
}
