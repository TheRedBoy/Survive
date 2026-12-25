using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(MenuBackdrop))]
    public sealed class MenuRadio : MonoBehaviour
    {
        private static readonly int RadioPulse = Shader.PropertyToID("_RadioPulse");
        private const float HoldDuration = .18f;
        private const float FadeDuration = .18f;

        [SerializeField, Min(0)] private float _firstDelay = .6f;
        [SerializeField] private Vector2 _interval = new Vector2(1f, 3f);

        private MenuBackdrop _backdrop;
        private float _nextPulse;
        private float _fadeEnd;

        private void Awake() => _backdrop = GetComponent<MenuBackdrop>();

        private void OnEnable()
        {
            _nextPulse = Time.unscaledTime + _firstDelay;
            _fadeEnd = 0f;
        }

        private void Update()
        {
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;
            float now = Time.unscaledTime;
            if (now >= _nextPulse)
            {
                _fadeEnd = now + HoldDuration + FadeDuration;
                _nextPulse = now + Random.Range(_interval.x, _interval.y);
            }

            if (_fadeEnd == 0f) return;
            _backdrop.RuntimeMaterial.SetFloat(RadioPulse, Mathf.Clamp01((_fadeEnd - now) / FadeDuration));
            if (now >= _fadeEnd) _fadeEnd = 0f;
        }

        private void OnDisable()
        {
            if (_backdrop && _backdrop.RuntimeMaterial)
                _backdrop.RuntimeMaterial.SetFloat(RadioPulse, 0f);
        }
    }
}
