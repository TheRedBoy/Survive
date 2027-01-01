using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Enemies;
using Survive.Waves;
using UnityEditor;
using UnityEditor.UIElements;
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

            int selected = 0;
            var preview = Box("card");
            var editor = Box("card");
            editor.AddToClassList("spawn-panel");
            body.Add(preview);
            body.Add(editor);
            Select(0);

            void Select(int index)
            {
                selected = Mathf.Clamp(index, 0, Mathf.Max(0, wave.Groups.Count - 1));
                UpdatePreview();
                editor.Clear();
                editor.style.display = wave.Groups.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
                if (wave.Groups.Count > 0)
                    DrawGroupEditor(editor, wave, selected, Select, UpdatePreview);
            }

            void UpdatePreview()
            {
                DrawSpawnPreview(preview, wave, selected, Select);
                preview.Q(className: "spawn-heading").Add(Button("+ Add group", () =>
                {
                    Edit(wave, "Add spawn group", so => AppendGroup(so, _enemies.FirstOrDefault()));
                    Select(wave.Groups.Count - 1);
                }, "primary"));
            }
        }

        internal static void AppendGroup(SerializedObject so, EnemyDefinition enemy, int copyIndex = -1)
        {
            var groups = so.FindProperty("_groups");
            int last = groups.arraySize;
            const float spacing = 1.4f;
            float next = 0f;
            // Read the pending serialized edits too, before ApplyModifiedProperties.
            for (int i = 0; copyIndex < 0 && i < last; i++)
            {
                var previous = groups.GetArrayElementAtIndex(i);
                float end = previous.FindPropertyRelative("_start").floatValue +
                    (previous.FindPropertyRelative("_count").intValue - 1) * previous.FindPropertyRelative("_interval").floatValue;
                if (!float.IsNaN(end) && !float.IsInfinity(end)) next = Mathf.Max(next, end + spacing);
            }
            groups.arraySize++;
            var added = groups.GetArrayElementAtIndex(last);
            var source = copyIndex >= 0 ? groups.GetArrayElementAtIndex(copyIndex) : null;
            added.FindPropertyRelative("_enemy").objectReferenceValue = source == null
                ? enemy : source.FindPropertyRelative("_enemy").objectReferenceValue;
            added.FindPropertyRelative("_count").intValue = source?.FindPropertyRelative("_count").intValue ?? 1;
            added.FindPropertyRelative("_start").floatValue = source?.FindPropertyRelative("_start").floatValue ?? next;
            added.FindPropertyRelative("_interval").floatValue = source?.FindPropertyRelative("_interval").floatValue ?? spacing;
            added.FindPropertyRelative("_healthOverride").intValue = source?.FindPropertyRelative("_healthOverride").intValue ?? 0;
            added.FindPropertyRelative("_speedOverride").floatValue = source?.FindPropertyRelative("_speedOverride").floatValue ?? 0f;
            if (source != null && copyIndex + 1 < last)
                groups.MoveArrayElement(last, copyIndex + 1);
        }

        private void DrawGroupEditor(VisualElement panel, WaveDefinition wave, int index, Action<int> select, Action updatePreview)
        {
            var group = wave.Groups[index];
            var header = Box("row");
            panel.Add(header);
            header.Add(Text($"Group {index + 1:00}", "title"));
            var actions = Box("row");
            actions.AddToClassList("spawn-actions");
            header.Add(actions);
            AddAction("Up", "Move group up in spawn tie order", so => so.FindProperty("_groups").MoveArrayElement(index, index - 1), index - 1, index > 0);
            AddAction("Down", "Move group down in spawn tie order", so => so.FindProperty("_groups").MoveArrayElement(index, index + 1), index + 1, index + 1 < wave.Groups.Count);
            AddAction("Copy", "Duplicate group", so => AppendGroup(so, null, index), index + 1);
            AddAction("Delete", "Delete group", so => so.FindProperty("_groups").DeleteArrayElementAtIndex(index), index);

            var row = Box("row");
            panel.Add(row);
            var end = Text("", "spawn-end");
            var defaults = Text("", "spawn-defaults");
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
            choice.RegisterValueChangedCallback(evt =>
                Change("_enemy", p => p.objectReferenceValue = enemies[names.IndexOf(evt.newValue)]));
            Field(row, "Enemy", choice).AddToClassList("spawn-enemy");

            var count = new IntegerField { value = group.Count, isDelayed = true };
            count.RegisterValueChangedCallback(evt => Change("_count", p => p.intValue = evt.newValue));
            Field(row, "Count", count);
            Field(row, "Start (s)", Number("_start", group.Start));
            Field(row, "Interval (s)", Number("_interval", group.Interval));
            Field(row, "End (s)", end);

            var stats = Box("row");
            panel.Add(stats);
            using var data = new SerializedObject(wave);
            var entry = data.FindProperty("_groups").GetArrayElementAtIndex(index);
            var hp = new IntegerField { value = entry.FindPropertyRelative("_healthOverride").intValue, isDelayed = true };
            hp.RegisterValueChangedCallback(evt => Change("_healthOverride", p => p.intValue = evt.newValue));
            Field(stats, "HP", hp);
            Field(stats, "Speed (u/s)", Number("_speedOverride", entry.FindPropertyRelative("_speedOverride").floatValue));
            stats.Add(defaults);
            panel.Add(Text("Interval 0 spawns the group together. Group order breaks ties at the same time.", "muted"));
            UpdateLabels();

            VisualElement Field(VisualElement line, string label, VisualElement control)
            {
                var cell = Box("spawn-field");
                cell.Add(Text(label, "muted"));
                cell.Add(control);
                line.Add(cell);
                return cell;
            }

            FloatField Number(string field, float value)
            {
                var input = new FloatField { value = value, isDelayed = true };
                input.RegisterValueChangedCallback(evt => Change(field, p => p.floatValue = evt.newValue));
                return input;
            }

            void Change(string field, Action<SerializedProperty> write)
            {
                Edit(wave, "Edit spawn group", so =>
                    write(so.FindProperty("_groups").GetArrayElementAtIndex(index).FindPropertyRelative(field)));
                UpdateLabels();
                updatePreview();
            }

            void UpdateLabels()
            {
                var current = wave.Groups[index];
                var enemy = current.Enemy;
                end.text = $"{current.End:0.##}";
                defaults.text = enemy
                    ? $"0 uses defaults  ·  {enemy.Health} HP  /  {enemy.MoveSpeed} u/s\nThis group  ·  {current.Health} HP  /  {current.MoveSpeed} u/s"
                    : "Choose an enemy to see its defaults.";
            }

            void AddAction(string label, string description, Action<SerializedObject> apply, int target, bool enabled = true)
            {
                var button = Button(label, () =>
                {
                    Edit(wave, description, apply);
                    select(target);
                });
                button.tooltip = description;
                button.SetEnabled(enabled);
                actions.Add(button);
            }
        }

        internal static void DrawSpawnPreview(VisualElement preview, WaveDefinition wave, int selected = 0, Action<int> select = null)
        {
            preview.Clear();
            var heading = Box("row");
            heading.AddToClassList("spawn-heading");
            heading.Add(Text("Spawn timeline", "title"));
            preview.Add(heading);
            var groups = wave.Groups;
            string error = wave.ValidationError();
            if (!string.IsNullOrEmpty(error))
            {
                preview.Add(Text(error, "spawn-warning"));
                if (groups.Count > 1)
                {
                    var choices = Enumerable.Range(1, groups.Count).Select(i => $"Group {i:00}").ToList();
                    var picker = new DropdownField(choices, selected);
                    picker.RegisterValueChangedCallback(e => select?.Invoke(choices.IndexOf(e.newValue)));
                    preview.Add(picker);
                }
                return;
            }

            float last = groups.Max(g => g.End);
            var metrics = Box("row");
            metrics.AddToClassList("spawn-metrics");
            preview.Add(metrics);
            AddMetric("Enemies", groups.Sum(g => (long)g.Count).ToString());
            AddMetric("Total HP", groups.Sum(g => (long)g.Count * g.Health).ToString());
            AddMetric("Last spawn", $"{last:0.##} s");

            var ruler = Box("row");
            ruler.AddToClassList("spawn-ruler");
            ruler.Add(Text("Start  ·  0 s", "caption"));
            ruler.Add(Text("Select a group to edit", "muted"));
            ruler.Add(Text($"End of spawns  ·  {last:0.##} s", "caption"));
            preview.Add(ruler);

            // Reserve enough room for a readable label even for instantaneous groups.
            // Dots stay on the true time scale regardless of the label width.
            var lanes = new List<(VisualElement track, float right)>();
            var colors = groups.Select(g => g.Enemy).Distinct().ToList();
            var ordered = Enumerable.Range(0, groups.Count).OrderBy(i => groups[i].Start).ToArray();
            // Pack short, consecutive labels together while keeping the dots on the time axis.
            bool sequential = ordered.Length >= 3 && ordered.Length <= 6 &&
                Enumerable.Range(1, ordered.Length - 1).All(i => groups[ordered[i]].Start > groups[ordered[i - 1]].End);
            float previousRight = 0;
            for (int order = 0; order < ordered.Length; order++)
            {
                int index = ordered[order];
                var group = groups[index];
                float start = Percent(group.Start);
                float end = Percent(group.End);
                float width = Mathf.Max(19f, end - start);
                float left = Mathf.Clamp((start + end - width) / 2f, 0, 100f - width);
                if (sequential)
                {
                    left = previousRight;
                    int remaining = ordered.Length - order - 1;
                    float right = remaining == 0 ? 100f : Mathf.Clamp(
                        (end + Percent(groups[ordered[order + 1]].Start)) * .5f, left + 16f, 100f - remaining * 16f);
                    previousRight = right;
                    width = right - left - (remaining == 0 ? 0 : .7f);
                }
                int lane = sequential && lanes.Count > 0 ? 0 : lanes.FindIndex(l => l.right + 1 <= left);
                if (lane < 0)
                {
                    lane = lanes.Count;
                    var track = Box("spawn-track");
                    preview.Add(track);
                    lanes.Add((track, 0));
                }

                var line = lanes[lane].track;
                lanes[lane] = (line, left + width);
                string name = $"{group.Count} × {group.Enemy.DisplayName}";
                string span = start == end ? $"{group.Start:0.##} s" : $"{group.Start:0.##} – {group.End:0.##} s";
                var block = Button("", () => select?.Invoke(index), "spawn-range");
                block.style.left = Length.Percent(left);
                block.style.width = Length.Percent(width);
                block.AddToClassList("tint-" + colors.IndexOf(group.Enemy) % 4);
                block.EnableInClassList("active-group", index == selected);
                block.tooltip = $"Group {index + 1:00}   {name}   {span}\n{group.Health} HP   {group.MoveSpeed} u/s";
                block.Add(Text(name, "spawn-name"));
                block.Add(Text(span, "spawn-span"));
                line.Add(block);

                // Bound the number of elements for large groups.
                int markers = group.Interval == 0 ? 1 : group.Count;
                int visible = Mathf.Min(markers, 32);
                for (int j = 0; j < visible; j++)
                {
                    int ordinal = visible == 1 ? 0 : (int)((long)j * (markers - 1) / (visible - 1));
                    float time = group.Start + ordinal * group.Interval;
                    var dot = Box("spawn-dot");
                    dot.style.left = Length.Percent(Percent(time));
                    dot.tooltip = group.Interval == 0 ? $"{group.Count} at {time:0.##} s" : $"#{ordinal + 1} at {time:0.##} s";
                    line.Add(dot);
                }
            }

            float Percent(float time) => last > 0 ? time / last * 100f : 0f;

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
