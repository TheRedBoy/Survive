using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent, RequireComponent(typeof(RahmanRig))]
    [DefaultExecutionOrder(-50)]
    public sealed class RahmanDefenderPresentation : MonoBehaviour, IDefenderPresentation, IShotCycle
    {
        private RahmanRig _rig;
        private float _pumpClock = RahmanRig.ShotDuration;
        private float _recoveryClock = RahmanRig.RecoveryDuration;
        private float _pitch;
        private bool _aiming;
        private bool _live;

        private RahmanRig Rig => _rig != null ? _rig : _rig = GetComponent<RahmanRig>();
        public Transform Muzzle => Rig.Muzzle;
        public Transform AimPivot => Rig.Shotgun;
        public float ShotCycleRemaining => RahmanRig.ShotDuration - _pumpClock;

        public void SetActive(bool active)
        {
            gameObject.SetActive(active);
            if (active || _live)
                ResetPose();
        }

        private void OnDisable()
        {
            if (_live)
                ResetPose();
        }

        public void ResetPose()
        {
            _pumpClock = RahmanRig.ShotDuration;
            _recoveryClock = RahmanRig.RecoveryDuration;
            ReturnToIdle();
        }

        public void ReturnToIdle()
        {
            // The post drops its target after smoke clears, before the pump starts.
            _aiming = false;
            ApplyPose();
        }

        public void Aim(Vector2 worldTarget)
        {
            _pitch = Vector2.SignedAngle(transform.right, worldTarget - (Vector2)AimPivot.position);
            _aiming = true;
            ApplyPose();
        }

        public void PlayShot()
        {
            _recoveryClock = 0f;
            _pumpClock = 0f;
            ApplyPose();
        }

        public void PlayPump()
        {
            _pumpClock = RahmanRig.PumpStart;
            ApplyPose();
        }

        private void LateUpdate() => Advance(Time.deltaTime);

        public void Advance(float elapsed)
        {
            if (!_live || (_aiming && _pumpClock >= RahmanRig.ShotDuration && _recoveryClock >= RahmanRig.RecoveryDuration))
                return;
            _pumpClock = Mathf.Min(_pumpClock + elapsed, RahmanRig.ShotDuration);
            _recoveryClock = Mathf.Min(_recoveryClock + elapsed, RahmanRig.RecoveryDuration);
            ApplyPose();
        }

        private void ApplyPose()
        {
            _live = true;
            Rig.SetCombatPose(_pitch, _aiming, RahmanRig.Recovery(_recoveryClock), Time.time, RahmanRig.Stroke(_pumpClock));
        }
    }
}
