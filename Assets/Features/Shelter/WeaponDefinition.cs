using Survive.Domain;
using UnityEngine;

namespace Survive.Shelter
{
    // Pure-data weapon asset shared across menu rules and combat. Do not add visual or audio references here.
    [CreateAssetMenu(menuName = "Survive/Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable weapon identifier used by Armory and future save schemas.")]
        private string _id = "";
        [SerializeField, Tooltip("Persian display name shown in UI.")]
        private string _displayName = "";
        [SerializeField, Tooltip("Locked class slug matching HeroDefinition.WeaponRole (e.g. rifle, shotgun).")]
        private string _weaponClass = "";

        [SerializeField] private bool _enabled = true;
        [SerializeField, Min(0), Tooltip("Price in supplies.")] private int _cost;
        [SerializeField, Min(0f), Tooltip("Planning only. Does not affect hits.")] private float _accuracy;

        [Header("On-hit damage over time")]
        [SerializeField, Min(0)] private int _damagePerSecond;
        [SerializeField, Min(0)] private int _durationSeconds;

        [Header("Damage & Cadence")]
        [SerializeField, Min(1), Tooltip("Base damage dealt per fired round or shotgun blast inside OptimalRange.")]
        private int _damagePerShot = 10;
        [SerializeField, Min(1), Tooltip("Number of rounds fired per trigger pull (1 for single shot, 3 for 3-round burst).")]
        private int _burstCount = 1;
        [SerializeField, Min(0f), Tooltip("Seconds between rounds inside a burst (e.g. 0.083s for AK 3-round burst).")]
        private float _intraBurstInterval = 0f;
        [SerializeField, Min(0.05f), Tooltip("Post-burst cooldown in seconds before the next trigger pull.")]
        private float _fireInterval = 1f;

        [Header("Magazine & Reload")]
        [SerializeField, Min(0), Tooltip("Rounds per magazine. Zero means continuous fire with no reload.")]
        private int _magazineSize = 0;
        [SerializeField, Min(0f), Tooltip("Base reload time in seconds when the magazine empties.")]
        private float _reloadSeconds = 0f;

        [Header("Range & Ballistics")]
        [SerializeField, Min(0.5f), Tooltip("Full-damage Euclidean distance in world units.")]
        private float _optimalRange = 4f;
        [SerializeField, Min(WeaponProfile.MinimumBarricadeReach), Tooltip("Hard Euclidean reach in world units (>= 6.35u so F1-F4 reach the barricade).")]
        private float _maxRange = WeaponProfile.MinimumBarricadeReach;
        [SerializeField, Range(0.25f, 1f), Tooltip("Damage multiplier floor reached at MaxRange.")]
        private float _minFalloffMultiplier = 1f;
        [SerializeField, Min(0f), Tooltip("Pushback distance along +X in world units per hit.")]
        private float _knockback = 0f;
        [SerializeField, Range(0f, 90f), Tooltip("Downward aim threshold in degrees before the steep-angle interval penalty applies.")]
        private float _steepAngleDegrees = 48f;
        [SerializeField, Min(1f), Tooltip("Fire interval multiplier applied when aiming steeper than SteepAngleDegrees.")]
        private float _steepAngleIntervalMultiplier = 1.25f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string WeaponClass => _weaponClass;
        public bool Enabled => _enabled;
        public int Cost => _cost;
        public float Accuracy => _accuracy;
        public int DamagePerSecond => _damagePerSecond;
        public int DurationSeconds => _durationSeconds;
        public int DamagePerShot => _damagePerShot;
        public int BurstCount => _burstCount;
        public float IntraBurstInterval => _intraBurstInterval;
        public float FireInterval => _fireInterval;
        public int MagazineSize => _magazineSize;
        public float ReloadSeconds => _reloadSeconds;
        public float OptimalRange => _optimalRange;
        public float MaxRange => _maxRange;
        public float MinFalloffMultiplier => _minFalloffMultiplier;
        public float Knockback => _knockback;
        public float SteepAngleDegrees => _steepAngleDegrees;
        public float SteepAngleIntervalMultiplier => _steepAngleIntervalMultiplier;

        public string ValidationError()
        {
            if (_cost < 0) return "Cost cannot be negative.";
            if (!(_accuracy >= 0f) || float.IsInfinity(_accuracy)) return "Accuracy must be a nonnegative number.";
            if (_damagePerShot < 1) return "Damage per shot must be at least one.";
            if (_burstCount < 1) return "A burst needs at least one round.";
            if (!(_intraBurstInterval >= 0f) || float.IsInfinity(_intraBurstInterval)) return "Round spacing must be a nonnegative number.";
            if (!(_fireInterval >= 0.05f) || float.IsInfinity(_fireInterval)) return "Cooldown must be at least 0.05 seconds.";
            if (_damagePerSecond < 0 || _durationSeconds < 0) return "Damage per second and duration cannot be negative.";
            return null;
        }

        private void OnValidate()
        {
            _maxRange = Mathf.Max(_maxRange, WeaponProfile.MinimumBarricadeReach);
            _maxRange = Mathf.Max(_maxRange, _optimalRange);
        }

        public WeaponProfile CreateProfile() => new WeaponProfile(
            _id,
            _weaponClass,
            _damagePerShot,
            _burstCount,
            _intraBurstInterval,
            _fireInterval,
            _magazineSize,
            _reloadSeconds,
            _optimalRange,
            _maxRange,
            _minFalloffMultiplier,
            _knockback,
            _steepAngleDegrees,
            _steepAngleIntervalMultiplier,
            _enabled,
            _damagePerSecond,
            _durationSeconds);
    }
}
