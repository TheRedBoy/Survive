using UnityEngine;

namespace Survive.Enemies
{
    [DisallowMultipleComponent]
    // Advance the previous pose before FirstWaveCombat sets this tick's wind-up or impact.
    [DefaultExecutionOrder(-1)]
    [RequireComponent(typeof(ZombieMovement))]
    public sealed class WalkerPresentation : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual;
        [SerializeField] private EnemyAnimationSet _animationSet;
        [SerializeField, Min(0.01f)] private float _fadeDuration = 0.2f;

        [Header("Procedural fallback")]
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
        private Sprite _restSprite;
        private Sprite _fallbackSprite;
        private float _lastDistance;
        private float _stepProgress;
        private float _walkDistance;
        private float _strikeElapsed;
        private float? _strikeTargetX;
        private float _deathElapsed;
        private bool _striking;
        private bool _dying;

        public SpriteRenderer Visual => _visual;
        public float DeathDuration => _animationSet != null && _animationSet.DeathDuration > 0f
            ? _animationSet.DeathDuration + _fadeDuration : _deathDuration;

        private void Awake()
        {
            if (_visual == null)
                return;

            _movement = GetComponent<ZombieMovement>();
            _visualTransform = _visual.transform;
            _restPosition = _visualTransform.localPosition;
            _restRotation = _visualTransform.localRotation;
            _restColor = _visual.color;
            _fallbackSprite = _animationSet?.FallbackSprite ?? _visual.sprite;
            _restSprite = _animationSet?.Walk(0f) ?? _fallbackSprite;
        }

        private void OnEnable()
        {
            if (_visualTransform == null)
                return;

            _visual.flipX = _animationSet == null || _animationSet.FacesRight;
            _lastDistance = _movement.DistanceWalked;
            _walkDistance = 0f;
            _stepProgress = 0f;
            _striking = false;
            _dying = false;
            _visual.color = _restColor;
            ShowFrame(_restSprite);
        }

        // An empty override keeps the Walker prefab's own animation and rest pose.
        public void UseModel(Sprite model, EnemyAnimationSet animationSet = null)
        {
            Sprite rest = animationSet?.FallbackSprite ?? model ?? animationSet?.Walk(0f);
            if (!rest || !_visual)
                return;

            _animationSet = animationSet;
            _restSprite = _fallbackSprite = rest;
            _visual.flipX = animationSet == null || animationSet.FacesRight;
            ShowFrame(rest);
        }

        public void SetStrikeTarget(float? worldX) => _strikeTargetX = worldX;

        public void PrepareStrike(float secondsToImpact)
        {
            if (_dying || _visualTransform == null || _animationSet == null)
                return;

            float elapsed = _animationSet.AttackWindup - secondsToImpact;
            if (elapsed < 0f || secondsToImpact <= 0f)
                return;

            ShowAttackFrame(_animationSet.Attack(elapsed), elapsed);
        }

        public void PlayStrike()
        {
            if (_visualTransform == null || _dying || !_movement.HasArrived)
                return;

            _strikeElapsed = _animationSet?.AttackWindup ?? 0f;
            _striking = true;
            ShowStrike();
        }

        public void PlayDeath()
        {
            if (_visualTransform == null || _dying)
                return;

            _deathElapsed = 0f;
            _dying = true;
            _striking = false;
            ShowDeath();
        }

        private void LateUpdate() => Advance(Time.deltaTime);

        private void Advance(float seconds)
        {
            if (_visualTransform == null)
                return;

            if (_dying)
            {
                _deathElapsed += seconds;
                ShowDeath();
                return;
            }

            float distance = _movement.DistanceWalked - _lastDistance;
            _lastDistance = _movement.DistanceWalked;
            if (_striking)
            {
                _strikeElapsed += seconds;
                ShowStrike();
                return;
            }

            if (_movement.HasArrived)
            {
                _walkDistance = 0f;
                ShowFrame(_restSprite);
                return;
            }

            if (distance <= 0f)
                return;

            _walkDistance += distance;
            float scale = Mathf.Abs(_visualTransform.lossyScale.x);
            Sprite frame = _animationSet?.Walk(_walkDistance / Mathf.Max(scale, 0.01f));
            if (frame != null)
            {
                ShowFrame(frame);
                return;
            }

            _stepProgress = Mathf.Repeat(_stepProgress + distance / _stepDistance, 1f);
            float sway = Mathf.Sin(_stepProgress * 2f * Mathf.PI);
            SetPose(Vector3.up * (_stepLift * Mathf.Abs(sway)), _stepLean * sway);
        }

        private void ShowStrike()
        {
            float duration = _animationSet?.AttackDuration ?? 0f;
            if (_strikeElapsed >= (duration > 0f ? duration : _strikeDuration))
            {
                _striking = false;
                ShowFrame(_restSprite);
                return;
            }

            Sprite frame = _animationSet?.Attack(_strikeElapsed);
            if (frame != null)
            {
                ShowAttackFrame(frame, _strikeElapsed);
                return;
            }

            _visual.sprite = _fallbackSprite;
            float lunge = Mathf.Sin(_strikeElapsed / _strikeDuration * Mathf.PI);
            SetPose(Vector3.left * (_strikeReach * lunge), _strikeLean * lunge);
        }

        private void ShowAttackFrame(Sprite frame, float elapsed)
        {
            ShowFrame(frame);
            if (!_strikeTargetX.HasValue || _animationSet.AttackReach <= 0f)
                return;

            // Ease the visual lunge in and out around contact. The attack slot stays fixed.
            float impact = _animationSet.AttackWindup;
            float weight = elapsed < impact
                ? Mathf.SmoothStep(0f, 1f, elapsed / impact)
                : Mathf.SmoothStep(1f, 0f, (elapsed - impact) / (_animationSet.AttackDuration - impact));
            float reach = _animationSet.AttackReach * (_visual.flipX ? -1f : 1f);
            float handX = _visualTransform.TransformPoint(reach, 0f, 0f).x;
            _visualTransform.position += Vector3.right * ((_strikeTargetX.Value - handX) * weight);
        }

        private void ShowDeath()
        {
            Sprite frame = _animationSet?.Death(_deathElapsed);
            float progress;
            if (frame != null)
            {
                ShowFrame(frame);
                progress = Mathf.Clamp01((_deathElapsed - _animationSet.DeathDuration) / _fadeDuration);
            }
            else
            {
                _visual.sprite = _fallbackSprite;
                progress = Mathf.Clamp01(_deathElapsed / _deathDuration);
                SetPose(Vector3.zero, -_deathLean * Mathf.SmoothStep(0f, 1f, progress));
            }

            Color color = _restColor;
            color.a *= 1f - progress * progress;
            _visual.color = color;
        }

        private void ShowFrame(Sprite frame)
        {
            if (_visual.sprite != frame)
                _visual.sprite = frame;
            SetPose(Vector3.zero, 0f);
        }

        private void SetPose(Vector3 offset, float angle)
        {
            _visualTransform.localPosition = _restPosition + offset;
            _visualTransform.localRotation = _restRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
