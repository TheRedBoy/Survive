using System;
using UnityEngine;

namespace Survive.Shelter
{
    [Serializable]
    public sealed class WeaponPresentation
    {
        [SerializeField] private WeaponDefinition _weapon;
        [SerializeField] private Sprite[] _muzzleFlashFrames = Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _muzzleFlashDuration = 0.165f;
        [SerializeField] private AudioClip[] _singleShotClips = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip _burstClip;
        [SerializeField] private AudioClip[] _actionClips = Array.Empty<AudioClip>();
        [SerializeField, Min(0f)] private float _actionDelaySeconds;
        [SerializeField] private AudioClip[] _reloadStartClips = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _reloadFinishClips = Array.Empty<AudioClip>();
        [SerializeField] private Vector2 _pitchRange = new Vector2(0.97f, 1.03f);

        public WeaponDefinition Weapon => _weapon;
        public Sprite[] MuzzleFlashFrames => _muzzleFlashFrames;
        public float MuzzleFlashDuration => _muzzleFlashDuration;
        public AudioClip[] SingleShotClips => _singleShotClips;
        public AudioClip BurstClip => _burstClip;
        public AudioClip[] ActionClips => _actionClips;
        public float ActionDelaySeconds => _actionDelaySeconds;
        public AudioClip[] ReloadStartClips => _reloadStartClips;
        public AudioClip[] ReloadFinishClips => _reloadFinishClips;
        public Vector2 PitchRange => _pitchRange;

        public AudioClip PickSingleShot(ref int index) => Pick(_singleShotClips, ref index);
        public AudioClip PickAction(ref int index) => Pick(_actionClips, ref index);
        public AudioClip PickReloadStart(ref int index) => Pick(_reloadStartClips, ref index);
        public AudioClip PickReloadFinish(ref int index) => Pick(_reloadFinishClips, ref index);

        public float RandomPitch()
        {
            float min = Mathf.Min(_pitchRange.x, _pitchRange.y);
            float max = Mathf.Max(_pitchRange.x, _pitchRange.y);
            if (max <= 0f)
                return 1f;
            return Mathf.Approximately(min, max) ? min : UnityEngine.Random.Range(min, max);
        }

        private static AudioClip Pick(AudioClip[] clips, ref int index)
        {
            if (clips == null || clips.Length == 0)
                return null;

            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip candidate = clips[(index + i) % clips.Length];
                if (candidate != null)
                {
                    index = (index + i + 1) % clips.Length;
                    return candidate;
                }
            }

            return null;
        }
    }
}
