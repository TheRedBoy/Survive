using System;

namespace Survive.Shelter
{
    public sealed class GeneratorPower
    {
        private double _charge;

        public int Current => (int)_charge;
        public int MaxCapacity { get; }
        public int StartingCharge { get; }
        public float FillRatePerSecond { get; }

        public GeneratorPower(int maxCapacity = 100, int startingCharge = 25, float fillRatePerSecond = 8f)
        {
            if (maxCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCapacity));
            }

            if (fillRatePerSecond < 0 || float.IsNaN(fillRatePerSecond) || float.IsInfinity(fillRatePerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(fillRatePerSecond));
            }

            MaxCapacity = maxCapacity;
            StartingCharge = Math.Clamp(startingCharge, 0, maxCapacity);
            FillRatePerSecond = fillRatePerSecond;
            ResetForWave();
        }

        public void ResetForWave() => _charge = StartingCharge;

        public void Tick(float deltaTime)
        {
            if (deltaTime > 0 && !float.IsInfinity(deltaTime))
            {
                _charge = Math.Min(MaxCapacity, _charge + FillRatePerSecond * deltaTime);
            }
        }

        public bool CanAfford(int cost) => cost > 0 && Current >= cost;

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost))
            {
                return false;
            }

            _charge -= cost;
            return true;
        }
    }
}
