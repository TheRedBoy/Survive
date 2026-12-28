using System;
using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent]
    public sealed class ArashRig : MonoBehaviour
    {
        public const float LoopDuration = 8f;

        [Serializable]
        public sealed class Limb
        {
            [SerializeField] private Transform _upper;
            [SerializeField] private Transform _lower;
            [SerializeField] private Transform _end;
            [SerializeField] private float _upperLength;
            [SerializeField] private float _lowerLength;
            [SerializeField] private float _upperAxis;
            [SerializeField] private float _lowerAxis;
            [SerializeField] private float _bendSide;
            [SerializeField] private Quaternion _endRotation;

            public Transform Upper => _upper;
            public Transform Lower => _lower;
            public Transform End => _end;

            internal Limb(Transform upper, Transform lower, Transform end, Transform orientationReference)
            {
                _upper = upper;
                _lower = lower;
                _end = end;
                Vector2 upperOffset = lower.localPosition;
                Vector2 lowerOffset = end.localPosition;
                _upperLength = upperOffset.magnitude;
                _lowerLength = lowerOffset.magnitude;
                _upperAxis = Angle(upperOffset);
                _lowerAxis = Angle(lowerOffset);
                _endRotation = Quaternion.Inverse(orientationReference.rotation) * end.rotation;

                Vector2 reach = InParentSpace(end.position);
                Vector2 bend = InParentSpace(lower.position);
                _bendSide = Mathf.Sign(reach.x * bend.y - reach.y * bend.x);
            }

            internal void Solve(Vector3 worldTarget, Quaternion referenceRotation)
            {
                Vector2 target = InParentSpace(worldTarget);
                float distance = Mathf.Clamp(target.magnitude,
                    Mathf.Max(0.00001f, Mathf.Abs(_upperLength - _lowerLength)), _upperLength + _lowerLength);
                Vector2 direction = target.normalized;
                float along = (distance * distance + _upperLength * _upperLength -
                    _lowerLength * _lowerLength) / (2f * distance);
                float across = Mathf.Sqrt(Mathf.Max(0f, _upperLength * _upperLength - along * along));
                Vector2 joint = direction * along + Vector2.Perpendicular(direction) * (across * _bendSide);

                float upperAngle = Angle(joint) - _upperAxis;
                _upper.localRotation = Rotation(upperAngle);
                _lower.localRotation = Rotation(Angle(direction * distance - joint) - upperAngle - _lowerAxis);
                _end.rotation = referenceRotation * _endRotation;
            }

            private Vector2 InParentSpace(Vector3 worldPoint)
            {
                return _upper.parent.InverseTransformPoint(worldPoint) - _upper.localPosition;
            }
        }

        [SerializeField] private Transform _pelvis;
        [SerializeField] private Transform _torso;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _rifle;
        [SerializeField] private Transform _triggerSocket;
        [SerializeField] private Transform _supportSocket;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private Limb _nearArm;
        [SerializeField] private Limb _farArm;
        [SerializeField] private Limb _nearLeg;
        [SerializeField] private Limb _farLeg;

        [Header("Combat")]
        [SerializeField] private Vector2 _aimLimits = new Vector2(-60f, 10f);
        [SerializeField] private float _restAngle = -22f;
        [SerializeField, Min(0f)] private float _kickDistance = 0.018f;
        [SerializeField] private float _torsoKick = 1.7f;
        [SerializeField] private float _headKick = -0.7f;

        [SerializeField, HideInInspector] private Vector3 _pelvisRest;
        [SerializeField, HideInInspector] private Quaternion _torsoRest;
        [SerializeField, HideInInspector] private Quaternion _headRest;
        [SerializeField, HideInInspector] private Vector3 _rifleRest;
        [SerializeField, HideInInspector] private Quaternion _rifleRestOrientation;
        [SerializeField, HideInInspector] private Vector3 _nearFootPlant;
        [SerializeField, HideInInspector] private Vector3 _farFootPlant;

        public Transform Rifle => _rifle;
        public Transform TriggerSocket => _triggerSocket;
        public Transform SupportSocket => _supportSocket;
        public Transform Muzzle => _muzzle;
        public Limb NearArm => _nearArm;
        public Limb FarArm => _farArm;
        public Limb NearLeg => _nearLeg;
        public Limb FarLeg => _farLeg;

        // The builder calls this once in the fitted, level firing stance. Stored rest
        // transforms make scrubbing independent of which pose the preview sampled last.
        public void Bind(Transform pelvis, Transform torso, Transform head, Transform rifle,
            Transform triggerSocket, Transform supportSocket, Transform muzzle,
            Transform nearUpper, Transform nearFore, Transform nearHand,
            Transform farUpper, Transform farFore, Transform farHand,
            Transform nearThigh, Transform nearShin, Transform nearBoot,
            Transform farThigh, Transform farShin, Transform farBoot)
        {
            _pelvis = pelvis;
            _torso = torso;
            _head = head;
            _rifle = rifle;
            _triggerSocket = triggerSocket;
            _supportSocket = supportSocket;
            _muzzle = muzzle;
            _pelvisRest = pelvis.localPosition;
            _torsoRest = torso.localRotation;
            _headRest = head.localRotation;
            _rifleRest = rifle.localPosition;
            _rifleRestOrientation = Quaternion.Inverse(transform.rotation) * rifle.rotation;
            _nearArm = new Limb(nearUpper, nearFore, nearHand, rifle);
            _farArm = new Limb(farUpper, farFore, farHand, rifle);
            _nearLeg = new Limb(nearThigh, nearShin, nearBoot, transform);
            _farLeg = new Limb(farThigh, farShin, farBoot, transform);
            _nearFootPlant = transform.InverseTransformPoint(nearBoot.position);
            _farFootPlant = transform.InverseTransformPoint(farBoot.position);
        }

        public void SetCombatPose(float aimDegrees, bool aiming, float recoil01, float idleSeconds)
        {
            float kick = Mathf.Clamp01(recoil01);
            float breath = aiming ? 0f : Mathf.Sin(Mathf.PI * idleSeconds);
            float pitch = aiming ? Mathf.Clamp(aimDegrees, _aimLimits.x, _aimLimits.y)
                : _restAngle + 0.65f * breath;

            _pelvis.localPosition = _pelvisRest;
            _torso.localRotation = _torsoRest * Rotation(_torsoKick * kick + 0.45f * breath);
            _head.localRotation = _headRest * Rotation(_headKick * kick + 0.16f * pitch);
            _rifle.rotation = transform.rotation * _rifleRestOrientation * Rotation(pitch);
            _rifle.localPosition = _rifleRest;
            _rifle.position -= transform.TransformVector(Vector3.right * (_kickDistance * kick));

            _nearArm.Solve(_triggerSocket.position, _rifle.rotation);
            _farArm.Solve(_supportSocket.position, _rifle.rotation);
            _nearLeg.Solve(transform.TransformPoint(_nearFootPlant), transform.rotation);
            _farLeg.Solve(transform.TransformPoint(_farFootPlant), transform.rotation);
        }

        public void SampleLoop(float seconds)
        {
            float t = Mathf.Repeat(seconds, LoopDuration);
            float ready = Ease(0.60f, 2.15f, t) - Ease(6.48f, 7.82f, t);
            float idle = 1f - ready;
            float breath = idle * Mathf.Sin(Mathf.PI * t);
            float sweep = 7f * Ease(2.40f, 3.25f, t) - 16f * Ease(3.25f, 4.65f, t) +
                9f * Ease(4.65f, 5.57f, t);
            float kick = Ease(5.81f, 5.90f, t) - Ease(5.90f, 6.27f, t);

            _pelvis.localPosition = _pelvisRest + new Vector3(
                -0.014f * idle - 0.006f * kick, -0.009f * idle + 0.0015f * breath - 0.003f * kick);
            _torso.localRotation = _torsoRest * Rotation(4f * idle + 0.45f * breath + 1.7f * kick + 0.10f * sweep);
            _head.localRotation = _headRest * Rotation(-2.2f * idle - 0.25f * breath - 0.7f * kick + 0.16f * sweep);

            float aim = -22f * idle + 0.65f * breath + sweep + 2.8f * kick;
            _rifle.rotation = transform.rotation * _rifleRestOrientation * Rotation(aim);
            _rifle.localPosition = _rifleRest;
            Vector3 rifleTravel = new Vector3(-0.018f * kick, -0.022f * idle);
            _rifle.position += transform.TransformVector(rifleTravel);

            _nearArm.Solve(_triggerSocket.position, _rifle.rotation);
            _farArm.Solve(_supportSocket.position, _rifle.rotation);
            _nearLeg.Solve(transform.TransformPoint(_nearFootPlant), transform.rotation);
            _farLeg.Solve(transform.TransformPoint(_farFootPlant), transform.rotation);
        }

        private static float Ease(float from, float to, float t)
        {
            float u = Mathf.Clamp01((t - from) / (to - from));
            // Quintic interpolation gives adjacent motion phases matching velocity and acceleration.
            return u * u * u * (10f + u * (-15f + 6f * u));
        }

        private static float Angle(Vector2 vector) => Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
        private static Quaternion Rotation(float degrees) => Quaternion.AngleAxis(degrees, Vector3.forward);
    }
}
