using UnityEngine;

namespace Survive.Enemies
{
    [CreateAssetMenu(menuName = "Survive/Enemy animation set")]
    public sealed class EnemyAnimationSet : ScriptableObject
    {
        [SerializeField] private Sprite[] _walkFrames;
        [SerializeField, Min(0.01f), Tooltip("Distance in world units for one full walk cycle at scale 1.")]
        private float _walkStride = 1f;
        [SerializeField] private Sprite[] _attackFrames;
        [SerializeField, Min(0.01f)] private float _attackFps = 11f;
        [SerializeField, Min(0), Tooltip("Zero-based frame index for contact with the barricade.")]
        private int _attackImpactIndex;
        [SerializeField, Min(0f), Tooltip("Horizontal reach of the hand on the impact frame at scale 1.")]
        private float _attackReach;
        [SerializeField] private Sprite[] _deathFrames;
        [SerializeField, Min(0.01f)] private float _deathFps = 9f;
        [SerializeField] private bool _facesRight = true;
        [SerializeField] private Sprite _fallbackSprite;

        public Sprite FallbackSprite => _fallbackSprite;
        public bool FacesRight => _facesRight;
        public float AttackDuration => (_attackFrames?.Length ?? 0) / _attackFps;
        public float AttackReach => _attackReach;
        public float AttackWindup => _attackFrames == null || _attackFrames.Length == 0
            ? 0f : Mathf.Clamp(_attackImpactIndex, 0, _attackFrames.Length - 1) / _attackFps;
        public float DeathDuration => (_deathFrames?.Length ?? 0) / _deathFps;

        public Sprite Walk(float distance)
        {
            if (_walkFrames == null || _walkFrames.Length == 0)
                return null;

            int frame = Mathf.FloorToInt(Mathf.Max(0f, distance) / _walkStride * _walkFrames.Length);
            return _walkFrames[frame % _walkFrames.Length];
        }

        public Sprite Attack(float seconds) => Sample(_attackFrames, _attackFps, seconds);
        public Sprite Death(float seconds) => Sample(_deathFrames, _deathFps, seconds);

        private static Sprite Sample(Sprite[] frames, float fps, float seconds)
        {
            if (frames == null || frames.Length == 0)
                return null;

            int frame = Mathf.FloorToInt(Mathf.Max(0f, seconds) * fps);
            return frames[Mathf.Min(frame, frames.Length - 1)];
        }
    }
}
