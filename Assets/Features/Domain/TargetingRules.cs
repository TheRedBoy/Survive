using System;
using System.Collections.Generic;

namespace Survive.Domain
{
    public static class TargetingRules
    {
        // Prefer visible attackers, then visible approaching enemies. Break ties by distance and spawn order.
        public static int Select(float originX, float originY, float range, IReadOnlyList<EnemyHurtbox> enemies)
        {
            int best = -1;
            bool bestAttacking = false;
            float bestDistance = float.PositiveInfinity;
            float rangeSquared = range * range;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyHurtbox body = enemies[i];
                bool attacking = body.BarricadeSlotIndex >= 0;
                float dx = body.AimPoint.X - originX;
                float dy = body.AimPoint.Y - originY;
                float distance = dx * dx + dy * dy;
                if (dx < 0 || distance > rangeSquared || (bestAttacking && !attacking) ||
                    (attacking == bestAttacking && distance >= bestDistance))
                    continue;

                if (ShotResolver.Resolve(originX, originY, i, enemies).HitReceiver != i)
                    continue;

                best = i;
                bestDistance = distance;
                bestAttacking = attacking;
            }
            return best;
        }

        public static float IntervalMultiplier(float originX, float originY, EnemyHurtbox target,
            float steepDegrees, float multiplier)
        {
            float drop = originY - target.AimPoint.Y;
            if (drop <= 0) return 1f;
            double degrees = Math.Atan2(drop, Math.Abs(target.AimPoint.X - originX)) * (180 / Math.PI);
            return degrees > steepDegrees ? multiplier : 1f;
        }
    }
}
