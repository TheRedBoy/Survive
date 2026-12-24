using System;
using UnityEngine;

namespace Survive.Enemies
{
    public sealed class ZombieMovement : MonoBehaviour
    {
        [SerializeField] private Transform _stopPoint;
        [SerializeField, Min(0.01f)] private float _moveSpeed = 2f;

        public bool HasArrived { get; private set; }

        public event Action<ZombieMovement> Arrived;

        public void SetStopPoint(Transform stopPoint)
        {
            _stopPoint = stopPoint;
            HasArrived = false;
        }

        private void Update()
        {
            if (HasArrived || _stopPoint == null)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector2 destination = _stopPoint.position;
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
