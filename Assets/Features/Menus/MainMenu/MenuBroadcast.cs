using System.Collections.Generic;
using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent]
    public sealed class MenuBroadcast : MonoBehaviour
    {
        [SerializeField] private MenuAudioConfig _config;
        [SerializeField] private AudioSource _voice;
        [SerializeField] private AudioSource _signals;
        [SerializeField, HideInInspector] private Track[] _tracks;

        [System.Serializable]
        private struct Track
        {
            public AudioClip Clip;
            public Vector4[] Frames;
        }

        [Header("Broadcast (seconds)")]
        [SerializeField, Min(0f)] private float _firstBroadcast = 1.64f;
        [SerializeField, Min(.01f)] private float _gripLead = .16f;
        [SerializeField, Min(.01f)] private float _raiseSeconds = .54f;
        [SerializeField, Min(.01f)] private float _lowerSeconds = .68f;
        [SerializeField, Min(0f)] private float _preRoll = .15f;
        [SerializeField, Min(0f)] private float _postRoll = .15f;
        [SerializeField, Min(0f)] private float _firstSilentSeconds = 1.36f;
        [SerializeField, Tooltip("Silent preview duration range after the first broadcast.")]
        private Vector2 _speakingSeconds = new Vector2(1.1f, 2.5f);
        [SerializeField, Tooltip("Rest after fully lowering the receiver.")]
        private Vector2 _broadcastGap = new Vector2(5f, 11f);

        private readonly System.Random _random = new System.Random();
        private readonly List<VoiceLine> _remaining = new List<VoiceLine>();
        private VoiceLine[] _overrideLines;
        private VoiceLine _lastLine;
        private VoiceLine _performing;
        private AudioClip _selected;
        private Vector4[] _frames;
        private bool _keyed;
        private float _broadcastStart;
        private float _lowerAt;
        private float _gesture;
        private bool _first;
        private bool? _speaking;
        private bool _active;

        // Make room for the first syllable as the receiver comes up.
        public bool IsBroadcasting => _active && isActiveAndEnabled && (_speaking ?? (_selected && _gesture > 0f));

        internal VoiceLine Performing => _performing;
        internal float Grip => Mathf.SmoothStep(0f, 1f, (_gesture - _gripLead) / _raiseSeconds);
        internal float Squeeze { get; private set; }
        internal Vector4 SpeechFrame { get; private set; }
        internal float RadioElapsed { get; private set; } = float.PositiveInfinity;

        public void Configure(MenuAudioConfig config, AudioSource voice, AudioSource signals)
        {
            _config = config;
            _voice = voice;
            _signals = signals;
        }

#if UNITY_EDITOR
        private void Awake() => BakeSpeech();

        public void BakeSpeech()
        {
            if (!_config || _config.Lines == null) return;
            var tracks = new List<Track>();
            foreach (var line in _config.Lines)
            {
                if (line?.Takes == null) continue;
                foreach (var clip in line.Takes)
                {
                    if (!clip) continue;
                    var frames = SpeechAnalysis.Analyze(clip);
                    if (frames == null || frames.Length == 0)
                        throw new System.InvalidOperationException($"Could not analyze {clip.name}. Use Decompress On Load.");
                    tracks.Add(new Track { Clip = clip, Frames = frames });
                }
            }
            _tracks = tracks.ToArray();
        }
#endif

        private Vector4[] FramesFor(AudioClip clip)
        {
            if (_tracks != null)
                foreach (var track in _tracks)
                    if (track.Clip == clip) return track.Frames;
#if UNITY_EDITOR
            if (clip) return SpeechAnalysis.Analyze(clip);
#endif
            return null;
        }

        internal void Begin()
        {
            _active = true;
            _broadcastStart = _firstBroadcast;
            _lowerAt = float.PositiveInfinity;
            _first = true;
            _gesture = 0f;
        }

        internal void Advance(float t)
        {
            if (!isActiveAndEnabled) return;
            if (!_active) Begin();
            UpdateReceiver(t);
            Squeeze = Mathf.SmoothStep(0f, 1f, _gesture / _gripLead);
            if (_selected && !_keyed && t >= _lowerAt)
                Squeeze *= 1f - Mathf.SmoothStep(0f, 1f, (t - _lowerAt) / _gripLead);

            SpeechFrame = Vector4.zero;
            RadioElapsed = float.PositiveInfinity;
            if (_performing == null || !_voice.isPlaying) return;
            float progress = (float)_voice.timeSamples / _voice.clip.samples;
            SpeechFrame = VoiceLine.Sample(_frames, progress);
            if (_performing.TryGetRadioElapsed(progress, out float elapsed))
                RadioElapsed = elapsed;
        }

        public void ConfigureLines(params VoiceLine[] lines)
        {
            _overrideLines = lines;
            _remaining.Clear();
            _lastLine = null;
        }

        private AudioClip NextClip(System.Random random)
        {
            var lines = _overrideLines ?? (_config ? _config.Lines : null);
            if (lines == null) return null;
            if (_remaining.Count == 0)
            {
                _remaining.AddRange(lines);
                // Put the previous line last so we can exclude it until another line plays.
                if (_lastLine != null && _remaining.Remove(_lastLine))
                    _remaining.Add(_lastLine);
            }

            while (_remaining.Count > 0)
            {
                int choices = _remaining.Count;
                if (choices > 1 && _remaining[choices - 1] == _lastLine) choices--;
                int index = random.Next(choices);
                var line = _remaining[index];
                _remaining.RemoveAt(index);
                var clip = line?.PickTake(random);
                if (!clip) continue;
                _lastLine = line;
                return clip;
            }
            return null;
        }

        // Once connected, the caller owns speech and playback for this instance.
        public void SetSpeaking(bool speaking)
        {
            _speaking = speaking;
            StopPlayback();
        }

        private void OnDisable() => End();

        internal void End()
        {
            _active = false;
            _gesture = Squeeze = 0f;
            SpeechFrame = Vector4.zero;
            RadioElapsed = float.PositiveInfinity;
            StopPlayback();
        }

        private void StopPlayback()
        {
            if (_signals) _signals.Stop();
            ClearPerformance();
            ReleaseVoice();
        }

        private void PlaySignal(AudioClip cue)
        {
            if (!cue || !_signals) return;
            _signals.clip = cue;
            _signals.Play();
        }

        private void UpdateReceiver(float t)
        {
            float duration = _gripLead + _raiseSeconds;
            if (_speaking.HasValue)
            {
                float step = Time.unscaledDeltaTime;
                if (!_speaking.Value && _gesture > _gripLead)
                    step *= _raiseSeconds / _lowerSeconds;
                _gesture = Mathf.MoveTowards(_gesture, _speaking.Value ? duration : 0f, step);
                return;
            }

            // Choose at grip onset so the expression can lead the first syllable.
            if (t >= _broadcastStart && !_selected && float.IsPositiveInfinity(_lowerAt))
            {
                _selected = _voice && _config ? NextClip(_random) : null;
                _performing = _selected ? _lastLine : null;
                _frames = _selected ? FramesFor(_selected) : null;
            }
            // Key once per message. A mid-line radio check is only a visual reaction.
            if (_selected && !_keyed && float.IsPositiveInfinity(_lowerAt) &&
                t >= _broadcastStart + _gripLead && !(_signals && _signals.isPlaying))
            {
                _keyed = true;
                PlaySignal(_config.Press);
            }
            float playAt = _broadcastStart + duration + _preRoll;
            if (float.IsPositiveInfinity(_lowerAt) && t >= playAt && !(_signals && _signals.isPlaying))
            {
                var clip = _selected;
                if (clip)
                {
                    _voice.clip = clip;
                    _voice.Play();
                    _lowerAt = t + clip.length + _postRoll;
                }
                else
                {
                    ReleaseVoice();
                    _lowerAt = playAt + (_first ? _firstSilentSeconds : Interval(_speakingSeconds)) + _postRoll;
                }
                _first = false;
            }

            float lowering = t - _lowerAt;
            if (_keyed && lowering >= 0f && !(_voice && _voice.isPlaying))
            {
                _keyed = false;
                PlaySignal(_config.Release);
            }
            if (lowering >= _lowerSeconds + _gripLead)
            {
                ClearPerformance();
                _broadcastStart = t + Interval(_broadcastGap);
                _lowerAt = float.PositiveInfinity;
                _gesture = 0f;
            }
            else if (lowering >= _lowerSeconds)
                _gesture = _gripLead - (lowering - _lowerSeconds);
            else if (lowering >= 0f)
                _gesture = duration - _raiseSeconds * lowering / _lowerSeconds;
            else
                _gesture = Mathf.Clamp(t - _broadcastStart, 0f, duration);
        }

        private void ClearPerformance()
        {
            _keyed = false;
            _selected = null;
            _performing = null;
            _frames = null;
        }

        private void ReleaseVoice()
        {
            if (!_voice) return;
            _voice.Stop();
            _voice.clip = null;
        }

        private float Interval(Vector2 range) =>
            Mathf.Max(0f, Mathf.Lerp(range.x, range.y, (float)_random.NextDouble()));
    }
}
