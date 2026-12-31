using Survive.Heroes;
using Survive.Domain;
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
        private string _dayId;
        private GameObject _dayPrefab;
        private Vector3 _departure;
        private TacticalDefender _fighter;

        public string SlotId { get; }
        public IDefenderPresentation Hero { get; private set; }
        public Transform AimPivot => Hero?.AimPivot ?? _anchor;
        // Idle breathing and recoil must never change range or target priority.
        public Vector2 ShotOrigin { get; private set; }
        public SpriteRenderer Flash => _flash;
        public string DefenderId { get; private set; }
        public bool Occupied => DefenderId != null && AimPivot != null;
        public StarterDefenderAttack Attack => _fighter?.Attack;
        public WeaponAttack Weapon => _fighter?.Weapon;
        public int? ManualTargetId => _fighter?.ManualTargetId;
        public bool InTransit => _fighter?.InTransit == true;
        internal TacticalDefender Fighter => _fighter;

        public float Range(float fallbackRange) => _fighter?.Weapon?.Profile.MaxRange ?? fallbackRange;

        public DefenderPost(Transform anchor, SpriteRenderer flash = null, string slotId = null)
        {
            _anchor = anchor;
            _flash = flash;
            SlotId = slotId;
        }

        internal void Assign(string id, GameObject prefab)
        {
            _dayId = id;
            _dayPrefab = prefab;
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

        internal void Begin(float attackInterval, int damage, Sprite[] frames, float duration) =>
            Begin(WeaponProfile.Continuous(DefenderId ?? "fallback", damage, attackInterval,
                    WeaponProfile.MinimumBarricadeReach),
                TacticalDefender.DefaultTransitSecondsPerFloor, frames, duration);

        internal void Begin(WeaponProfile weapon, float transitSecondsPerFloor, Sprite[] frames, float duration)
        {
            ClearFlash();
            _frames = frames;
            _duration = duration;
            _fighter = Occupied ? new TacticalDefender(DefenderId, weapon, transitSecondsPerFloor) : null;
            _idleRotation = _anchor.localRotation;
            _aiming = true;
            ResetAim();
        }

        internal void End()
        {
            Track(null);
            if (InTransit && _instance)
            {
                _instance.transform.localPosition = Vector3.zero;
                _instance.SetActive(true);
            }
            _fighter = null;
            Assign(_dayId, _dayPrefab);
        }

        internal bool MoveTo(DefenderPost destination, int delta, bool usable)
        {
            if (!TacticalDefender.TryMove(ref _fighter, ref destination._fighter, delta, usable)) return false;
            ResetAim();
            destination.ResetAim();
            (_instance, destination._instance) = (destination._instance, _instance);
            (Hero, destination.Hero) = (destination.Hero, Hero);
            Vector2 offset = ShotOrigin - (Vector2)_anchor.position;
            ShotOrigin = (Vector2)_anchor.position + (destination.ShotOrigin - (Vector2)destination._anchor.position);
            destination.ShotOrigin = (Vector2)destination._anchor.position + offset;
            StartTransit(destination._anchor.position);
            destination.StartTransit(_anchor.position);
            return true;
        }

        private void StartTransit(Vector3 departure)
        {
            ClearFlash();
            DefenderId = _fighter?.Id;
            _anchor.gameObject.SetActive(DefenderId != null);
            if (!_instance) return;
            _departure = departure;
            _instance.transform.SetParent(_anchor, true);
        }

        internal void AdvanceTransit(float elapsed, float doorDistance)
        {
            if (!InTransit) return;
            _fighter.AdvanceTransit(elapsed);
            if (!_instance) return;
            const float walkSeconds = .55f;
            float sinceStart = _fighter.TransitDuration - _fighter.TransitRemaining;
            bool entering = sinceStart < walkSeconds;
            bool visible = entering || _fighter.TransitRemaining <= walkSeconds;
            if (_instance.activeSelf != visible) _instance.SetActive(visible);
            if (!visible) return;
            float progress = (entering ? sinceStart : _fighter.TransitRemaining) / walkSeconds;
            _instance.transform.position = (entering ? _departure : _anchor.position)
                + Vector3.left * Mathf.SmoothStep(0f, doorDistance, progress);
        }

        private void ResetAim(bool finishShot = false)
        {
            if (!_aiming && finishShot) return;
            _aiming = false;
            _anchor.localRotation = _idleRotation;
            if (finishShot) Hero?.ReturnToIdle();
            else Hero?.ResetPose();
        }

        internal void Track(Vector2? target, bool firing = false)
        {
            // Keep the rifle on the visible shot line. A new shot can supersede it.
            if (_remaining > 0f && !firing) return;
            if (!target.HasValue)
            {
                ResetAim(finishShot: true);
                return;
            }

            _aiming = true;
            if (Hero != null)
                Hero.Aim(target.Value);
            else
                _anchor.right = target.Value - (Vector2)_anchor.position;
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
                // After the last kill there is no combat tick to return us to idle.
                if (_fighter == null) ResetAim(finishShot: true);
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
