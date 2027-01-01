using System;
using Survive.Waves;

namespace Survive.Shelter
{
    // One instance per run. Both timers advance on the same scaled clock as combat.
    public sealed class NightAbilities
    {
        private readonly RunProgression _run;
        private float _slow;
        private float _left;
        private float _right;
        private int _damagePerSecond;
        private double _activeRemaining;
        public float Center { get; private set; }
        public float Radius { get; private set; }
        public float ActiveRemaining => (float)_activeRemaining;
        public float SpotlightRemaining { get; private set; }
        public float RepairRemaining { get; private set; }

        internal NightAbilities(RunProgression run) => _run = run;

        public bool TrySpotlight(float x, int cost, float duration, float cooldown, float radius, float slow,
            int damagePerSecond = 0)
        {
            if (SpotlightRemaining > 0 || ActiveRemaining > 0 || !float.IsFinite(x) || damagePerSecond < 0 ||
                !(duration > 0 && cooldown >= 0 && radius > 0 && slow >= 0 && slow <= 1) ||
                !float.IsFinite(duration + cooldown + radius) || !_run.TrySpendForAbility(cost, true))
                return false;
            Center = x;
            Radius = radius;
            // Round once to the same float coordinates as the rendered street bracket.
            _left = x - radius;
            _right = x + radius;
            _slow = slow;
            _damagePerSecond = damagePerSecond;
            _activeRemaining = duration;
            SpotlightRemaining = cooldown;
            return true;
        }

        public bool TryRepair(bool eligible, int cost, float cooldown)
        {
            if (RepairRemaining > 0 || cooldown < 0 || !float.IsFinite(cooldown) ||
                !_run.TrySpendForAbility(cost, eligible)) return false;
            RepairRemaining = cooldown;
            return true;
        }

        public bool IsIlluminated(float worldX) =>
            ActiveRemaining > 0 && worldX > _left && worldX < _right;

        public float SpeedMultiplier(float worldX) => IsIlluminated(worldX) ? 1f - _slow : 1f;

        public double SpotlightDamage(float seconds) =>
            seconds > 0 && float.IsFinite(seconds) ? Math.Min(_activeRemaining, seconds) * _damagePerSecond : 0;

        internal void Tick(float seconds)
        {
            if (!(seconds > 0) || !float.IsFinite(seconds)) return;
            _activeRemaining = Math.Max(0, _activeRemaining - seconds);
            SpotlightRemaining = Math.Max(0, SpotlightRemaining - seconds);
            RepairRemaining = Math.Max(0, RepairRemaining - seconds);
        }

        internal void Reset() => _activeRemaining = SpotlightRemaining = RepairRemaining = 0;
    }
}
