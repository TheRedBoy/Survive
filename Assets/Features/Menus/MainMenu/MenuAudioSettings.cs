using UnityEngine;
using UnityEngine.Audio;

namespace Survive.Menus
{
    public enum AudioChannel { Master, Music, SFX, Voice, Ambience }

    [DisallowMultipleComponent]
    public sealed class MenuAudioSettings : MonoBehaviour
    {
        private const string Prefix = "Survive.Audio.";
        private const string MutedKey = Prefix + "Muted";
        private const float SilenceDb = -80f;
        private static readonly string[] Parameters =
            { "MasterVolume", "MusicVolume", "SFXVolume", "VoiceVolume", "AmbienceVolume" };

        [SerializeField] private AudioMixer _mixer;

        private readonly int[] _volumes = new int[Parameters.Length];
        private bool _muted;
        private bool _dirty;

        public bool Muted
        {
            get => _muted;
            set
            {
                if (_muted == value) return;
                _muted = value;
                _dirty = true;
                Apply(AudioChannel.Master);
            }
        }

#if UNITY_EDITOR
        public void Configure(AudioMixer mixer) => _mixer = mixer;
#endif

        private void Awake()
        {
            _muted = PlayerPrefs.GetInt(MutedKey, 0) != 0;
            for (int i = 0; i < Parameters.Length; i++)
            {
                int saved = PlayerPrefs.GetInt(Prefix + Parameters[i], DefaultVolume((AudioChannel)i));
                _volumes[i] = Mathf.Clamp(saved, 0, 100);
            }
        }

        private void Start()
        {
            for (int i = 0; i < Parameters.Length; i++)
                Apply((AudioChannel)i);
        }

        public int GetVolume(AudioChannel channel) => _volumes[(int)channel];

        public void SetVolume(AudioChannel channel, int percent)
        {
            percent = Mathf.Clamp(percent, 0, 100);
            if (GetVolume(channel) == percent) return;
            _volumes[(int)channel] = percent;
            _dirty = true;
            Apply(channel);
        }

        public void ResetDefaults()
        {
            for (int i = 0; i < Parameters.Length; i++)
                SetVolume((AudioChannel)i, DefaultVolume((AudioChannel)i));
            Muted = false;
        }

        public void Save()
        {
            if (!_dirty) return;
            for (int i = 0; i < Parameters.Length; i++)
                PlayerPrefs.SetInt(Prefix + Parameters[i], _volumes[i]);
            PlayerPrefs.SetInt(MutedKey, _muted ? 1 : 0);
            PlayerPrefs.Save();
            _dirty = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnDisable() => Save();

        private static int DefaultVolume(AudioChannel channel) => channel == AudioChannel.Music ? 50 : 100;

        private void Apply(AudioChannel channel)
        {
            // The music source already plays at half volume. Its 50% setting needs unity gain.
            int percent = _muted && channel == AudioChannel.Master ? 0 : GetVolume(channel);
            float gain = (float)percent / DefaultVolume(channel);
            _mixer.SetFloat(Parameters[(int)channel], gain == 0f ? SilenceDb : 20f * Mathf.Log10(gain));
        }
    }
}
