using System;
using UnityEngine;

namespace Survive.Enemies
{
    public sealed class ZombieMovement : MonoBehaviour
    {
        [SerializeField] private Transform _stopPoint;
        [SerializeField, Min(0.01f)] private float _moveSpeed = 2f;

        private Vector2? _destination;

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

        private void Update()
        {
            if (HasArrived || (!_destination.HasValue && _stopPoint == null))
            {
                return;
            }

            Vector3 position = transform.position;
            Vector2 destination = _destination ?? (Vector2)_stopPoint.position;
            Vector2 nextPosition = Vector2.MoveTowards(position, destination, _moveSpeed * Time.deltaTime);
            transform.position = new Vector3(nextPosition.x, nextPosition.y, position.z);

            if (nextPosition.Equals(destination))
            {
                HasArrived = true;
                Arrived?.Invoke(this);
            }
        }
    }
}
