using Survive.Heroes;
using UnityEngine;

namespace Survive.Waves
{
    internal sealed class DefenderPost
    {
        private readonly Hero02Presentation _hero;
        private readonly Transform _muzzle;
        private readonly SpriteRenderer _flash;
        private readonly Sprite[] _frames;
        private readonly float _duration;
        private Quaternion _idleRotation;
        private float _remaining;

        public Transform AimPivot { get; }
        public string DefenderId { get; private set; }
        public bool Occupied => DefenderId != null && AimPivot != null;
        public StarterDefenderAttack Attack { get; private set; }

        public DefenderPost(Transform aimPivot, Hero02Presentation hero, Transform muzzle,
            SpriteRenderer flash, Sprite[] frames, float duration)
        {
            AimPivot = aimPivot;
            _hero = hero;
            _muzzle = muzzle;
            _flash = flash;
            _frames = frames;
            _duration = duration;
        }

        public void Assign(string defenderId)
        {
            if (DefenderId != defenderId)
                ClearFlash();

            DefenderId = defenderId;
            if (_hero != null)
                _hero.gameObject.SetActive(Occupied);
            else if (AimPivot != null)
                AimPivot.gameObject.SetActive(Occupied);
        }

        public void Begin(float attackInterval, int damage)
        {
            ClearFlash();
            Attack = new StarterDefenderAttack(attackInterval, damage);
            if (!Occupied)
                return;

            _idleRotation = AimPivot.localRotation;
            if (_hero != null && _hero.gameObject.activeInHierarchy)
                _hero.ResetPose();
        }

        public void ResetAim()
        {
            if (!Occupied)
                return;

            AimPivot.localRotation = _idleRotation;
            if (_hero != null)
            {
                _hero.SetAiming(false);
                _hero.AimPivot.localRotation = Quaternion.identity;
            }
        }

        public void Aim(Transform target, Vector2 combatOffset, Vector2 visualOffset)
        {
            if (target == null)
            {
                ResetAim();
                return;
            }

            PointTowards(AimPivot, target.TransformPoint(combatOffset));
            if (_hero != null)
            {
                // Keep the raised rifle's visual ray independent of combat range.
                _hero.SetAiming(true);
                PointTowards(_hero.AimPivot, target.TransformPoint(visualOffset));
            }
        }

        private static void PointTowards(Transform pivot, Vector2 targetPoint)
        {
            Vector2 direction = targetPoint - (Vector2)pivot.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            pivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void PlayShot()
        {
            _hero?.PlayShot();
            if (_flash == null || _muzzle == null)
                return;

            _flash.transform.SetPositionAndRotation(_muzzle.position, _muzzle.rotation);
            if (_frames.Length > 0)
                _flash.sprite = _frames[0];

            _flash.enabled = true;
            _remaining = _duration;
        }

        public void UpdateFlash(float elapsed)
        {
            if (_remaining <= 0f)
                return;

            _remaining -= elapsed;
            if (_remaining <= 0f)
            {
                ClearFlash();
                return;
            }

            if (_frames.Length > 1)
            {
                float progress = 1f - _remaining / _duration;
                int frame = Mathf.Min((int)(progress * _frames.Length), _frames.Length - 1);
                if (_flash.sprite != _frames[frame])
                    _flash.sprite = _frames[frame];
            }
        }

        private void ClearFlash()
        {
            _remaining = 0f;
            if (_flash != null)
                _flash.enabled = false;
        }
    }
}
