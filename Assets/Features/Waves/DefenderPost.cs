using Survive.Heroes;
using UnityEngine;

namespace Survive.Waves
{
    public sealed class DefenderPost
    {
        private readonly Transform _anchor;
        private readonly SpriteRenderer _flash;
        private bool _aiming;
        private Sprite[] _frames;
        private float _duration;
        private float _remaining;
        private GameObject _instance;
        private Quaternion _idleRotation;

        public string SlotId { get; }
        public IDefenderPresentation Hero { get; private set; }
        public Transform AimPivot => Hero?.AimPivot ?? _anchor;
        // Idle breathing and recoil must never change range or target priority.
        public Vector2 ShotOrigin { get; private set; }
        public SpriteRenderer Flash => _flash;
        public string DefenderId { get; private set; }
        public bool Occupied => DefenderId != null && AimPivot != null;
        public StarterDefenderAttack Attack { get; private set; }

        public DefenderPost(Transform anchor, SpriteRenderer flash = null, string slotId = null)
        {
            _anchor = anchor;
            _flash = flash;
            SlotId = slotId;
        }

        internal void Assign(string id, GameObject prefab)
        {
            if (DefenderId == id)
                return;
            ClearFlash();
            if (_instance != null)
            {
                _instance.SetActive(false);
                Object.Destroy(_instance);
            }
            Hero = null;
            DefenderId = id;
            _anchor.gameObject.SetActive(id != null);
            ShotOrigin = _anchor.position;
            if (id == null || !prefab)
                return;

            _instance = Object.Instantiate(prefab, _anchor, false);
            _instance.transform.localPosition = Vector3.zero;
            _instance.transform.localRotation = Quaternion.identity;
            Hero = _instance.GetComponent<IDefenderPresentation>();
            ShotOrigin = Hero.AimPivot.position;
            Hero.SetActive(true);
        }

        internal void Begin(float attackInterval, int damage, Sprite[] frames, float duration)
        {
            ClearFlash();
            _frames = frames;
            _duration = duration;
            Attack = new StarterDefenderAttack(attackInterval, damage);
            _idleRotation = _anchor.localRotation;
            _aiming = true;
            ResetAim();
        }

        internal void ResetAim()
        {
            if (!_aiming) return;
            _aiming = false;
            _anchor.localRotation = _idleRotation;
            Hero?.ResetPose();
        }

        internal void Aim(Vector2 target)
        {
            _aiming = true;
            if (Hero != null)
                Hero.Aim(target);
            else
                _anchor.right = target - (Vector2)_anchor.position;
        }

        public void PlayShot()
        {
            Hero?.PlayShot();
            if (_flash == null || Hero?.Muzzle == null)
                return;

            _flash.transform.SetPositionAndRotation(Hero.Muzzle.position, Hero.Muzzle.rotation);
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
