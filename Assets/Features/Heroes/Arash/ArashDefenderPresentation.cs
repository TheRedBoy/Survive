using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent, RequireComponent(typeof(ArashRig))]
    [DefaultExecutionOrder(-50)]
    public sealed class ArashDefenderPresentation : MonoBehaviour, IDefenderPresentation
    {
        [SerializeField, Min(0.01f)] private float _recoilDuration = 0.1f;

        private ArashRig _rig;
        private float _recoil;
        private float _pitch;
        private bool _aiming;
        private bool _live;

        private ArashRig Rig => _rig != null ? _rig : _rig = GetComponent<ArashRig>();
        public Transform Muzzle => Rig.Muzzle;
        public Transform AimPivot => Rig.Rifle;

        public void SetActive(bool active)
        {
            gameObject.SetActive(active);
            if (active)
                ResetPose();
        }

        public void ResetPose()
        {
            _live = true;
            _aiming = false;
            _recoil = 0f;
            ApplyPose();
        }

        public void Aim(Vector2 worldTarget)
        {
            Vector2 direction = worldTarget - (Vector2)AimPivot.position;
            _pitch = Vector2.SignedAngle(transform.right, direction);
            _live = true;
            _aiming = true;
            ApplyPose();
        }

        public void ReturnToIdle() => ResetPose();
        public void PlayPump() { }

        public void PlayShot()
        {
            _recoil = 1f;
            ApplyPose();
        }

        // Advance before the posts aim and sample the muzzle in LateUpdate.
        private void LateUpdate()
        {
            // In the preview scene SampleLoop exclusively drives this same prefab.
            if (!_live || (_aiming && _recoil <= 0f))
                return;
            _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime / _recoilDuration);
            ApplyPose();
        }

        private void ApplyPose() => Rig.SetCombatPose(_pitch, _aiming, _recoil, Time.time);
    }
}
