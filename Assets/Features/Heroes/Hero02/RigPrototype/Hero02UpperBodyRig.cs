using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent]
    public sealed class Hero02UpperBodyRig : MonoBehaviour
    {
        private const float MaxAimAngle = 30f;

        [SerializeField] private Transform _aimOrigin;
        [SerializeField] private Transform _upperArm;
        [SerializeField] private Transform _forearm;
        [SerializeField] private Transform _hand;
        [SerializeField] private Transform _weaponSocket;
        [SerializeField] private Transform _muzzle;
        [SerializeField, Range(-MaxAimAngle, MaxAimAngle)] private float _aimAngle;
        [SerializeField, Min(0.01f)] private float _gripReach = 0.24f;
        [SerializeField, Min(0f)] private float _recoilDistance = 0.04f;
        [SerializeField, Min(0.01f)] private float _recoilDuration = 0.12f;

        private float _recoilRemaining;

        public Transform AimOrigin => _aimOrigin;
        public Transform UpperArm => _upperArm;
        public Transform Forearm => _forearm;
        public Transform Hand => _hand;
        public Transform WeaponSocket => _weaponSocket;
        public Transform Muzzle => _muzzle;

        private void Awake() => ApplyPose();

        private void Update() => AdvanceRecoil(Time.deltaTime);

        public void SetAimAngle(float degrees)
        {
            _aimAngle = Mathf.Clamp(degrees, -MaxAimAngle, MaxAimAngle);
            ApplyPose();
        }

        [ContextMenu("Fire Prototype Shot (Play Mode)")]
        public void PlayShot()
        {
            _recoilRemaining = _recoilDuration;
            ApplyPose();
        }

        public void AdvanceRecoil(float deltaSeconds)
        {
            if (_recoilRemaining <= 0f || deltaSeconds <= 0f)
            {
                return;
            }

            _recoilRemaining = Mathf.Max(0f, _recoilRemaining - deltaSeconds);
            ApplyPose();
        }

        [ContextMenu("Apply Preview Aim")]
        private void ApplyPose()
        {
            float upperLength = _forearm.localPosition.x;
            float forearmLength = _hand.localPosition.x;
            float recoil = _recoilDistance * (_recoilRemaining / _recoilDuration);
            float gripHeight = _weaponSocket.localPosition.y;
            float minReach = Mathf.Abs(upperLength - forearmLength) + 0.001f;
            float maxReach = upperLength + forearmLength - 0.001f;
            // Keep the wrist below the bore while bounding its distance to the shoulder.
            float minX = Mathf.Sqrt(Mathf.Max(0f, minReach * minReach - gripHeight * gripHeight));
            float maxX = Mathf.Sqrt(Mathf.Max(0f, maxReach * maxReach - gripHeight * gripHeight));
            float gripX = Mathf.Clamp(_gripReach - recoil, minX, maxX);
            Vector2 grip = new Vector2(gripX, -gripHeight);
            float distance = grip.magnitude;

            // Solve the shoulder triangle with the elbow on the lower side of the grip.
            float elbowAlongGrip = (distance * distance + upperLength * upperLength -
                                    forearmLength * forearmLength) / (2f * distance);
            float elbowBelowGrip = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength -
                                                        elbowAlongGrip * elbowAlongGrip));
            Vector2 direction = grip / distance;
            Vector2 elbow = direction * elbowAlongGrip +
                            new Vector2(direction.y, -direction.x) * elbowBelowGrip;
            float upperAngle = Angle(elbow);
            float forearmAngle = Angle(grip - elbow);

            _aimOrigin.localRotation = Rotation(_aimAngle);
            _upperArm.localRotation = Rotation(_aimAngle + upperAngle);
            _forearm.localRotation = Rotation(forearmAngle - upperAngle);
            _hand.localRotation = Rotation(-forearmAngle);
        }

        private static float Angle(Vector2 vector) => Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;

        private static Quaternion Rotation(float degrees) => Quaternion.Euler(0f, 0f, degrees);

        private void OnDrawGizmosSelected()
        {
            if (_upperArm == null || _forearm == null || _hand == null ||
                _weaponSocket == null || _aimOrigin == null || _muzzle == null)
            {
                return;
            }

            Gizmos.color = new Color(0.2f, 0.95f, 1f);
            Gizmos.DrawLine(_upperArm.position, _forearm.position);
            Gizmos.DrawLine(_forearm.position, _hand.position);
            Gizmos.DrawLine(_hand.position, _weaponSocket.position);
            Gizmos.DrawSphere(_upperArm.position, 0.013f);
            Gizmos.DrawSphere(_forearm.position, 0.013f);
            Gizmos.DrawSphere(_hand.position, 0.013f);

            Gizmos.color = new Color(1f, 0.73f, 0.24f);
            Gizmos.DrawWireSphere(_muzzle.position, 0.015f);
            Gizmos.DrawLine(_muzzle.position, _muzzle.position + _aimOrigin.right * 0.25f);
        }
    }
}
