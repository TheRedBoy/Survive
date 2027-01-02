using System;

namespace Survive.Domain
{
    // Pure-C# immutable weapon stats snapshot. Free of Unity lifecycle and asset references.
    public sealed class WeaponProfile
    {
        public const float MinimumBarricadeReach = 6.35f;

        public string Id { get; }
        public string WeaponClass { get; }
        public bool Enabled { get; }
        public int DamagePerSecond { get; }
        public int DurationSeconds { get; }
        public int DamagePerShot { get; }
        public int BurstCount { get; }
        public float IntraBurstInterval { get; }
        public float FireInterval { get; }
        public int MagazineSize { get; }
        public float ReloadSeconds { get; }
        public float OptimalRange { get; }
        public float MaxRange { get; }
        public float MinFalloffMultiplier { get; }
        public float Knockback { get; }
        public float SteepAngleDegrees { get; }
        public float SteepAngleIntervalMultiplier { get; }

        public float CycleSeconds => (BurstCount - 1) * IntraBurstInterval + FireInterval;
        public float RawDps => (BurstCount * DamagePerShot) / CycleSeconds;

        public WeaponProfile(
            string id,
            string weaponClass,
            int damagePerShot,
            int burstCount,
            float intraBurstInterval,
            float fireInterval,
            int magazineSize,
            float reloadSeconds,
            float optimalRange,
            float maxRange,
            float minFalloffMultiplier,
            float knockback,
            float steepAngleDegrees = 48f,
            float steepAngleIntervalMultiplier = 1.25f,
            bool enabled = true,
            int damagePerSecond = 0,
            int durationSeconds = 0)
        {
            if (damagePerShot <= 0)
                throw new ArgumentOutOfRangeException(nameof(damagePerShot));
            if (burstCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(burstCount));
            if (!(intraBurstInterval >= 0f) || float.IsInfinity(intraBurstInterval))
                throw new ArgumentOutOfRangeException(nameof(intraBurstInterval));
            if (!(fireInterval > 0f) || float.IsInfinity(fireInterval))
                throw new ArgumentOutOfRangeException(nameof(fireInterval));
            if (magazineSize < 0)
                throw new ArgumentOutOfRangeException(nameof(magazineSize));
            if (!(reloadSeconds >= 0f) || float.IsInfinity(reloadSeconds))
                throw new ArgumentOutOfRangeException(nameof(reloadSeconds));
            if (!(optimalRange > 0f) || float.IsInfinity(optimalRange))
                throw new ArgumentOutOfRangeException(nameof(optimalRange));
            if (!(maxRange >= optimalRange) || float.IsInfinity(maxRange))
                throw new ArgumentOutOfRangeException(nameof(maxRange));
            if (!(minFalloffMultiplier > 0f && minFalloffMultiplier <= 1f))
                throw new ArgumentOutOfRangeException(nameof(minFalloffMultiplier));
            if (!(knockback >= 0f) || float.IsInfinity(knockback))
                throw new ArgumentOutOfRangeException(nameof(knockback));
            if (!(steepAngleDegrees >= 0f && steepAngleDegrees <= 90f))
                throw new ArgumentOutOfRangeException(nameof(steepAngleDegrees));
            if (!(steepAngleIntervalMultiplier >= 1f) || float.IsInfinity(steepAngleIntervalMultiplier))
                throw new ArgumentOutOfRangeException(nameof(steepAngleIntervalMultiplier));

            if (damagePerSecond < 0)
                throw new ArgumentOutOfRangeException(nameof(damagePerSecond));
            if (durationSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));

            Enabled = enabled;
            DamagePerSecond = damagePerSecond;
            DurationSeconds = durationSeconds;
            Id = id ?? string.Empty;
            WeaponClass = weaponClass ?? string.Empty;
            DamagePerShot = damagePerShot;
            BurstCount = burstCount;
            IntraBurstInterval = intraBurstInterval;
            FireInterval = fireInterval;
            MagazineSize = magazineSize;
            ReloadSeconds = reloadSeconds;
            OptimalRange = optimalRange;
            MaxRange = maxRange;
            MinFalloffMultiplier = minFalloffMultiplier;
            Knockback = knockback;
            SteepAngleDegrees = steepAngleDegrees;
            SteepAngleIntervalMultiplier = steepAngleIntervalMultiplier;
        }

        public float SustainedDps(float reloadMultiplier = 1f)
        {
            if (!(reloadMultiplier > 0f) || float.IsInfinity(reloadMultiplier))
                throw new ArgumentOutOfRangeException(nameof(reloadMultiplier));

            if (MagazineSize <= 0 || ReloadSeconds <= 0f)
                return RawDps;

            float burstsPerMag = (float)MagazineSize / BurstCount;
            float totalSeconds = burstsPerMag * CycleSeconds + ReloadSeconds * reloadMultiplier;
            return (MagazineSize * DamagePerShot) / totalSeconds;
        }

        public float DamageMultiplier(float distance)
        {
            if (distance <= OptimalRange)
                return 1f;
            if (distance >= MaxRange || MaxRange <= OptimalRange)
                return MinFalloffMultiplier;

            float t = (distance - OptimalRange) / (MaxRange - OptimalRange);
            return 1f + (MinFalloffMultiplier - 1f) * t;
        }

        public int EffectiveDamage(float distance)
        {
            double raw = DamagePerShot * DamageMultiplier(distance);
            return Math.Max(1, (int)Math.Round(raw, MidpointRounding.AwayFromZero));
        }

        public static WeaponProfile Continuous(
            string id,
            int damage,
            float interval,
            float range,
            float steepDegrees = 48f,
            float steepMultiplier = 1.25f)
        {
            return new WeaponProfile(
                id: id,
                weaponClass: string.Empty,
                damagePerShot: damage,
                burstCount: 1,
                intraBurstInterval: 0f,
                fireInterval: interval,
                magazineSize: 0,
                reloadSeconds: 0f,
                optimalRange: range,
                maxRange: range,
                minFalloffMultiplier: 1f,
                knockback: 0f,
                steepAngleDegrees: steepDegrees,
                steepAngleIntervalMultiplier: steepMultiplier);
        }

        public WeaponProfile WithFireInterval(float fireInterval)
        {
            return new WeaponProfile(
                Id, WeaponClass, DamagePerShot, BurstCount, IntraBurstInterval, fireInterval,
                MagazineSize, ReloadSeconds, OptimalRange, MaxRange, MinFalloffMultiplier,
                Knockback, SteepAngleDegrees, SteepAngleIntervalMultiplier, Enabled, DamagePerSecond, DurationSeconds);
        }

        public WeaponProfile WithDamage(int damagePerShot)
        {
            return new WeaponProfile(
                Id, WeaponClass, damagePerShot, BurstCount, IntraBurstInterval, FireInterval,
                MagazineSize, ReloadSeconds, OptimalRange, MaxRange, MinFalloffMultiplier,
                Knockback, SteepAngleDegrees, SteepAngleIntervalMultiplier, Enabled, DamagePerSecond, DurationSeconds);
        }

        public WeaponProfile WithMaxRange(float maxRange)
        {
            float optimal = Math.Min(OptimalRange, maxRange);
            return new WeaponProfile(
                Id, WeaponClass, DamagePerShot, BurstCount, IntraBurstInterval, FireInterval,
                MagazineSize, ReloadSeconds, optimal, maxRange, MinFalloffMultiplier,
                Knockback, SteepAngleDegrees, SteepAngleIntervalMultiplier, Enabled, DamagePerSecond, DurationSeconds);
        }
    }
}
