using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Enemies;
using Survive.Waves;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Survive.Editor.Planner
{
    internal sealed partial class GamePlannerWindow
    {
        private void DrawWave(VisualElement body)
        {
            var wave = _wave;
            if (!wave)
            {
                body.Add(Text("Select or create a wave to design its spawn schedule.", "muted"));
                return;
            }

            var preview = Box("card");
            body.Add(preview);
            DrawSpawnPreview(preview, wave);

            var section = Box("row");
            section.AddToClassList("spawn-section");
            section.Add(Text("Spawn groups", "title"));
            section.Add(Button("+ Add group", () =>
            {
                Edit(wave, "Add spawn group", so =>
                    AppendGroup(so, _enemies.FirstOrDefault()));
                Refresh();
            }, "primary"));
            body.Add(section);
            body.Add(Text("Times are in seconds from wave start. Set interval to 0 for a simultaneous spawn.", "muted"));

            var header = Box("row");
            header.AddToClassList("spawn-header");
            header.Add(Text("#", "spawn-number"));
            header.Add(Text("Enemy", "spawn-enemy"));
            header.Add(Text("Count", "spawn-value"));
            header.Add(Text("Start", "spawn-value"));
            header.Add(Text("Interval", "spawn-value"));
            header.Add(Text("End", "spawn-value"));
            header.Add(Text("Actions", "spawn-actions"));
            body.Add(header);
            for (int i = 0; i < wave.Groups.Count; i++)
                AddSpawnRow(body, preview, wave, i);
        }

        internal static void AppendGroup(SerializedObject so, EnemyDefinition enemy, int copyIndex = -1)
        {
            var groups = so.FindProperty("_groups");
            int last = groups.arraySize;
            groups.arraySize++;
            var added = groups.GetArrayElementAtIndex(last);
            var source = copyIndex >= 0 ? groups.GetArrayElementAtIndex(copyIndex) : null;
            added.FindPropertyRelative("_enemy").objectReferenceValue = source == null
                ? enemy : source.FindPropertyRelative("_enemy").objectReferenceValue;
            added.FindPropertyRelative("_count").intValue = source?.FindPropertyRelative("_count").intValue ?? 1;
            added.FindPropertyRelative("_start").floatValue = source?.FindPropertyRelative("_start").floatValue ?? 0f;
            added.FindPropertyRelative("_interval").floatValue = source?.FindPropertyRelative("_interval").floatValue ?? 1.4f;
            if (source != null && copyIndex + 1 < last)
                groups.MoveArrayElement(last, copyIndex + 1);
        }

        private void AddSpawnRow(VisualElement body, VisualElement preview, WaveDefinition wave, int index)
        {
            var group = wave.Groups[index];
            var panel = Box("spawn-panel");
            var row = Box("row");
            var end = Text("", "spawn-value");
            var warning = Text("", "spawn-warning");
            panel.Add(row);
            panel.Add(warning);
            body.Add(panel);
            row.Add(Text($"{index + 1:00}", "spawn-number"));

            var enemies = new List<EnemyDefinition>(_enemies);
            if (!enemies.Contains(group.Enemy))
                enemies.Insert(0, group.Enemy);
            var names = new List<string>();
            foreach (var enemy in enemies)
            {
                string label = !enemy ? "Choose enemy" :
                    string.IsNullOrWhiteSpace(enemy.DisplayName) ? "Unnamed zombie" : enemy.DisplayName;
                string option = label;
                for (int n = 2; names.Contains(option); n++)
                    option = $"{label} ({n})";
                names.Add(option);
            }
            var choice = new DropdownField(names, enemies.IndexOf(group.Enemy));
            choice.AddToClassList("spawn-enemy");
            choice.RegisterValueChangedCallback(evt =>
                Change("_enemy", p => p.objectReferenceValue = enemies[names.IndexOf(evt.newValue)]));
            row.Add(choice);

            var count = new IntegerField { value = group.Count, isDelayed = true };
            count.AddToClassList("spawn-value");
            count.RegisterValueChangedCallback(evt => Change("_count", p => p.intValue = evt.newValue));
            row.Add(count);
            AddTime("_start", group.Start);
            AddTime("_interval", group.Interval);
            row.Add(end);

            var actions = Box("row");
            actions.AddToClassList("spawn-actions");
            row.Add(actions);
            AddAction("Up", "Move group up", so => so.FindProperty("_groups").MoveArrayElement(index, index - 1), index > 0);
            AddAction("Down", "Move group down", so => so.FindProperty("_groups").MoveArrayElement(index, index + 1), index + 1 < wave.Groups.Count);
            AddAction("Copy", "Duplicate group", so => AppendGroup(so, null, index));
            AddAction("Delete", "Delete group", so => so.FindProperty("_groups").DeleteArrayElementAtIndex(index));
            UpdateRow();

            void AddTime(string field, float value)
            {
                var input = new FloatField { value = value, isDelayed = true };
                input.AddToClassList("spawn-value");
                input.RegisterValueChangedCallback(evt => Change(field, p => p.floatValue = evt.newValue));
                row.Add(input);
            }

            void Change(string field, Action<SerializedProperty> write)
            {
                Edit(wave, "Edit spawn group", so =>
                    write(so.FindProperty("_groups").GetArrayElementAtIndex(index).FindPropertyRelative(field)));
                UpdateRow();
                DrawSpawnPreview(preview, wave);
            }

            void UpdateRow()
            {
                var current = wave.Groups[index];
                warning.text = current.ValidationError();
                warning.style.display = string.IsNullOrEmpty(warning.text) ? DisplayStyle.None : DisplayStyle.Flex;
                end.text = $"{current.End:0.##}";
            }

            void AddAction(string label, string description, Action<SerializedObject> apply, bool enabled = true)
            {
                var button = Button(label, () =>
                {
                    Edit(wave, description, apply);
                    Refresh();
                });
                button.tooltip = description;
                button.SetEnabled(enabled);
                actions.Add(button);
            }
        }

        internal static void DrawSpawnPreview(VisualElement preview, WaveDefinition wave)
        {
            preview.Clear();
            preview.Add(Text("Spawn timeline", "title"));
            string error = wave.ValidationError();
            if (!string.IsNullOrEmpty(error))
            {
                preview.Add(Text(error, "spawn-warning"));
                return;
            }

            var groups = wave.Groups;
            float last = groups.Max(g => g.End);
            var metrics = Box("row");
            metrics.AddToClassList("spawn-metrics");
            preview.Add(metrics);
            AddMetric("Enemies", groups.Sum(g => (long)g.Count).ToString());
            AddMetric("Total HP", groups.Sum(g => (long)g.Count * g.Enemy.Health).ToString());
            AddMetric("Last spawn", $"{last:0.##} s");

            // One range per group keeps even very large or simultaneous spawns cheap to preview.
            for (int i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                var lane = Box("row");
                lane.AddToClassList("spawn-lane");
                lane.Add(Text($"{i + 1:00}   {group.Enemy.DisplayName}  × {group.Count}", "spawn-name"));
                var track = Box("spawn-track");
                var range = Box("spawn-range");
                if (last > 0f)
                {
                    range.style.left = Length.Percent(group.Start / last * 100f);
                    range.style.width = Length.Percent((group.End - group.Start) / last * 100f);
                }
                track.Add(range);
                // Keep dense groups legible without creating thousands of visual elements.
                int markers = group.Interval == 0 ? 1 : group.Count;
                if (markers <= 32)
                {
                    for (int j = 0; j < markers; j++)
                    {
                        var dot = Box("spawn-dot");
                        float time = group.Start + j * group.Interval;
                        dot.style.left = Length.Percent(last > 0 ? time / last * 100f : 0f);
                        dot.tooltip = group.Interval == 0 ? $"{group.Count} at {time:0.##} s" : $"#{j + 1} at {time:0.##} s";
                        track.Add(dot);
                    }
                }
                lane.Add(track);
                lane.Add(Text($"{group.Start:0.##} – {group.End:0.##} s", "spawn-span"));
                preview.Add(lane);
            }

            void AddMetric(string label, string value)
            {
                var cell = Box("spawn-metric");
                cell.Add(Text(label, "muted"));
                cell.Add(Text(value, "spawn-total"));
                metrics.Add(cell);
            }
        }
    }
}
