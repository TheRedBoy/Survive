using UnityEngine;

namespace Survive.Enemies
{
    [CreateAssetMenu(menuName = "Survive/Enemy animation set")]
    public sealed class EnemyAnimationSet : ScriptableObject
    {
        [SerializeField] private Sprite[] _walkFrames;
        [SerializeField, Min(0.01f)] private float _walkFps = 7.5f;
        [SerializeField] private Sprite[] _attackFrames;
        [SerializeField, Min(0.01f)] private float _attackFps = 11f;
        [SerializeField] private Sprite[] _deathFrames;
        [SerializeField, Min(0.01f)] private float _deathFps = 9f;
        [SerializeField] private bool _facesRight = true;
        [SerializeField] private Sprite _fallbackSprite;

        public Sprite FallbackSprite => _fallbackSprite;
        public bool FacesRight => _facesRight;
        public float AttackDuration => (_attackFrames?.Length ?? 0) / _attackFps;
        public float DeathDuration => (_deathFrames?.Length ?? 0) / _deathFps;

        public Sprite Walk(float seconds) => Sample(_walkFrames, _walkFps, seconds, true);
        public Sprite Attack(float seconds) => Sample(_attackFrames, _attackFps, seconds, false);
        public Sprite Death(float seconds) => Sample(_deathFrames, _deathFps, seconds, false);

        private static Sprite Sample(Sprite[] frames, float fps, float seconds, bool loop)
        {
            if (frames == null || frames.Length == 0)
                return null;

            int frame = Mathf.FloorToInt(Mathf.Max(0f, seconds) * fps);
            return frames[loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1)];
        }
    }
}
