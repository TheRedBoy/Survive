#if UNITY_EDITOR
using System;
using UnityEngine;

namespace Survive.Menus
{
    // Bake evenly spaced poses from the start to the end of the recording, inclusive.
    public static class SpeechAnalysis
    {
        private const int FramesPerSecond = 50;
        private const float MinimumRms = .001f;

        public static Vector4[] Analyze(AudioClip clip)
        {
            if (!clip) return Array.Empty<Vector4>();
            var samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0))
                throw new InvalidOperationException($"Cannot read {clip.name} for speech analysis. Use Decompress On Load.");
            return Analyze(samples, clip.channels, clip.frequency);
        }

        public static Vector4[] Analyze(float[] samples, int channels, int frequency)
        {
            if (samples == null || channels < 1 || frequency < 1 || samples.Length < channels)
                return Array.Empty<Vector4>();

            int length = samples.Length / channels;
            int intervals = Mathf.CeilToInt(length * (float)FramesPerSecond / frequency);
            var levels = new float[intervals + 1];
            var brightness = new float[levels.Length];
            int radius = Mathf.Max(1, frequency / FramesPerSecond);
            for (int i = 0; i <= intervals; i++)
            {
                int center = (int)((long)i * length / intervals);
                Measure(samples, channels, frequency, Math.Max(0, center - radius),
                    Math.Min(length, center + radius), out levels[i], out brightness[i]);
            }

            // Ignore isolated peaks. Limit the estimated noise floor for lines with few pauses.
            var sorted = (float[])levels.Clone();
            Array.Sort(sorted);
            float loud = Mathf.Max(sorted[(int)(intervals * .95f)], sorted[intervals] * .25f);
            float gate = Mathf.Max(MinimumRms, loud * .035f,
                Mathf.Min(sorted[intervals / 10] * 1.5f, loud * .1f));

            var poses = new Vector4[levels.Length];
            if (loud <= gate) return poses;
            for (int i = 0; i < levels.Length; i++)
            {
                float strength = Mathf.Sqrt(Mathf.InverseLerp(gate, loud, levels[i]));
                float round = 1f - Mathf.InverseLerp(300f, 780f, brightness[i]);
                float spread = Mathf.InverseLerp(750f, 1900f, brightness[i]);
                // Bright fricatives expose the teeth with much less jaw motion than vowels.
                float hiss = Mathf.InverseLerp(1800f, 3600f, brightness[i]);
                float jaw = (1f - .35f * round - .18f * spread) * (1f - .8f * hiss);
                poses[i] = strength * new Vector4(jaw, round, spread * (1f - .4f * hiss), jaw);
            }

            // Symmetric smoothing keeps lip motion aligned. Emphasis follows whole syllables.
            var result = new Vector4[poses.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = Smooth(poses, i, 2);
                result[i].w = Smooth(poses, i, 7).w;
            }
            return result;
        }

        private static void Measure(float[] samples, int channels, int frequency, int start, int end,
            out float level, out float brightness)
        {
            double energy = 0, slopeEnergy = 0;
            for (int i = start * channels; i < end * channels; i++)
            {
                float sample = samples[i];
                energy += sample * sample;
                if (i < (start + 1) * channels) continue;
                float slope = sample - samples[i - channels];
                slopeEnergy += slope * slope;
            }
            level = (float)Math.Sqrt(energy / ((end - start) * channels));
            // RMS slope divided by RMS amplitude approximates angular frequency independently of gain.
            brightness = energy > 0 ? (float)(Math.Sqrt(slopeEnergy / energy) * frequency / (2 * Math.PI)) : 0f;
        }

        private static Vector4 Smooth(Vector4[] poses, int index, int radius)
        {
            Vector4 sum = Vector4.zero;
            int total = 0;
            for (int i = Math.Max(0, index - radius); i <= Math.Min(poses.Length - 1, index + radius); i++)
            {
                int weight = radius + 1 - Math.Abs(i - index);
                sum += poses[i] * weight;
                total += weight;
            }
            return sum / total;
        }
    }
}
#endif
