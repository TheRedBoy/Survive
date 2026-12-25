using System.Collections.Generic;
using UnityEngine;

namespace Survive.Menus
{
    [DisallowMultipleComponent, RequireComponent(typeof(MenuBackdrop))]
    public sealed class MenuMina : MonoBehaviour
    {
        private static readonly int Pose = Shader.PropertyToID("_MinaPose");
        private static readonly int Face = Shader.PropertyToID("_MinaFace");
        private static readonly int Hands = Shader.PropertyToID("_MinaHands");

        [SerializeField] private Line[] _lines;
        [Header("Radio fault (fractions of clip length)")]
        [SerializeField] private AudioClip _radioCutout;
        [SerializeField, Range(0f, 1f)] private float _firstCut = .071f;
        [SerializeField, Range(0f, 1f)] private float _secondCut = .626f;
        [SerializeField] private Motion _signalLoss = new Motion(.004f, .015f, .004f);
        [SerializeField] private Motion _checkRadio = new Motion(.022f, .055f, .038f);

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

        [Header("Breathing")]
        [SerializeField, Min(1f)] private float _breathSeconds = 2.4f;
        [SerializeField, Min(0f)] private float _scarfDelay = .14f;

        [Header("Eyes and head (seconds)")]
        [SerializeField, Min(0f)] private float _firstBlink = 1.8f;
        [SerializeField] private Vector2 _blinkInterval = new Vector2(3f, 7f);
        [SerializeField] private Motion _blinkMotion = new Motion(.07f, .07f, .13f);
        [SerializeField, Min(0f)] private float _doubleBlinkGap = .12f;
        [SerializeField, Min(0f)] private float _firstGlance = 3.2f;
        [SerializeField] private Vector2 _glanceInterval = new Vector2(6f, 11f);
        [SerializeField] private Motion _eyeMotion = new Motion(.09f, .59f, .12f);
        [SerializeField, Min(0f)] private float _headDelay = .08f;
        [SerializeField] private Motion _headMotion = new Motion(.32f, .33f, .42f);

        [Header("Map hand (seconds)")]
        [SerializeField, Min(0f)] private float _firstMapFlex = 1.15f;
        [SerializeField] private Vector2 _mapFlexInterval = new Vector2(7f, 13f);
        [SerializeField] private Motion _indexMotion = new Motion(.38f, .19f, .58f);
        [SerializeField, Min(0f)] private float _middleDelay = .18f;
        [SerializeField] private Motion _middleMotion = new Motion(.44f, .18f, .65f);

        private readonly System.Random _random = new System.Random();
        private readonly List<Line> _remaining = new List<Line>();
        private Line _lastLine;
        private MenuBackdrop _backdrop;
        private AudioSource _voice;
        private float _start;
        private float _blink;
        private float _glance;
        private float _mapFlex;
        private bool _secondBlink;
        private Vector2 _target;
        private float _broadcastStart;
        private float _lowerAt;
        private float _gesture;
        private bool _first;
        private bool? _speaking;

        private void Awake() => _backdrop = GetComponent<MenuBackdrop>();

        private void OnEnable()
        {
            _start = Time.unscaledTime;
            _blink = _firstBlink;
            _secondBlink = false;
            _glance = _firstGlance;
            _target = new Vector2(2f, -.8f);
            _broadcastStart = _firstBroadcast;
            _lowerAt = float.PositiveInfinity;
            _first = true;
            _gesture = 0f;
            _mapFlex = _firstMapFlex;
            if (_backdrop.RuntimeMaterial)
                _backdrop.RuntimeMaterial.SetVector(Hands, new Vector4(0f, 0f, 0f, 1f));
        }

