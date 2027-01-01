using System;
using System.Collections.Generic;
using UnityEngine;

namespace Survive.Waves
{
    [CreateAssetMenu(menuName = "Survive/Wave Campaign")]
    public sealed class WaveCampaign : ScriptableObject
    {
        [SerializeField] private WaveDefinition[] _waves = Array.Empty<WaveDefinition>();
        [Tooltip("Number of consecutive waves in each night. Leave empty for one wave per night.")]
        [SerializeField] private int[] _nightWaveCounts = Array.Empty<int>();
        [Header("UV Light")]
        [SerializeField, Min(0)] private int _uvDamagePerSecond = 10;
        [SerializeField, Range(0, 100)] private float _uvSlowPercent = 65f;
        [SerializeField, Min(.1f)] private float _uvDuration = 4f;
        [SerializeField, Min(.1f)] private float _uvRadius = 2.2f;
        [SerializeField, Min(0)] private float _uvCooldown = 10f;
        [SerializeField, Min(1)] private int _uvPowerCost = 30;

        public int UvDamagePerSecond => _uvDamagePerSecond;
        public float UvSlowPercent => _uvSlowPercent;
        public float UvDuration => _uvDuration;
        public float UvRadius => _uvRadius;
        public float UvCooldown => _uvCooldown;
        public int UvPowerCost => _uvPowerCost;
        public IReadOnlyList<WaveDefinition> Waves => _waves;
        public int NightCount => _nightWaveCounts is { Length: > 0 } ? _nightWaveCounts.Length : _waves?.Length ?? 0;

        // The controller translates the saved night to a one-based schedule index.
        public WaveDefinition ForWave(int waveNumber) => _waves == null || _waves.Length == 0
            ? null : _waves[Mathf.Clamp(waveNumber, 1, _waves.Length) - 1];

        public int CountForNight(int night)
        {
            night = Mathf.Max(1, night);
            return _nightWaveCounts != null && night <= _nightWaveCounts.Length ? _nightWaveCounts[night - 1] : 1;
        }

        public int FirstWaveOfNight(int night)
        {
            night = Mathf.Max(1, night);
            long first = night;
            for (int i = 0; i < (_nightWaveCounts?.Length ?? 0) && i < night - 1; i++)
                first += _nightWaveCounts[i] - 1;
            return (int)Math.Min(first, int.MaxValue);
        }

        public (int Night, int Wave, int Count) Position(int globalNumber)
        {
            int wave = Mathf.Max(1, globalNumber);
            int night = 1;
            foreach (int count in _nightWaveCounts ?? Array.Empty<int>())
            {
                if (wave <= count) return (night, wave, count);
                wave -= count;
                night++;
            }
            // Legacy campaigns and progress beyond the last authored night use one wave per night.
            return (night - 1 + wave, 1, 1);
        }

        public string ValidationError()
        {
            if (_uvDamagePerSecond < 0) return "UV Light damage cannot be negative.";
            if (!(_uvSlowPercent >= 0 && _uvSlowPercent <= 100)) return "UV Light slow must be between 0 and 100%.";
            if (!float.IsFinite(_uvDuration) || _uvDuration < .1f) return "UV Light duration must be at least 0.1 seconds.";
            if (!float.IsFinite(_uvRadius) || _uvRadius < .1f) return "UV Light radius must be at least 0.1 world units.";
            if (!float.IsFinite(_uvCooldown) || _uvCooldown < 0) return "UV Light cooldown must be zero or more seconds.";
            if (_uvPowerCost < 1) return "UV Light must cost at least 1 power.";
            if (_waves == null || _waves.Length == 0) return "Add at least one wave.";
            if (_nightWaveCounts is { Length: > 0 })
            {
                long total = 0;
                for (int i = 0; i < _nightWaveCounts.Length; i++)
                {
                    if (_nightWaveCounts[i] <= 0) return $"Night {i + 1} needs at least one wave.";
                    total += _nightWaveCounts[i];
                }
                if (total != _waves.Length) return $"Nights specify {total} waves but the campaign has {_waves.Length}.";
            }
            for (int i = 0; i < _waves.Length; i++)
            {
                string error = _waves[i] ? _waves[i].ValidationError() : "Missing wave.";
                if (error != null) return $"Wave {i + 1}: {error}";
            }
            return null;
        }
    }
}
