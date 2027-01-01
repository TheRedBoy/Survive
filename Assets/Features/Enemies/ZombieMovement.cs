using System;
using UnityEngine;
using Survive.Shelter;

namespace Survive.Enemies
{
    public sealed class ZombieMovement : MonoBehaviour
    {
        [SerializeField] private Transform _stopPoint;
        public float MoveSpeed { get; internal set; } = 2f;
        internal float DistanceWalked { get; private set; }

        private Vector2? _destination;
        private ZombieMovement _predecessor;
        private float _spacing;
        internal NightAbilities Abilities { get; set; }

        internal void Follow(ZombieMovement predecessor, float spacing)
        {
            _predecessor = predecessor;
            _spacing = spacing;
        }

        public void MoveTo(Vector2 destination)
        {
            if (_destination == destination) return;
            _destination = destination;
            HasArrived = false;
        }

        public bool HasArrived { get; private set; }

        public event Action<ZombieMovement> Arrived;

        public void SetStopPoint(Transform stopPoint)
        {
            _stopPoint = stopPoint;
            _destination = null;
            HasArrived = false;
        }

        public void ApplyKnockback(float distance, float maxX)
        {
            if (!(distance > 0f))
                return;

            Vector3 position = transform.position;
            float nextX = Mathf.Min(position.x + distance, maxX);
            if (nextX <= position.x)
                return;

            transform.position = new Vector3(nextX, position.y, position.z);
            HasArrived = false;
        }

        private void Update() => Move(Time.deltaTime);

        private void Move(float seconds)
        {
            if (HasArrived || (!_destination.HasValue && _stopPoint == null))
            {
                return;
            }

            Vector3 position = transform.position;
            Vector2 destination = _destination ?? (Vector2)_stopPoint.position;
            float speed = MoveSpeed * (Abilities?.SpeedMultiplier(position.x) ?? 1f);
            float step = speed * seconds;
            // Release at the barricade so staggered anchors stay reachable. Knockback can
            // temporarily close the gap, in which case the follower holds its position.
            if (_predecessor != null && !_predecessor.HasArrived && destination.x < position.x)
                step = Mathf.Clamp(position.x - _predecessor.transform.position.x - _spacing, 0f, step);
            Vector2 nextPosition = Vector2.MoveTowards(position, destination, step);
            // Only walking advances the gait. Knockback moves the transform separately.
            DistanceWalked += Mathf.Abs(nextPosition.x - position.x);
            transform.position = new Vector3(nextPosition.x, nextPosition.y, position.z);

            if (nextPosition.Equals(destination))
            {
                HasArrived = true;
                Arrived?.Invoke(this);
            }
        }
    }
}
