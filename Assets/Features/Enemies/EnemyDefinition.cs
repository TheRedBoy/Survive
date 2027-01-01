using UnityEngine;

namespace Survive.Enemies
{
    [CreateAssetMenu(menuName = "Survive/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, Tooltip("Leave empty to use the animated Walker.")] private Sprite _model;
        [SerializeField, Min(1)] private int _health = 40;
        [SerializeField, Tooltip("World units per second before slows.")] private float _moveSpeed = 2.3f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Sprite Model => _model;
        public int Health => _health;
        public float MoveSpeed => _moveSpeed;

        public string ValidationError()
        {
            if (string.IsNullOrWhiteSpace(_id)) return "Enemy ID is required.";
            if (string.IsNullOrWhiteSpace(_displayName)) return "Enemy name is required.";
            if (_health <= 0) return "Health must be positive.";
            if (!(_moveSpeed > 0) || float.IsInfinity(_moveSpeed)) return "Speed must be finite and positive.";
            return null;
        }
    }
}
