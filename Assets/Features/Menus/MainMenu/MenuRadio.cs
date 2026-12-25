using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(RawImage))]
    public sealed class MenuRadio : MonoBehaviour
    {
        private static readonly int RadioPulse = Shader.PropertyToID("_RadioPulse");
        private const float HoldDuration = .18f;
        private const float FadeDuration = .18f;

        [SerializeField, Min(0)] private float _firstDelay = .6f;
        [SerializeField] private Vector2 _interval = new Vector2(1f, 3f);

        private RawImage _image;
        private Material _original;
        private Material _material;
        private float _nextPulse;
        private float _fadeEnd;

        internal Material RuntimeMaterial => _material;

        private void Awake()
        {
            _image = GetComponent<RawImage>();
            _original = _image.material;
            _material = new Material(_original);
        }

        private void OnEnable()
        {
            _material.SetFloat(RadioPulse, 0f);
            _image.material = _material;
            _nextPulse = Time.unscaledTime + _firstDelay;
            _fadeEnd = 0f;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now >= _nextPulse)
            {
                _fadeEnd = now + HoldDuration + FadeDuration;
                _nextPulse = now + Random.Range(_interval.x, _interval.y);
            }

            if (_fadeEnd == 0f) return;
            _material.SetFloat(RadioPulse, Mathf.Clamp01((_fadeEnd - now) / FadeDuration));
            if (now >= _fadeEnd) _fadeEnd = 0f;
        }

        private void OnDisable()
        {
            if (_image && _image.material == _material) _image.material = _original;
        }

        private void OnDestroy()
        {
            Destroy(_material);
        }
    }
}
