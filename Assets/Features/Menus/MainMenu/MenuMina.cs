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
        private static readonly int Hair = Shader.PropertyToID("_MinaHair");
        private static readonly int Blast = Shader.PropertyToID("_Blast");

        private static readonly int Speech = Shader.PropertyToID("_MinaSpeech");
        private static readonly int Expression = Shader.PropertyToID("_MinaExpression");

        [SerializeField] private VoiceLine[] _lines;
        [SerializeField] private FacialActing _acting = new FacialActing();
        [SerializeField, Min(.001f)] private float _expressionResponse = .095f;
        [SerializeField, Min(.001f)] private float _mouthResponse = .024f;
        [Header("Push to talk")]
        [SerializeField] private AudioClip _press;
        [SerializeField] private AudioClip _release;
        [SerializeField, Range(0f, 1f)] private float _signalVolume = .45f;

        [Header("Radio fault (fractions of clip length)")]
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

        [Header("Hair")]
        [SerializeField, Range(0f, 4f)] private float _hairSwayPixels = 1.4f;
        [SerializeField, Range(0f, 4f)] private float _hairFlinchPixels = 3.8f;
        [SerializeField, Range(.05f, .5f)] private float _hairResponse = .24f;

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
        private readonly List<VoiceLine> _remaining = new List<VoiceLine>();
        private VoiceLine _lastLine;
        private VoiceLine _performing;
        private AudioClip _selected;
        private Vector4[] _frames;
        private Vector4 _mouth;
        private Vector4 _expression;
        private Vector2 _curl, _temple;
        private Vector2 _curlVelocity, _templeVelocity;
        private MenuBackdrop _backdrop;
        private AudioSource _voice;
        private AudioSource _signals;
        private bool _keyed;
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

        // Make room for the first syllable as the receiver comes up.
        internal bool IsBroadcasting => isActiveAndEnabled && (_speaking ?? (_selected && _gesture > 0f));

        private void Awake()
        {
            _backdrop = GetComponent<MenuBackdrop>();
#if UNITY_EDITOR
            BakeSpeech();
#endif
        }

#if UNITY_EDITOR
        public void BakeSpeech()
        {
            if (_lines == null) return;
            foreach (var line in _lines) line?.Bake();
        }
