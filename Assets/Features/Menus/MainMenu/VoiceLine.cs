using UnityEngine;

namespace Survive.Menus
{
    // Direction belongs to the dialogue, so replacing a take preserves the performance.
    [System.Serializable]
    public sealed class VoiceLine
    {
        [SerializeField] private AudioClip[] _takes;
        [SerializeField] private VoiceEmotion _emotion;
        [SerializeField, Range(0f, 1f)] private float _intensity = 1f;
        [SerializeField, Tooltip("Optional accent on stressed syllables. Neutral keeps the primary emotion.")]
        private VoiceEmotion _accent;
        [SerializeField, Range(0f, 1f), Tooltip("Visual reactions as fractions of the recording. Leave empty for uninterrupted gestures.")]
        private float[] _radioCues;

#if UNITY_EDITOR
        internal AudioClip[] Takes => _takes;
#endif

        public VoiceLine(AudioClip clip, VoiceEmotion emotion = VoiceEmotion.Neutral,
            VoiceEmotion accent = VoiceEmotion.Neutral, params float[] radioCues)
        {
            _takes = new[] { clip };
            _emotion = emotion;
            _accent = accent;
            _radioCues = radioCues;
        }

        public bool TryGetRadioElapsed(float progress, out float elapsed)
        {
            elapsed = float.PositiveInfinity;
            if (_radioCues == null) return false;
            foreach (float cue in _radioCues)
                if (cue >= 0f && cue <= progress)
                    elapsed = Mathf.Min(elapsed, progress - cue);
            return !float.IsPositiveInfinity(elapsed);
        }

        public AudioClip PickTake(System.Random random)
        {
            if (_takes == null) return null;
            AudioClip selected = null;
            int count = 0;
            foreach (var take in _takes)
                if (take && random.Next(++count) == 0)
                    selected = take;
            return selected;
        }

        public Vector4 Expression(FacialActing acting, float emphasis)
        {
            var primary = acting.Evaluate(_emotion, _intensity, emphasis);
            if (_accent == VoiceEmotion.Neutral) return primary;
            return Vector4.Lerp(primary, acting.Evaluate(_accent, _intensity, emphasis), emphasis * .5f);
        }

        public static Vector4 Sample(Vector4[] frames, float progress)
        {
            if (frames == null || frames.Length == 0) return Vector4.zero;
            float position = Mathf.Clamp01(progress) * (frames.Length - 1);
            int i = (int)position;
            return Vector4.Lerp(frames[i], frames[Mathf.Min(i + 1, frames.Length - 1)], position - i);
        }
    }
}
