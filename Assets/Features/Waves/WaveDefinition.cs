using System;
using System.Collections.Generic;
using Survive.Enemies;
using UnityEngine;

namespace Survive.Waves
{
    [Serializable]
    public sealed class SpawnGroup
    {
        [SerializeField] private EnemyDefinition _enemy;
        [SerializeField, Min(1)] private int _count = 1;
        [SerializeField, Min(0), Tooltip("Seconds after the wave begins.")] private float _start;
        [SerializeField, Min(0), Tooltip("Seconds between spawns. Zero spawns the group together.")]
        private float _interval = 1.4f;

        public EnemyDefinition Enemy => _enemy;
        public int Count => _count;
        public float Start => _start;
        public float Interval => _interval;
        public float End => Start + (Count - 1) * Interval;

        public string ValidationError()
        {
            if (!_enemy) return "Select an enemy.";
            if (_count <= 0) return "Count must be positive.";
            if (_start < 0 || _interval < 0 || float.IsNaN(End) || float.IsInfinity(End))
                return "Spawn times must be finite and nonnegative.";
            return _enemy.ValidationError();
        }
    }

    [CreateAssetMenu(menuName = "Survive/Wave")]
    public sealed class WaveDefinition : ScriptableObject
    {
        [SerializeField] private SpawnGroup[] _groups = Array.Empty<SpawnGroup>();
        public IReadOnlyList<SpawnGroup> Groups => _groups;

        public string ValidationError()
        {
            if (_groups == null || _groups.Length == 0) return "Add at least one group.";
            long total = 0;
            for (int i = 0; i < _groups.Length; i++)
            {
                var group = _groups[i];
                string error = group == null ? "Missing group." : group.ValidationError();
                if (error != null) return $"Group {i + 1}: {error}";
                total += group.Count;
                if (total > int.MaxValue) return "Too many enemies in the wave.";
            }
            return null;
        }
    }
}
