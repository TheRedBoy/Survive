using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(RawImage), typeof(AudioSource))]
    public sealed class MenuRadio : MonoBehaviour
    {
        private static readonly int RadioPulse = Shader.PropertyToID("_RadioPulse");
        private const float BeepDuration = .18f;
        private const float FadeDuration = .18f;

        [SerializeField, Min(0)] private float _firstDelay = 2f;
        [SerializeField] private Vector2 _interval = new Vector2(9f, 16f);

        private RawImage _image;
        private Material _original;
        private Material _material;
        private AudioSource _source;
        private AudioClip _beep;
        private float _nextPulse;
        private float _fadeEnd;

        private void Awake()
        {
            _image = GetComponent<RawImage>();
            _original = _image.material;
            _material = new Material(_original);
            _source = GetComponent<AudioSource>();
            _beep = CreateBeep();
        }

        private void OnEnable()
        {
            _material.SetFloat(RadioPulse, 0f);
            _image.material = _material;
            _source.clip = _beep;
            _nextPulse = Time.unscaledTime + _firstDelay;
            _fadeEnd = 0f;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now >= _nextPulse)
            {
                _source.Play();
                _fadeEnd = now + BeepDuration + FadeDuration;
                _nextPulse = now + Random.Range(_interval.x, _interval.y);
            }

            if (_fadeEnd == 0f) return;
            _material.SetFloat(RadioPulse, Mathf.Clamp01((_fadeEnd - now) / FadeDuration));
            if (now >= _fadeEnd) _fadeEnd = 0f;
        }

        private void OnDisable()
        {
            if (_image && _image.material == _material) _image.material = _original;
            if (_source && _source.clip == _beep)
            {
                _source.Stop();
                _source.clip = null;
            }
        }

        private void OnDestroy()
        {
            Destroy(_material);
            Destroy(_beep);
        }

        private static AudioClip CreateBeep()
        {
            const int sampleRate = 22050;
            const float frequency = 1120f;
            const float peak = .085f;
            var samples = new float[Mathf.RoundToInt(sampleRate * BeepDuration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                float attack = Mathf.Clamp01(time / .008f);
                float release = Mathf.Clamp01((BeepDuration - time) / .04f);
                samples[i] = peak * attack * release * Mathf.Sin(2f * Mathf.PI * frequency * time);
            }

            var clip = AudioClip.Create("Radio cue", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
