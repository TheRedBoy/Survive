using System;
using System.Collections.Generic;

namespace Survive.Domain
{
    // One instance per affected enemy. A refresh extends the effect without delaying its next tick.
    public sealed class WeaponDamageOverTime
    {
        private struct Effect
        {
            public WeaponProfile Profile;
            public double Elapsed;
            public int RemainingTicks;
        }

        private readonly List<Effect> _effects = new List<Effect>();

        public void Apply(WeaponProfile profile)
        {
            if (!profile.Enabled || profile.DamagePerSecond == 0 || profile.DurationSeconds == 0)
                return;

            var effect = new Effect { Profile = profile, RemainingTicks = profile.DurationSeconds };
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].Profile.Id != profile.Id) continue;
                effect.Elapsed = _effects[i].Elapsed;
                _effects[i] = effect;
                return;
            }
            _effects.Add(effect);
        }

        public int Tick(double elapsedSeconds)
        {
            if (!(elapsedSeconds >= 0d) || double.IsInfinity(elapsedSeconds))
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

            long damage = 0;
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                Effect effect = _effects[i];
                effect.Elapsed += elapsedSeconds;
                int ticks = (int)Math.Min(effect.RemainingTicks, effect.Elapsed + 1e-6);
                damage = Math.Min(int.MaxValue, damage + (long)ticks * effect.Profile.DamagePerSecond);
                effect.Elapsed -= ticks;
                effect.RemainingTicks -= ticks;
                if (effect.RemainingTicks == 0)
                    _effects.RemoveAt(i);
                else
                    _effects[i] = effect;
            }
            return (int)damage;
        }
    }
}
