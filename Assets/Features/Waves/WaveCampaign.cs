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
