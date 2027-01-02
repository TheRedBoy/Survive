using System;

namespace Survive.Domain
{
    // Deterministic burst, falloff, 1-tap finisher, and magazine/reload controller.
    public sealed class WeaponAttack
    {
        private double _cooldownSeconds;
        private int _burstRemaining;
        private int _shotsFiredInBurst;
        private int _ammoInMagazine;
        private bool _reloading;

        public WeaponProfile Profile { get; }
        public int AmmoRemaining => _ammoInMagazine;
        public bool IsReloading => _reloading;
        public int BurstRemaining => _burstRemaining;

        public WeaponAttack(WeaponProfile profile)
        {
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _ammoInMagazine = profile.MagazineSize;
        }

        /// <summary>
        /// Advances cooldowns by scaled time and fires at most one round.
        /// Returns true if a round fired this tick.
        /// </summary>
        public bool Tick(
            double elapsedSeconds,
            float distance,
            Func<int, int> applyDamageAndReturnRemainingHealth,
            double steepIntervalMultiplier = 1d,
            double reloadMultiplier = 1d)
        {
            if (!(elapsedSeconds >= 0d) || double.IsPositiveInfinity(elapsedSeconds))
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (!(steepIntervalMultiplier > 0d) || double.IsPositiveInfinity(steepIntervalMultiplier))
                throw new ArgumentOutOfRangeException(nameof(steepIntervalMultiplier));
            if (!(reloadMultiplier > 0d) || double.IsPositiveInfinity(reloadMultiplier))
                throw new ArgumentOutOfRangeException(nameof(reloadMultiplier));

            _cooldownSeconds = Math.Max(0d, _cooldownSeconds - elapsedSeconds);
            if (_cooldownSeconds <= 1e-6d)
                _cooldownSeconds = 0d;
            if (_reloading && _cooldownSeconds <= 0d)
            {
                _reloading = false;
                _ammoInMagazine = Profile.MagazineSize;
            }

            if (!Profile.Enabled || _cooldownSeconds > 0d || applyDamageAndReturnRemainingHealth == null)
                return false;

            if (_burstRemaining <= 0)
            {
                _burstRemaining = Profile.BurstCount;
                _shotsFiredInBurst = 0;
            }

            int damage = Profile.EffectiveDamage(distance);
            int remainingHealth = applyDamageAndReturnRemainingHealth(damage);
            _burstRemaining--;
            _shotsFiredInBurst++;

            if (Profile.MagazineSize > 0)
                _ammoInMagazine--;

            // Cancel remaining burst shots immediately when the target drops so rounds are not wasted on dead enemies.
            if (remainingHealth <= 0)
                _burstRemaining = 0;

            if (Profile.MagazineSize > 0 && _ammoInMagazine <= 0)
            {
                _burstRemaining = 0;
                _shotsFiredInBurst = 0;
                if (Profile.ReloadSeconds > 0f)
                {
                    _reloading = true;
                    _cooldownSeconds = Profile.ReloadSeconds * reloadMultiplier;
                }
                else
                {
                    _ammoInMagazine = Profile.MagazineSize;
                    _cooldownSeconds = Profile.FireInterval * steepIntervalMultiplier;
                }
            }
            else if (_burstRemaining > 0)
            {
                _cooldownSeconds = Profile.IntraBurstInterval;
            }
            else
            {
                // Scale post-burst recovery proportionally when a burst terminates early on a kill.
                double burstScale = (double)_shotsFiredInBurst / Profile.BurstCount;
                _shotsFiredInBurst = 0;
                _cooldownSeconds = Profile.FireInterval * burstScale * steepIntervalMultiplier;
            }

            return true;
        }
    }
}
