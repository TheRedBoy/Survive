using Survive.Enemies;
using Survive.Waves;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Survive.Editor.Planner
{
    internal sealed partial class GamePlannerWindow
    {
        // ShelterDefense spawns at X 8.3, opposite the first attack slot at world X 1.04.
        private const float StreetLength = 7.26f;

        private void DrawZombie(VisualElement body)
        {
            var enemy = _enemy;
            if (!enemy)
            {
                body.Add(Text("Select or create a zombie to edit its stats.", "muted"));
                return;
            }

            var profile = Box("card");
            profile.AddToClassList("zombie-profile");
            body.Add(profile);
            var portrait = Box("zombie-portrait");
            profile.Add(portrait);
            var image = new Image
            {
                sprite = enemy.Model ? enemy.Model : AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Features/Enemies/Walker/Frames/walker_walk_01.png"),
                scaleMode = ScaleMode.ScaleToFit
            };
            image.AddToClassList("zombie-image");
            portrait.Add(image);
            portrait.Add(Text(enemy.Model ? enemy.Model.name : "Walker model", "muted"));

            var details = Box("zombie-details");
            profile.Add(details);
            details.Add(Text("Zombie stats", "title"));
            var name = new TextField { value = enemy.DisplayName, isDelayed = true };
            name.RegisterValueChangedCallback(e => Edit(enemy, "Rename zombie",
                so => so.FindProperty("_displayName").stringValue = e.newValue));
            details.Add(ZombieField("Display name", name));

            var numbers = Box("row");
            details.Add(numbers);
            var health = new IntegerField { value = enemy.Health, isDelayed = true };
            health.RegisterValueChangedCallback(e => Edit(enemy, "Change zombie health",
                so => so.FindProperty("_health").intValue = e.newValue));
            numbers.Add(ZombieField("Health (HP)", health));

            var estimate = Text(TravelEstimate(enemy.MoveSpeed), "zombie-time");
            var speed = new FloatField { value = enemy.MoveSpeed, isDelayed = true };
            speed.RegisterValueChangedCallback(e =>
            {
                Edit(enemy, "Change zombie speed", so => so.FindProperty("_moveSpeed").floatValue = e.newValue);
                estimate.text = TravelEstimate(enemy.MoveSpeed);
            });
            var movement = ZombieField("Speed (units/s)", speed);
            movement.AddToClassList("zombie-speed");
            numbers.Add(movement);

            var timing = Box("row");
            timing.AddToClassList("zombie-timing");
            timing.Add(Text($"Time to barricade  ·  {StreetLength} units unobstructed", "muted"));
            timing.Add(estimate);
            details.Add(timing);

            var usage = Box("card");
            body.Add(usage);
            usage.Add(Text("Campaign usage", "title"));
            var summary = Text("", "muted");
            usage.Add(summary);
            int waves = 0;
            long total = 0;
            if (_campaign && _campaign.Waves != null)
            {
                for (int i = 0; i < _campaign.Waves.Count; i++)
                {
                    var wave = _campaign.Waves[i];
                    var (groups, count) = ZombieUsage(wave, enemy);
                    if (groups == 0) continue;
                    waves++;
                    total += count;
                    var link = Button("", () => SelectWave(wave), "btn");
                    link.AddToClassList("zombie-wave");
                    var position = _campaign.Position(i + 1);
                    link.Add(Text($"Night {position.Night:00}   /   Wave {position.Wave:00}", "zombie-index"));
                    link.Add(Text($"{groups} {(groups == 1 ? "group" : "groups")}", "muted"));
                    link.Add(Text($"{count} {(count == 1 ? "spawn" : "spawns")}    >", "zombie-count"));
                    usage.Add(link);
                }
            }
            summary.text = waves == 0 ? "No waves use this zombie yet." :
                $"{total} planned across {waves} {(waves == 1 ? "wave" : "waves")}. Select a wave to edit its schedule.";
        }

        private static VisualElement ZombieField(string label, VisualElement field)
        {
            var container = Box("zombie-field");
            container.Add(Text(label, "caption"));
            container.Add(field);
            return container;
        }

        internal static string TravelEstimate(float speed) =>
            speed > 0 && !float.IsInfinity(speed) ? $"{StreetLength / (double)speed:0.00} s" : "—";

        internal static (int groups, long count) ZombieUsage(WaveDefinition wave, EnemyDefinition enemy)
        {
            int groups = 0;
            long count = 0;
            if (wave && wave.Groups != null && enemy)
            {
                foreach (var group in wave.Groups)
                {
                    if (group?.Enemy != enemy) continue;
                    groups++;
                    count += Mathf.Max(0, group.Count);
                }
            }
            return (groups, count);
        }
    }
}
