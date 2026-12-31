using System;
using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class Hero02Presentation : MonoBehaviour, IDefenderPresentation
    {
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _aimPivot;
        [SerializeField] private Transform _weaponSocket;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private Arm _nearArm;
        [SerializeField] private Arm _farArm;
        [SerializeField] private float _idleWeaponAngle = -5f;
        [SerializeField, Min(0f)] private float _recoilDistance = 0.045f;
        [SerializeField, Min(0.01f)] private float _recoilDuration = 0.1f;

        private Vector3 _weaponRestPosition;
        private bool _aiming;
        private float _recoilRemaining;
        private Quaternion _posedAimRotation;

        public Transform AimPivot => _aimPivot;
        public Transform Muzzle => _muzzle;
        public Transform WeaponSocket => _weaponSocket;

        public void SetActive(bool active) => gameObject.SetActive(active);

        public void Aim(Vector2 worldTarget)
        {
            Vector2 direction = worldTarget - (Vector2)_aimPivot.position;
            _aimPivot.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            SetAiming(true);
        }

        private void Awake()
        {
            _weaponRestPosition = _weaponSocket.localPosition;
            ResetPose();
        }

        public void SetAiming(bool isAiming)
        {
            if (_aiming == isAiming)
            {
                return;
            }

            _aiming = isAiming;
            ApplyPose();
        }

        public void ReturnToIdle() => ResetPose();
        public void PlayPump() { }

        public void PlayShot()
        {
            _recoilRemaining = _recoilDuration;
            ApplyPose();
        }

        public void ResetPose()
        {
            _aimPivot.localRotation = Quaternion.identity;
            _aiming = false;
            _recoilRemaining = 0f;
            ApplyPose();
        }

        private void Update()
        {
            if (_recoilRemaining <= 0f)
            {
                return;
            }

            _recoilRemaining = Mathf.Max(0f, _recoilRemaining - Time.deltaTime);
            ApplyPose();
        }

        private void LateUpdate()
        {
            // Combat can rotate the pivot again after changing the raised pose.
            if (!_aimPivot.localRotation.Equals(_posedAimRotation))
            {
                PoseArms();
            }
        }

        private void ApplyPose()
        {
            bool weaponRaised = _aiming || _recoilRemaining > 0f;
            float recoilProgress = _recoilRemaining / _recoilDuration;
            _weaponSocket.localRotation = Quaternion.Euler(0f, 0f, weaponRaised ? 0f : _idleWeaponAngle);
            // Recoiling along the aim axis keeps a mounted muzzle on the combat aim line.
            _weaponSocket.localPosition = _weaponRestPosition - Vector3.right * (_recoilDistance * recoilProgress);
            PoseArms();
        }

        private void PoseArms()
        {
            _nearArm.Pose(_body);
            _farArm.Pose(_body);
            _posedAimRotation = _aimPivot.localRotation;
        }

        [Serializable]
        private sealed class Arm
        {
            [SerializeField] private Transform _upperArm;
            [SerializeField] private Transform _forearm;
            [SerializeField] private Transform _wrist;
            [SerializeField, Min(0.01f)] private float _upperLength;
            [SerializeField, Min(0.01f)] private float _forearmLength;

            public void Pose(Transform body)
            {
                Vector2 shoulder = _upperArm.localPosition;
                Vector2 wrist = body.InverseTransformPoint(_wrist.position);
                Vector2 reach = wrist - shoulder;
                float distance = reach.magnitude;
                Vector2 direction = distance > 0.0001f ? reach / distance : Vector2.right;
                float solvedDistance = Mathf.Clamp(distance, Mathf.Abs(_upperLength - _forearmLength) + 0.0001f,
                    _upperLength + _forearmLength);

                // Choose the lower elbow and keep the cuff on its fixed wrist even at extreme angles.
                float alongReach = (solvedDistance * solvedDistance + _upperLength * _upperLength -
                                    _forearmLength * _forearmLength) / (2f * solvedDistance);
                float belowReach = Mathf.Sqrt(Mathf.Max(0f, _upperLength * _upperLength - alongReach * alongReach));
                Vector2 upper = direction * alongReach + new Vector2(direction.y, -direction.x) * belowReach;
                Vector2 elbow = shoulder + upper;
                Vector2 lower = wrist - elbow;

                _upperArm.localRotation = SleeveRotation(upper);
                _forearm.localPosition = elbow;
                _forearm.localRotation = SleeveRotation(lower);
                Vector3 scale = _forearm.localScale;
                scale.y = lower.magnitude / _forearmLength;
                _forearm.localScale = scale;
            }

            private static Quaternion SleeveRotation(Vector2 direction)
            {
                // The painted sleeves point down in their source textures.
                float angle = Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg;
                return Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
