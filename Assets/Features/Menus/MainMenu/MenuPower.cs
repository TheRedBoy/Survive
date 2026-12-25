using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(MenuRadio))]
    public sealed class MenuPower : MonoBehaviour
    {
        private static readonly int PowerDip = Shader.PropertyToID("_PowerDip");
        private const float Duration = 1.2f;
        private static readonly AnimationCurve Dip = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(.15f, .65f),
            new Keyframe(.3f, .18f),
            new Keyframe(.46f, 1f),
            new Keyframe(Duration, 0f));

        [SerializeField, Min(0)] private float _firstDelay = 5f;
        [SerializeField] private Vector2 _interval = new Vector2(14f, 28f);

        private MenuRadio _radio;
        private float _start;

        private void Awake() => _radio = GetComponent<MenuRadio>();

        private void OnEnable() => _start = Time.unscaledTime + _firstDelay;

        private void Update()
        {
            float elapsed = Time.unscaledTime - _start;
            if (elapsed < 0f || !_radio || !_radio.RuntimeMaterial) return;

            _radio.RuntimeMaterial.SetFloat(PowerDip, Dip.Evaluate(elapsed));
            if (elapsed >= Duration)
                _start += Random.Range(_interval.x, _interval.y);
        }

        private void OnDisable()
        {
            if (_radio && _radio.RuntimeMaterial)
                _radio.RuntimeMaterial.SetFloat(PowerDip, 0f);
        }
    }
}
