using System;
using UnityEngine;

namespace Survive.Heroes
{
    [Serializable]
    public sealed class TwoBoneLimb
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

        public TwoBoneLimb(Transform upper, Transform lower, Transform end, Transform orientationReference)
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

        public void Solve(Vector3 worldTarget, Quaternion referenceRotation)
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

        private static float Angle(Vector2 vector) => Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
        private static Quaternion Rotation(float degrees) => Quaternion.AngleAxis(degrees, Vector3.forward);
    }
}
