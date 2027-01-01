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
            Append(so, 2, 1, 0);
            GamePlannerWindow.AppendGroup(so, null, 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            var copy = _wave.Groups[1];
            Assert.That(copy, Is.Not.SameAs(_wave.Groups[0]));
            Assert.That(copy.Enemy, Is.SameAs(_enemy));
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
