using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(MenuBackdrop))]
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

        private MenuBackdrop _backdrop;
        private float _start;

        private void Awake() => _backdrop = GetComponent<MenuBackdrop>();

        private void OnEnable() => _start = Time.unscaledTime + _firstDelay;

        private void Update()
        {
            float elapsed = Time.unscaledTime - _start;
            if (elapsed < 0f || !_backdrop || !_backdrop.RuntimeMaterial) return;

            _backdrop.RuntimeMaterial.SetFloat(PowerDip, Dip.Evaluate(elapsed));
            if (elapsed >= Duration)
            {
                float interval = Mathf.Max(Duration, Random.Range(_interval.x, _interval.y));
                // Keep the intended cadence unless the next dip was missed while suspended.
                _start = (elapsed >= interval ? Time.unscaledTime : _start) + interval;
            }
        }

        private void OnDisable()
        {
            if (_backdrop && _backdrop.RuntimeMaterial)
                _backdrop.RuntimeMaterial.SetFloat(PowerDip, 0f);
        }
    }
}
