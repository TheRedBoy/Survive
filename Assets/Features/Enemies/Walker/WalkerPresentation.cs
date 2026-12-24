using UnityEngine;

namespace Survive.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ZombieMovement))]
    public sealed class WalkerPresentation : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual;
        [SerializeField, Min(0.01f)] private float _stepDistance = 0.65f;
        [SerializeField, Min(0f)] private float _stepLift = 0.045f;
        [SerializeField, Min(0f)] private float _stepLean = 3f;
        [SerializeField, Min(0.01f)] private float _strikeDuration = 0.28f;
        [SerializeField, Min(0f)] private float _strikeReach = 0.22f;
        [SerializeField, Min(0f)] private float _strikeLean = 12f;
        [SerializeField, Min(0.01f)] private float _deathDuration = 0.45f;
        [SerializeField, Min(0f)] private float _deathLean = 82f;

        private ZombieMovement _movement;
        private Transform _visualTransform;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Color _restColor;
        private Vector3 _lastPosition;
        private float _stepProgress;
        private float _strikeElapsed;
        private float _deathElapsed;
        private bool _striking;
        private bool _dying;

        public float DeathDuration => _deathDuration;

        private void Awake()
        {
            if (_visual == null)
            {
                return;
            }

            _movement = GetComponent<ZombieMovement>();
            _visualTransform = _visual.transform;
            _restPosition = _visualTransform.localPosition;
            _restRotation = _visualTransform.localRotation;
            _restColor = _visual.color;
        }

        private void OnEnable()
        {
            if (_visualTransform == null)
            {
                return;
            }

            // The supplied artwork faces right. Mirror only its renderer on the leftbound lane.
            _visual.flipX = true;
            _lastPosition = transform.position;
            _stepProgress = 0f;
            _striking = false;
            _dying = false;
            _visual.color = _restColor;
            SetPose(Vector3.zero, 0f);
        }

        public void PlayStrike()
        {
            if (_visualTransform == null || _dying || !_movement.HasArrived)
            {
                return;
            }

            _strikeElapsed = 0f;
            _striking = true;
        }

        public void PlayDeath()
        {
            if (_visualTransform == null || _dying)
            {
                return;
            }

            _deathElapsed = 0f;
            _dying = true;
        }

        private void LateUpdate()
        {
            if (_visualTransform == null)
            {
                return;
            }

            Vector3 position = transform.position;
            float distance = Vector2.Distance(position, _lastPosition);
            _lastPosition = position;

            if (_dying)
            {
                _deathElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(_deathElapsed / _deathDuration);
                SetPose(Vector3.zero, -_deathLean * Mathf.SmoothStep(0f, 1f, progress));
                Color color = _restColor;
                color.a *= 1f - progress * progress;
                _visual.color = color;
                return;
            }

            if (_striking)
            {
                _strikeElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(_strikeElapsed / _strikeDuration);
                float lunge = Mathf.Sin(progress * Mathf.PI);
                SetPose(Vector3.left * (_strikeReach * lunge), _strikeLean * lunge);
                _striking = progress < 1f;
                return;
            }

            if (_movement.HasArrived || distance <= 0f)
            {
                SetPose(Vector3.zero, 0f);
                return;
            }

            _stepProgress = Mathf.Repeat(_stepProgress + distance / _stepDistance, 1f);
            float sway = Mathf.Sin(_stepProgress * 2f * Mathf.PI);
            SetPose(Vector3.up * (_stepLift * Mathf.Abs(sway)), _stepLean * sway);
        }

        private void SetPose(Vector3 offset, float angle)
        {
            _visualTransform.localPosition = _restPosition + offset;
            _visualTransform.localRotation = _restRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
