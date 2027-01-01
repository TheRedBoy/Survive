using NUnit.Framework;
using Survive.Enemies;
using Survive.Waves;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Survive.Editor.Planner.Tests
{
    public sealed class WaveDesignerTests
    {
        private WaveDefinition _wave;
        private EnemyDefinition _enemy;

        [SetUp]
        public void SetUp()
        {
            _wave = ScriptableObject.CreateInstance<WaveDefinition>();
            _enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            using var so = new SerializedObject(_enemy);
            so.FindProperty("_id").stringValue = "walker";
            so.FindProperty("_displayName").stringValue = "Walker";
            so.FindProperty("_health").intValue = 15;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_wave);
            Object.DestroyImmediate(_enemy);
        }

        [Test]
        public void CopyInsertsIndependentGroupBesideSourceAndPreservesFollowingRows()
        {
            using var so = new SerializedObject(_wave);
            Append(so, 4, 3, 2);
            var source = so.FindProperty("_groups").GetArrayElementAtIndex(0);
            source.FindPropertyRelative("_healthOverride").intValue = 30;
            source.FindPropertyRelative("_speedOverride").floatValue = 4;
            Append(so, 2, 1, 0);
            GamePlannerWindow.AppendGroup(so, null, 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            var copy = _wave.Groups[1];
            Assert.That(copy, Is.Not.SameAs(_wave.Groups[0]));
            Assert.That(copy.Enemy, Is.SameAs(_enemy));
            Assert.That(copy.Health, Is.EqualTo(30));
            Assert.That(copy.MoveSpeed, Is.EqualTo(4));
            Assert.That(_wave.Groups[2].Health, Is.EqualTo(_enemy.Health));
            Assert.That(_wave.Groups[2].MoveSpeed, Is.EqualTo(_enemy.MoveSpeed));
            Assert.That(copy.Count, Is.EqualTo(4));
            Assert.That(copy.Start, Is.EqualTo(3));
            Assert.That(copy.Interval, Is.EqualTo(2));
            Assert.That(_wave.Groups[2].Count, Is.EqualTo(2));
        }

        [Test]
        public void PreviewShowsAggregateHealthAndLastSpawnAcrossOverlappingGroups()
        {
            using var so = new SerializedObject(_wave);
            Append(so, 4, 3, 2);
            Append(so, 2, 5, 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            var preview = new VisualElement();
            GamePlannerWindow.DrawSpawnPreview(preview, _wave);
            var totals = preview.Query<Label>(className: "spawn-total").ToList();
            Assert.That(totals.ConvertAll(label => label.text), Is.EqualTo(new[] { "6", "90", "9 s" }));
            Assert.That(preview.Query(className: "spawn-track").ToList().Count, Is.EqualTo(2));
            Assert.That(preview.Query(className: "spawn-range").ToList().Count, Is.EqualTo(2));
            Assert.That(preview.Query(className: "spawn-dot").ToList().Count, Is.EqualTo(5),
                "Four individual spawns and one simultaneous pair.");
        }

        [Test]
        public void InvalidGroupReplacesStalePreviewWithValidationMessage()
        {
            using var so = new SerializedObject(_wave);
            Append(so, 1, 0, 0);
            so.ApplyModifiedPropertiesWithoutUndo();
            var preview = new VisualElement();
            GamePlannerWindow.DrawSpawnPreview(preview, _wave);
            Assert.That(preview.Q(className: "spawn-range"), Is.Not.Null);

            GamePlannerWindow.AppendGroup(so, null);
            so.ApplyModifiedPropertiesWithoutUndo();
            GamePlannerWindow.DrawSpawnPreview(preview, _wave);
            Assert.That(preview.Q(className: "spawn-range"), Is.Null);
            Assert.That(preview.Q<Label>(className: "spawn-warning").text, Is.EqualTo(_wave.ValidationError()));
        }

        [Test]
        public void SequentialGroupsShowFiveSelectableBlocksInOneLane()
        {
            using var draft = new PlannerDraft();
            draft.Load();
            using var data = new SerializedObject(_wave);
            string[] ids = { "walker", "runner", "walker", "brute", "spitter" };
            int[] counts = { 2, 3, 5, 2, 5 };
            for (int i = 0; i < ids.Length; i++)
            {
                var enemy = draft.Enemies.Find(e => e.Id == ids[i]);
                Assert.IsNotNull(enemy, ids[i]);
                GamePlannerWindow.AppendGroup(data, enemy);
                data.FindProperty("_groups").GetArrayElementAtIndex(i).FindPropertyRelative("_count").intValue = counts[i];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var preview = new VisualElement();
            GamePlannerWindow.DrawSpawnPreview(preview, _wave);
            Assert.AreEqual(1, preview.Query(className: "spawn-track").ToList().Count);
            Assert.AreEqual(5, preview.Query<Button>(className: "spawn-range").ToList().Count);
            Assert.AreEqual(17, preview.Query(className: "spawn-dot").ToList().Count);
            Assert.AreEqual(22.4f, _wave.Groups[4].End, .001f);
        }

        [Test]
        public void AddFollowsLastSpawnEvenWhenRowsAreOutOfOrder()
        {
            using var so = new SerializedObject(_wave);
            Append(so, 4, 3, 2);
            Append(so, 2, 1, 0);
            GamePlannerWindow.AppendGroup(so, _enemy);
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(_wave.Groups[2].Start, Is.EqualTo(10.4f).Within(0.001f));
        }

        [Test]
        public void TimelineSelectsSourceIndexInChronologicalOrderAndTotalsOverriddenHp()
        {
            using var so = new SerializedObject(_wave);
            Append(so, 3, 4, 1);
            Append(so, 2, 0, 1);
            so.FindProperty("_groups").GetArrayElementAtIndex(1).FindPropertyRelative("_healthOverride").intValue = 40;
            so.ApplyModifiedPropertiesWithoutUndo();
            var preview = new VisualElement();
            int selected = -1;
            GamePlannerWindow.DrawSpawnPreview(preview, _wave, 0, i => selected = i);
            Assert.That(preview.Query(className: "spawn-track").ToList().Count, Is.EqualTo(1));
            Assert.That(preview.Query<Label>(className: "spawn-total").ToList()[1].text, Is.EqualTo("125"));
            var blocks = preview.Query<Button>(className: "spawn-range").ToList();
            Assert.That(blocks[0].Q<Label>(className: "spawn-name").text, Is.EqualTo("2 × Walker"));
            Assert.That(blocks[1].style.left.value.value, Is.EqualTo(100f * 4 / 6).Within(0.001f));
            var window = ScriptableObject.CreateInstance<GamePlannerWindow>();
            try
            {
                window.ShowUtility();
                window.rootVisualElement.Add(preview);
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = blocks[0];
                blocks[0].SendEvent(submit);
                Assert.That(selected, Is.EqualTo(1));
            }
            finally { window.Close(); }
        }

        private void Append(SerializedObject so, int count, float start, float interval)
        {
            GamePlannerWindow.AppendGroup(so, _enemy);
            var groups = so.FindProperty("_groups");
            var group = groups.GetArrayElementAtIndex(groups.arraySize - 1);
            group.FindPropertyRelative("_count").intValue = count;
            group.FindPropertyRelative("_start").floatValue = start;
            group.FindPropertyRelative("_interval").floatValue = interval;
        }
    }
}
