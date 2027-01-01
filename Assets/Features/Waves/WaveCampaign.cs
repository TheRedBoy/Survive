using System;
using System.Collections.Generic;
using UnityEngine;

namespace Survive.Waves
{
    [CreateAssetMenu(menuName = "Survive/Wave Campaign")]
    public sealed class WaveCampaign : ScriptableObject
    {
        [SerializeField] private WaveDefinition[] _waves = Array.Empty<WaveDefinition>();
        public IReadOnlyList<WaveDefinition> Waves => _waves;

        // Progress stores a one-based wave number. Saves beyond authored content repeat the last wave.
        public WaveDefinition ForWave(int waveNumber) => _waves == null || _waves.Length == 0
            ? null : _waves[Mathf.Clamp(waveNumber, 1, _waves.Length) - 1];

        public string ValidationError()
        {
            if (_waves == null || _waves.Length == 0) return "Add at least one wave.";
            for (int i = 0; i < _waves.Length; i++)
            {
                string error = _waves[i] ? _waves[i].ValidationError() : "Missing wave.";
                if (error != null) return $"Wave {i + 1}: {error}";
            }
            return null;
        }
    }
}
