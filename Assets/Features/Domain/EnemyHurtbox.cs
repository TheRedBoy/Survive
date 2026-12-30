using System;

namespace Survive.Domain
{
    public readonly struct ShieldSegment
    {
        public float X { get; }
        public float YMin { get; }
        public float YMax { get; }
        public float DamageReduction { get; }

        public ShieldSegment(float x, float yMin, float yMax, float damageReduction)
        {
            if (yMax < yMin) throw new ArgumentOutOfRangeException(nameof(yMax));
            if (damageReduction < 0 || damageReduction > 1)
                throw new ArgumentOutOfRangeException(nameof(damageReduction));
            X = x;
            YMin = yMin;
            YMax = yMax;
            DamageReduction = damageReduction;
        }
    }

    public readonly struct EnemyHurtbox
    {
        public float XMin { get; }
        public float XMax { get; }
        public float YMin { get; }
        public float YMax { get; }
        public (float X, float Y) AimPoint { get; }
        public int BarricadeSlotIndex { get; }
        public int EnemyId { get; }
        public bool HasShield { get; }
        public ShieldSegment Shield { get; }

        public EnemyHurtbox(float xMin, float xMax, float yMin, float yMax, int barricadeSlotIndex = -1,
            ShieldSegment? shield = null, float aimHeight = 0.81f, int enemyId = 0)
        {
            if (xMax <= xMin) throw new ArgumentOutOfRangeException(nameof(xMax));
            if (yMax <= yMin) throw new ArgumentOutOfRangeException(nameof(yMax));
            if (aimHeight < 0 || aimHeight > 1) throw new ArgumentOutOfRangeException(nameof(aimHeight));

            XMin = xMin;
            XMax = xMax;
            YMin = yMin;
            YMax = yMax;
            AimPoint = ((xMin + xMax) * 0.5f, yMin + (yMax - yMin) * aimHeight);
            BarricadeSlotIndex = barricadeSlotIndex;
            EnemyId = enemyId;
            HasShield = shield.HasValue;
            Shield = shield.GetValueOrDefault();
        }
    }
}
