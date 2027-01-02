using System.Linq;
using UnityEngine.UIElements;

namespace Survive.Editor.Planner
{
    internal sealed partial class GamePlannerWindow
    {
        private void DrawGun(VisualElement body)
        {
            body.Add(Text("GUNS    /    BASE STATS", "eyebrow"));
            if (!_gun) _gun = _draft.Guns.FirstOrDefault();
            var gun = _gun;
            if (!gun)
            {
                body.Add(Text("No WeaponDefinition assets found.", "muted"));
                return;
            }

            var card = Box("card");
            card.AddToClassList("stat-settings");
            body.Add(card);
            card.Add(Text(gun.name, "title"));
            card.Add(Text($"{gun.WeaponClass}    /    {gun.Id}", "muted"));
            var enabled = new Toggle("Enabled") { name = "_enabled", value = gun.Enabled };
            enabled.RegisterValueChangedCallback(evt =>
                Edit(gun, "Toggle gun", data => data.FindProperty("_enabled").boolValue = evt.newValue));
            card.Add(enabled);
            var rate = Text("", "muted");
            rate.name = "_fireRate";
            AddInteger("Cost (supplies)", "_cost", gun.Cost);
            AddInteger("Rounds per burst (1 = single)", "_burstCount", gun.BurstCount);
            AddNumber("Spacing within burst (seconds)", "_intraBurstInterval", gun.IntraBurstInterval);
            AddNumber("Post-burst cooldown (seconds)", "_fireInterval", gun.FireInterval);
            card.Add(rate);
            UpdateRate();

            AddInteger("Damage per shot (HP)", "_damagePerShot", gun.DamagePerShot);
            AddNumber("Accuracy (informational)", "_accuracy", gun.Accuracy);
            AddInteger("Damage per second (HP)", "_damagePerSecond", gun.DamagePerSecond);
            AddInteger("Duration (whole seconds)", "_durationSeconds", gun.DurationSeconds);
            card.Add(Text("Each hit refreshes the damage timer.", "muted"));

            void UpdateRate()
            {
                double cycle = (gun.BurstCount - 1d) * gun.IntraBurstInterval + gun.FireInterval;
                rate.text = gun.BurstCount > 0 && gun.IntraBurstInterval >= 0 && gun.FireInterval >= .05f && !double.IsInfinity(cycle)
                    ? $"{gun.BurstCount / cycle:0.##} rounds/s before reloads"
                    : "Check the burst timing to calculate rounds/s.";
            }

            void AddNumber(string label, string property, float value)
            {
                var input = new FloatField(label) { name = property, value = value, isDelayed = true };
                input.RegisterValueChangedCallback(evt =>
                {
                    Edit(gun, "Edit gun", data => data.FindProperty(property).floatValue = evt.newValue);
                    UpdateRate();
                });
                card.Add(input);
            }

            void AddInteger(string label, string property, int value)
            {
                var input = new IntegerField(label) { name = property, value = value, isDelayed = true };
                input.RegisterValueChangedCallback(evt =>
                {
                    Edit(gun, "Edit gun", data => data.FindProperty(property).intValue = evt.newValue);
                    UpdateRate();
                });
                card.Add(input);
            }
        }
    }
}
