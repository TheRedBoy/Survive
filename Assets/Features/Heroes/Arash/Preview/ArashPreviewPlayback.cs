using UnityEngine;

namespace Survive.Heroes
{
    [DisallowMultipleComponent]
    public sealed class ArashPreviewPlayback : MonoBehaviour
    {
        [SerializeField] private ArashRig _rig;
        [SerializeField, Range(0.1f, 1f)] private float _speed = 0.5f;

        private float _loopTime;

        public ArashRig Rig => _rig;
        public float Speed => _speed;

        public void Bind(ArashRig rig)
        {
            _rig = rig;
        }

        public void Seek(float playbackSeconds)
        {
            _loopTime = Mathf.Repeat(playbackSeconds * _speed, ArashRig.LoopDuration);
            _rig.SampleLoop(_loopTime);
        }

        private void Start()
        {
            Seek(0f);
        }

        private void Update()
        {
            _loopTime = Mathf.Repeat(_loopTime + Time.deltaTime * _speed, ArashRig.LoopDuration);
            _rig.SampleLoop(_loopTime);
        }
    }
}
