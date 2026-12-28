using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class CommanderPresentation : MonoBehaviour
    {
        [SerializeField] private Sprite[] _idleFrames;
        [SerializeField, Min(0.01f)] private float _idleFps = 1.5f;
        [SerializeField] private Sprite[] _radioFrames;
        [SerializeField, Min(0.01f)] private float _radioFps = 3f;

        private SpriteRenderer _visual;
        private bool _calling;
        private float _elapsed;

        private void Awake() => _visual = GetComponent<SpriteRenderer>();

        private void OnEnable()
        {
            _calling = false;
            _elapsed = 0f;
            Advance(0f);
        }

        public void TriggerCommandCall()
        {
            if (!isActiveAndEnabled || _radioFrames == null || _radioFrames.Length == 0)
                return;

            _calling = true;
            _elapsed = 0f;
            Advance(0f);
        }

        private void Update() => Advance(Time.deltaTime);

        private void Advance(float seconds)
        {
            _elapsed += seconds;
            if (_calling && _elapsed >= _radioFrames.Length / _radioFps)
            {
                _elapsed -= _radioFrames.Length / _radioFps;
                _calling = false;
            }

            Sprite[] frames = _calling ? _radioFrames : _idleFrames;
            if (frames == null || frames.Length == 0)
                return;

            float fps = _calling ? _radioFps : _idleFps;
            Sprite frame = frames[Mathf.FloorToInt(_elapsed * fps) % frames.Length];
            if (_visual.sprite != frame)
                _visual.sprite = frame;
        }
    }
}