#endif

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
            if (_selected && !_keyed && t >= _lowerAt)
                squeeze *= 1f - Mathf.SmoothStep(0f, 1f, (t - _lowerAt) / _gripLead);
            float grip = Mathf.SmoothStep(0f, 1f, (_gesture - _gripLead) / _raiseSeconds);
            float signal = 0f;
            bool playing = _performing != null && _voice && _voice.isPlaying;
            float progress = playing ? (float)_voice.timeSamples / _voice.clip.samples : 0f;
            UpdatePerformance(playing, progress, grip);
            if (playing && _performing.CheckRadio)
            {
                float elapsed = progress - (progress >= _secondCut ? _secondCut : _firstCut);
                float loss = _signalLoss.Sample(elapsed);

                // Follow the LED dip with a glance and a small release of the push-to-talk grip.
                float check = _checkRadio.Sample(elapsed - _signalLoss.Duration);
                gaze = Vector2.Lerp(gaze, new Vector2(-2f, 2f), check);
                attention = Mathf.Lerp(attention, 1f, check);
                grip *= 1f - .32f * check;
                squeeze *= 1f - .9f * check;
                signal = check - loss;
            }
            float index = _indexMotion.Sample(t - _mapFlex);
            float middle = _middleMotion.Sample(t - _mapFlex - _middleDelay);
            float headBreath = Breath(t - _scarfDelay);
            UpdateHair(headBreath, attention);
            _backdrop.RuntimeMaterial.SetVector(Pose, new Vector4(Breath(t), headBreath, grip, attention));
            _backdrop.RuntimeMaterial.SetVector(Face, new Vector4(blink, gaze.x, gaze.y, signal));
            _backdrop.RuntimeMaterial.SetVector(Hands, new Vector4(squeeze, index, middle, 1f - grip));
        }

        private void UpdateHair(float breath, float attention)
        {
            var material = _backdrop.RuntimeMaterial;
            float flinch = material.GetVector(Blast).w * _hairFlinchPixels;
            // Follow the head in artwork space, then subtract its travel so only
            // the lag and rebound are added to the already moving portrait.
            Vector2 travel = new Vector2(-.33f, 1f) * flinch
                + new Vector2(-1f, .5f) * (attention * _hairSwayPixels);
            float sway = breath * _hairSwayPixels;
            float dt = Time.unscaledDeltaTime;
            _curl = Vector2.SmoothDamp(_curl, travel + new Vector2(-1f, .3f) * sway,
                ref _curlVelocity, _hairResponse, Mathf.Infinity, dt);
            _temple = Vector2.SmoothDamp(_temple, travel + new Vector2(.7f, .2f) * sway,
                ref _templeVelocity, .68f * _hairResponse, Mathf.Infinity, dt);

            Vector2 curl = Vector2.ClampMagnitude(_curl - travel, 4f);
            Vector2 temple = Vector2.ClampMagnitude(_temple - travel, 4f);
            material.SetVector(Hair, new Vector4(curl.x, curl.y, temple.x, temple.y));
        }

        private void UpdatePerformance(bool playing, float progress, float grip)
        {
            var frame = playing ? VoiceLine.Sample(_frames, progress) : Vector4.zero;
            var target = _performing != null ? _performing.Expression(_acting, frame.w) * grip : Vector4.zero;
            float dt = Time.unscaledDeltaTime;
            _expression = Vector4.Lerp(_expression, target, 1f - Mathf.Exp(-dt / _expressionResponse));
            frame.w = 1f;
            _mouth = Vector4.Lerp(_mouth, frame, 1f - Mathf.Exp(-dt / _mouthResponse));
            _mouth.w = 1f;
            _backdrop.RuntimeMaterial.SetVector(Speech, _mouth);
            _backdrop.RuntimeMaterial.SetVector(Expression, _expression);
        }

        public void ConfigureLines(params VoiceLine[] lines)
        {
            _lines = lines;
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
            if (_signals) _signals.Stop();
            ClearPerformance();
            ReleaseVoice();
        }

        private void PlaySignal(AudioClip cue)
        {
            if (!cue) return;
            if (!_signals)
            {
                var child = new GameObject("Radio Signals");
                child.transform.SetParent(transform, false);
                _signals = child.AddComponent<AudioSource>();
                _signals.playOnAwake = false;
            }
            _signals.volume = _signalVolume;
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
                _selected = NextClip(_random);
                _performing = _selected ? _lastLine : null;
                _frames = _performing?.FramesFor(_selected);
            }
            // Key once per message. A mid-line radio check is only a visual reaction.
            if (_selected && !_keyed && float.IsPositiveInfinity(_lowerAt) &&
                t >= _broadcastStart + _gripLead && !(_signals && _signals.isPlaying))
            {
                _keyed = true;
                PlaySignal(_press);
            }
            float playAt = _broadcastStart + duration + _preRoll;
            if (float.IsPositiveInfinity(_lowerAt) && t >= playAt && !(_signals && _signals.isPlaying))
            {
                var clip = _selected;
                if (clip)
                {
                    if (!_voice)
                    {
                        _voice = gameObject.AddComponent<AudioSource>();
                        _voice.playOnAwake = false;
                        _voice.pitch = 1f;
                    }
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
                PlaySignal(_release);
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
            if (_signals) _signals.Stop();
            ReleaseVoice();
            ClearPerformance();
            _mouth = _expression = Vector4.zero;
            _curl = _temple = _curlVelocity = _templeVelocity = Vector2.zero;
            if (!_backdrop || !_backdrop.RuntimeMaterial) return;
            _backdrop.RuntimeMaterial.SetVector(Hair, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Speech, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Expression, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Pose, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Face, Vector4.zero);
            _backdrop.RuntimeMaterial.SetVector(Hands, Vector4.zero);
        }
    }
}
