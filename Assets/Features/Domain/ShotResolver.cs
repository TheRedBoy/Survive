using System;
using System.Collections.Generic;

namespace Survive.Domain
{
    public readonly struct ShotHit
    {
        public int HitReceiver { get; }
        public bool HitShield { get; }
        public float ImpactT { get; }
        public float ImpactX { get; }
        public float ImpactY { get; }

        internal ShotHit(int hitReceiver, bool hitShield, float t, float x, float y)
        {
            HitReceiver = hitReceiver;
            HitShield = hitShield;
            ImpactT = t;
            ImpactX = x;
            ImpactY = y;
        }
    }

    public static class ShotResolver
    {
        public static ShotHit Resolve(float originX, float originY, int aimTarget,
            IReadOnlyList<EnemyHurtbox> enemies)
        {
            EnemyHurtbox target = enemies[aimTarget];
            float dx = target.AimPoint.X - originX;
            float dy = target.AimPoint.Y - originY;
            float nearest = float.PositiveInfinity;
            int receiver = aimTarget;
            bool shield = false;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyHurtbox body = enemies[i];
                // Front attackers occupy parallel lanes despite their overlapping side projections.
                if (i != aimTarget && body.BarricadeSlotIndex >= 0 && target.BarricadeSlotIndex >= 0)
                    continue;

                // Clip the shot segment (t = 0..1) against a vertical shield and the body.
                // Strict comparison keeps spawn order on ties and lets a flush shield win.
                if (body.HasShield && dx > 0)
                {
                    float t = (body.Shield.X - originX) / dx;
                    float y = originY + t * dy;
                    if (t >= 0 && t <= 1 && t < nearest && y >= body.Shield.YMin && y <= body.Shield.YMax)
                    {
                        nearest = t;
                        receiver = i;
                        shield = true;
                    }
                }

                float enter = 0;
                float exit = 1;
                if (Clip(originX, dx, body.XMin, body.XMax, ref enter, ref exit) && enter < nearest &&
                    Clip(originY, dy, body.YMin, body.YMax, ref enter, ref exit) && enter < nearest)
                {
                    nearest = enter;
                    receiver = i;
                    shield = false;
                }
            }

            nearest = Math.Min(1f, nearest);
            return new ShotHit(receiver, shield, nearest, originX + dx * nearest, originY + dy * nearest);
        }

        private static bool Clip(float origin, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (delta == 0) return origin >= min && origin <= max;
            float a = (min - origin) / delta;
            float b = (max - origin) / delta;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }
    }
}
