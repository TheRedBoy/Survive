using System;
using System.Collections.Generic;
using Survive.Heroes;

namespace Survive.Domain
{
    // Only the attempt owns these objects. Cooldown and target follow the defender between posts.
    public sealed class TacticalDefender
    {
        public const float MinimumTransitSecondsPerFloor = 1.15f;
        public const float DefaultTransitSecondsPerFloor = 1.5f;

        public string Id { get; }
        public StarterDefenderAttack Attack { get; }
        public WeaponAttack Weapon { get; }
        public float TransitSecondsPerFloor { get; }
        public int? ManualTargetId { get; private set; }
        public float TransitDuration { get; private set; }
        public float TransitRemaining { get; private set; }
        public bool InTransit => TransitRemaining > 0;

        public TacticalDefender(string id, float interval, int damage)
        {
            Id = id;
            TransitSecondsPerFloor = DefaultTransitSecondsPerFloor;
            Attack = new StarterDefenderAttack(interval, damage);
            Weapon = new WeaponAttack(WeaponProfile.Continuous(
                id ?? "fallback", damage, interval, WeaponProfile.MinimumBarricadeReach));
        }

        public TacticalDefender(string id, WeaponProfile weapon,
            float transitSecondsPerFloor = DefaultTransitSecondsPerFloor)
        {
            if (weapon == null)
                throw new ArgumentNullException(nameof(weapon));
            if (!(transitSecondsPerFloor >= MinimumTransitSecondsPerFloor) || float.IsInfinity(transitSecondsPerFloor))
                throw new ArgumentOutOfRangeException(nameof(transitSecondsPerFloor));

            Id = id;
            TransitSecondsPerFloor = transitSecondsPerFloor;
            Weapon = new WeaponAttack(weapon);
            Attack = new StarterDefenderAttack(weapon.FireInterval, weapon.DamagePerShot);
        }

        public static bool CanMove(TacticalDefender from, TacticalDefender to, int floorDelta, bool usable) =>
            usable && floorDelta != 0 && from != null && !from.InTransit && to?.InTransit != true;

        public static bool TryMove(ref TacticalDefender from, ref TacticalDefender to, int floorDelta, bool usable)
        {
            if (!CanMove(from, to, floorDelta, usable)) return false;
            int floors = Math.Abs(floorDelta);
            from.TransitRemaining = from.TransitDuration = from.TransitSecondsPerFloor * floors;
            if (to != null) to.TransitRemaining = to.TransitDuration = to.TransitSecondsPerFloor * floors;
            (from, to) = (to, from);
            return true;
        }

        public void AdvanceTransit(float elapsed) => TransitRemaining = Math.Max(0, TransitRemaining - elapsed);

        public bool TryLock(float x, float y, float range, EnemyHurtbox target)
        {
            if (InTransit || !InRange(x, y, range, target)) return false;
            ManualTargetId = target.EnemyId;
            return true;
        }

        public void ClearLock() => ManualTargetId = null;

        private static bool InRange(float x, float y, float range, EnemyHurtbox target)
        {
            float dx = target.AimPoint.X - x;
            float dy = target.AimPoint.Y - y;
            return dx >= 0 && dx * dx + dy * dy <= range * range;
        }

        public int Select(float x, float y, float range, IReadOnlyList<EnemyHurtbox> enemies)
        {
            if (InTransit) return -1;
            if (ManualTargetId.HasValue)
            {
                for (int i = 0; i < enemies.Count; i++)
                    if (enemies[i].EnemyId == ManualTargetId && InRange(x, y, range, enemies[i]))
                        return i;
                ClearLock();
            }
            return TargetingRules.Select(x, y, range, enemies);
        }
    }
}
