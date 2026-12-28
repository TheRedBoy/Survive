using System;

namespace Survive.Heroes
{
    public sealed class StarterDefenderAttack
    {
        private readonly double _attackIntervalSeconds;
        private readonly int _damagePerAttack;
        private double _cooldownSeconds;

        public StarterDefenderAttack(double attackIntervalSeconds, int damagePerAttack)
        {
            if (!(attackIntervalSeconds > 0) || double.IsPositiveInfinity(attackIntervalSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(attackIntervalSeconds));
            }

            if (damagePerAttack <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damagePerAttack));
            }

            _attackIntervalSeconds = attackIntervalSeconds;
            _damagePerAttack = damagePerAttack;
        }

        /// <summary>
        /// Advances the cooldown by scaled game time and applies at most one hit.
        /// Pass null when there is no eligible target.
        /// </summary>
        public void Tick(double elapsedSeconds, Action<int> applyDamage, double intervalMultiplier = 1)
        {
            if (!(elapsedSeconds >= 0) || double.IsPositiveInfinity(elapsedSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            }

            if (!(intervalMultiplier > 0) || double.IsPositiveInfinity(intervalMultiplier))
                throw new ArgumentOutOfRangeException(nameof(intervalMultiplier));

            _cooldownSeconds = Math.Max(0, _cooldownSeconds - elapsedSeconds);
            if (_cooldownSeconds > 0 || applyDamage == null)
            {
                return;
            }

            _cooldownSeconds = _attackIntervalSeconds * intervalMultiplier;
            applyDamage(_damagePerAttack);
        }
    }
}
