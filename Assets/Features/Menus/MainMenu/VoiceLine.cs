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
        [SerializeField] private bool _checkRadio;
        [SerializeField, HideInInspector] private Track[] _tracks;

        [System.Serializable]
        private struct Track
        {
            public AudioClip Clip;
            public Vector4[] Frames;
        }

        public VoiceLine(AudioClip clip, VoiceEmotion emotion = VoiceEmotion.Neutral,
            VoiceEmotion accent = VoiceEmotion.Neutral, bool checkRadio = false)
        {
            _takes = new[] { clip };
            _emotion = emotion;
            _accent = accent;
            _checkRadio = checkRadio;
        }

        public bool CheckRadio => _checkRadio;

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

        public Vector4[] FramesFor(AudioClip clip)
        {
            if (_tracks != null)
                foreach (var track in _tracks)
                    if (track.Clip == clip) return track.Frames;
#if UNITY_EDITOR
            // In Play Mode a designer may swap a take after the scene has loaded.
            if (clip) return SpeechAnalysis.Analyze(clip);
#endif
            return null;
        }

        public static Vector4 Sample(Vector4[] frames, float progress)
        {
            if (frames == null || frames.Length == 0) return Vector4.zero;
            float position = Mathf.Clamp01(progress) * (frames.Length - 1);
            int i = (int)position;
            return Vector4.Lerp(frames[i], frames[Mathf.Min(i + 1, frames.Length - 1)], position - i);
        }

#if UNITY_EDITOR
        public void Bake()
        {
            if (_takes == null) return;
            _tracks = new Track[_takes.Length];
            for (int i = 0; i < _takes.Length; i++)
            {
                var clip = _takes[i];
                if (!clip) continue;
                var frames = SpeechAnalysis.Analyze(clip);
                if (frames == null || frames.Length == 0)
                    throw new System.InvalidOperationException($"Could not analyze {clip.name}. Use Decompress On Load.");
                _tracks[i] = new Track { Clip = clip, Frames = frames };
            }
        }
#endif
    }
}
