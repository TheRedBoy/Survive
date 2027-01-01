using NUnit.Framework;
using Survive.Enemies;
using Survive.Waves;
using UnityEditor;
using UnityEngine;

namespace Survive.Editor.Planner.Tests
{
    public sealed class ZombieDesignerTests
    {
        [Test]
        public void BarricadeEstimateUsesFirstAttackSlotAndRejectsInvalidSpeeds()
        {
            Assert.AreEqual($"{3.63:0.00} s", GamePlannerWindow.TravelEstimate(2));
            Assert.AreEqual("—", GamePlannerWindow.TravelEstimate(0));
            Assert.AreEqual("—", GamePlannerWindow.TravelEstimate(float.NaN));
            Assert.AreEqual("—", GamePlannerWindow.TravelEstimate(float.PositiveInfinity));
        }

        [Test]
        public void UsageCombinesRepeatedGroupsAndIgnoresOtherOrMissingZombies()
        {
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            var other = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                using var so = new SerializedObject(wave);
                GamePlannerWindow.AppendGroup(so, enemy);
                GamePlannerWindow.AppendGroup(so, other);
                GamePlannerWindow.AppendGroup(so, null);
                GamePlannerWindow.AppendGroup(so, enemy);
                so.FindProperty("_groups").GetArrayElementAtIndex(3).FindPropertyRelative("_count").intValue = 7;
                so.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual((2, 8L), GamePlannerWindow.ZombieUsage(wave, enemy));
                Assert.AreEqual((1, 1L), GamePlannerWindow.ZombieUsage(wave, other));
                Assert.AreEqual((0, 0L), GamePlannerWindow.ZombieUsage(null, enemy));
            }
            finally
            {
                Object.DestroyImmediate(wave);
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(other);
            }
        }
    }
}
