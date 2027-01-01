using System;
using System.Collections.Generic;

namespace Survive.Waves
{
    public readonly struct SpawnBatch
    {
        public readonly int Count;
        public readonly float Start;
        public readonly float Interval;
        public readonly int Health;
        public readonly float MoveSpeed;

        public SpawnBatch(int count, float start, float interval, int health, float moveSpeed)
        {
            Count = count;
            Start = start;
            Interval = interval;
            Health = health;
            MoveSpeed = moveSpeed;
        }
    }

    // Merge the groups lazily so even a long wave needs only one cursor per group.
    public sealed class SpawnSchedule
    {
        private readonly SpawnBatch[] _groups;
        private readonly int[] _emitted;
        private int _next;
        private float _due;

        public int Total { get; }

        public SpawnSchedule(IReadOnlyList<SpawnBatch> groups)
        {
            _groups = new SpawnBatch[groups.Count];
            _emitted = new int[groups.Count];
            for (int i = 0; i < groups.Count; i++)
            {
                _groups[i] = groups[i];
                Total = checked(Total + groups[i].Count);
            }
            FindNext();
        }

        public bool TryTakeDue(double elapsed, out SpawnBatch spawn)
            => TryTakeDue(elapsed, out spawn, out _);

        public bool TryTakeDue(double elapsed, out SpawnBatch spawn, out int groupIndex)
        {
            groupIndex = _next;
            spawn = default;
            if (_next < 0 || elapsed < _due) return false;
            spawn = _groups[_next];
            _emitted[_next]++;
            FindNext();
            return true;
        }

        private void FindNext()
        {
            _next = -1;
            _due = float.PositiveInfinity;
            for (int i = 0; i < _groups.Length; i++)
            {
                var group = _groups[i];
                if (_emitted[i] >= group.Count) continue;
                float due = group.Start + _emitted[i] * group.Interval;
                if (due >= _due) continue; // Authored order breaks ties.
                _next = i;
                _due = due;
            }
        }
    }
}
