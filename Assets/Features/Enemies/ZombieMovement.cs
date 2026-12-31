using System;
using UnityEngine;
using Survive.Shelter;

namespace Survive.Enemies
{
    public sealed class ZombieMovement : MonoBehaviour
    {
        [SerializeField] private Transform _stopPoint;
        [SerializeField, Min(0.01f)] private float _moveSpeed = 2f;

        private Vector2? _destination;
        internal NightAbilities Abilities { get; set; }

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

        private void Update()
        {
            if (HasArrived || (!_destination.HasValue && _stopPoint == null))
            {
                return;
            }

            Vector3 position = transform.position;
            Vector2 destination = _destination ?? (Vector2)_stopPoint.position;
            float speed = _moveSpeed * (Abilities?.SpeedMultiplier(position.x) ?? 1f);
            Vector2 nextPosition = Vector2.MoveTowards(position, destination, speed * Time.deltaTime);
            transform.position = new Vector3(nextPosition.x, nextPosition.y, position.z);

            if (nextPosition.Equals(destination))
            {
                HasArrived = true;
                Arrived?.Invoke(this);
            }
        }
    }
}
