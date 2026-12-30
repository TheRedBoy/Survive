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
        public float Center { get; private set; }
        public float Radius { get; private set; }
        public float ActiveRemaining { get; private set; }
        public float SpotlightRemaining { get; private set; }
        public float RepairRemaining { get; private set; }

        internal NightAbilities(RunProgression run) => _run = run;

        public bool TrySpotlight(float x, int cost, float duration, float cooldown, float radius, float slow)
        {
            if (SpotlightRemaining > 0 || ActiveRemaining > 0 || !float.IsFinite(x) ||
                !(duration > 0 && cooldown >= 0 && radius > 0 && slow >= 0 && slow <= 1) ||
                !float.IsFinite(duration + cooldown + radius) || !_run.TrySpendForAbility(cost, true))
                return false;
            Center = x;
            Radius = radius;
            // Round once to the same float coordinates as the rendered street bracket.
            _left = x - radius;
            _right = x + radius;
            _slow = slow;
            ActiveRemaining = duration;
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

        public float SpeedMultiplier(float worldX) =>
            ActiveRemaining > 0 && worldX > _left && worldX < _right ? 1f - _slow : 1f;

        internal void Tick(float seconds)
        {
            if (!(seconds > 0) || !float.IsFinite(seconds)) return;
            ActiveRemaining = Math.Max(0, ActiveRemaining - seconds);
            SpotlightRemaining = Math.Max(0, SpotlightRemaining - seconds);
            RepairRemaining = Math.Max(0, RepairRemaining - seconds);
        }

        internal void Reset() => ActiveRemaining = SpotlightRemaining = RepairRemaining = 0;
    }
}