        private void Update()
        {
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;

            float t = Time.unscaledTime - _start;
            if (t >= _blink + _blinkMotion.Duration)
            {
                _secondBlink = !_secondBlink && _random.NextDouble() < .15;
                _blink = _secondBlink ? t + _doubleBlinkGap : Mathf.Max(t, _blink + Interval(_blinkInterval));
            }
            if (t >= _glance + Mathf.Max(_eyeMotion.Duration, _headDelay + _headMotion.Duration))
            {
                _glance = Mathf.Max(t, _glance + Interval(_glanceInterval));
                _target = _random.Next(2) == 0 ? new Vector2(-1f, 2f) : new Vector2(2f, -.8f);
            }
            if (t >= _mapFlex + Mathf.Max(_indexMotion.Duration, _middleDelay + _middleMotion.Duration))
                _mapFlex = Mathf.Max(t, _mapFlex + Interval(_mapFlexInterval));

            Vector2 gaze = _target * _eyeMotion.Sample(t - _glance);
            float attention = _headMotion.Sample(t - _glance - _headDelay);
            float blink = _blinkMotion.Sample(t - _blink);

            UpdateReceiver(t);
            float squeeze = Mathf.SmoothStep(0f, 1f, _gesture / _gripLead);
            float grip = Mathf.SmoothStep(0f, 1f, (_gesture - _gripLead) / _raiseSeconds);
            float signal = 0f;
            if (_radioCutout && _voice && _voice.clip == _radioCutout && _voice.isPlaying)
            {
                float progress = (float)_voice.timeSamples / _radioCutout.samples;
                float elapsed = progress - (progress >= _secondCut ? _secondCut : _firstCut);
                float loss = _signalLoss.Sample(elapsed);
                _voice.volume = 1f - loss;

                // Follow the interruption with a glance and a small release of the push-to-talk grip.
                float check = _checkRadio.Sample(elapsed - _signalLoss.Duration);
                gaze = Vector2.Lerp(gaze, new Vector2(-2f, 2f), check);
                attention = Mathf.Lerp(attention, 1f, check);
                grip *= 1f - .32f * check;
                squeeze *= 1f - .9f * check;
                signal = check - loss;
            }
            float index = _indexMotion.Sample(t - _mapFlex);
            float middle = _middleMotion.Sample(t - _mapFlex - _middleDelay);
            _backdrop.RuntimeMaterial.SetVector(Pose, new Vector4(Breath(t), Breath(t - _scarfDelay), grip, attention));
            _backdrop.RuntimeMaterial.SetVector(Face, new Vector4(blink, gaze.x, gaze.y, signal));
            _backdrop.RuntimeMaterial.SetVector(Hands, new Vector4(squeeze, index, middle, 1f - grip));
        }

        public void ConfigureLines(AudioClip[][] lines)
        {
            _lines = lines == null ? null : System.Array.ConvertAll(lines, takes => new Line(takes));
            _remaining.Clear();
            _lastLine = null;
        }

        private AudioClip NextClip(System.Random random)
        {
            if (_lines == null) return null;
            if (_remaining.Count == 0)
            {
                _remaining.AddRange(_lines);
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
            ReleaseVoice();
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

            float playAt = _broadcastStart + duration + _preRoll;
            if (float.IsPositiveInfinity(_lowerAt) && t >= playAt)
            {
                // Pick the clip once per broadcast. Inspector changes apply to the next line.
                var clip = NextClip(_random);
                if (clip)
                {
                    if (!_voice)
                    {
                        _voice = gameObject.AddComponent<AudioSource>();
                        _voice.playOnAwake = false;
                        _voice.pitch = 1f;
                    }
                    _voice.clip = clip;
                    _voice.volume = 1f;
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
            if (lowering >= _lowerSeconds + _gripLead)
            {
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

        private void ReleaseVoice()
        {
            if (!_voice) return;
            _voice.Stop();
            Destroy(_voice);
            _voice = null;
        }

        private float Breath(float seconds)
        {
            // Normalized inhale and exhale follow the same cycle for the scarf and body.
            float cycle = Mathf.Max(0f, seconds) / _breathSeconds;
            float phase = cycle + .04f * Mathf.Sin(cycle * 3.4f) - .035f * Mathf.Sin(cycle * 1.9f);
            float depth = .92f + .08f * Mathf.Sin(cycle * 2.2f);
            return depth * Pulse(phase % 1f, .37f, .41f, 1f);
        }

        private float Interval(Vector2 range) =>
            Mathf.Max(0f, Mathf.Lerp(range.x, range.y, (float)_random.NextDouble()));

        [System.Serializable]
        private sealed class Line
        {
            [SerializeField] private AudioClip[] _takes;

            public Line(AudioClip[] takes) => _takes = takes;

            public AudioClip PickTake(System.Random random)
            {
                if (_takes == null) return null;
                // Reservoir sampling gives every assigned take equal odds, ignoring empty slots.
                AudioClip selected = null;
                int count = 0;
                foreach (var take in _takes)
                    if (take && random.Next(++count) == 0)
                        selected = take;
                return selected;
            }
        }

        [System.Serializable]
        private struct Motion
        {
            [SerializeField, Min(.001f)] private float _rise;
            [SerializeField, Min(0f)] private float _hold;
            [SerializeField, Min(.001f)] private float _fall;

            public Motion(float rise, float hold, float fall)
            {
                _rise = rise;
                _hold = hold;
                _fall = fall;
            }

            public float Duration => _rise + _hold + _fall;
            public float Sample(float t) => Pulse(t, _rise, _rise + _hold, Duration);
        }

        private static float Pulse(float time, float peak, float release, float end) =>
            time < peak ? Mathf.SmoothStep(0f, 1f, time / peak)
                        : Mathf.SmoothStep(1f, 0f, (time - release) / (end - release));

        private void OnDisable()
        {
            ReleaseVoice();
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;
            _backdrop.RuntimeMaterial.SetVector(Pose, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Face, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Hands, Vector4.zero);
        }
    }
}
