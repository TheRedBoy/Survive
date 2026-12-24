using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Tests.WaveEnemyCounts
{
    public sealed class WaveEnemyCountTests
    {
        private GameObject _root;
        private Component _combat;
        private Type _combatType;
        private SerializedObject _settings;

        [SetUp]
        public void SetUp()
        {
            _combatType = Type.GetType("Survive.Waves.FirstWaveCombat, Assembly-CSharp", true);
            Type barricadeType = Type.GetType("Survive.Shelter.BarricadeHealth, Assembly-CSharp", true);
            _root = new GameObject("Wave enemy count test");
            _combat = _root.AddComponent(_combatType);
            _settings = new SerializedObject(_combat);
            _settings.FindProperty("_barricade").objectReferenceValue = _root.AddComponent(barricadeType);
            _settings.FindProperty("_defenderAimPivot").objectReferenceValue = _root.transform;
            _settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            _settings?.Dispose();
            Object.DestroyImmediate(_root);
        }

        [TestCase(1, 5)]
        [TestCase(2, 6)]
        [TestCase(9, 6)]
        public void BeginWave_UsesDefaultCount(int waveNumber, int expectedCount)
        {
            BeginWave(waveNumber);

            AssertSpawningFinishesAt(expectedCount);
        }

        [TestCase(1, 3)]
        [TestCase(2, 8)]
        [TestCase(9, 8)]
        public void BeginWave_UsesSerializedCount(int waveNumber, int expectedCount)
        {
            TuneCounts(3, 8);

            BeginWave(waveNumber);

            AssertSpawningFinishesAt(expectedCount);
        }

        [Test]
        public void Begin_StartsWaveOneWithSerializedCount()
        {
            TuneCounts(3, 8);

            _combatType.GetMethod("Begin").Invoke(_combat, null);

            AssertSpawningFinishesAt(3);
        }

        [Test]
        public void ActiveAttempt_KeepsCountUntilFreshStart()
        {
            BeginWave(2);
            TuneCounts(3, 8);
            BeginWave(1);

            AssertSpawningFinishesAt(6);

            _combatType.GetMethod("Stop").Invoke(_combat, null);
            BeginWave(2);

            AssertSpawningFinishesAt(8);
        }

        private void TuneCounts(int firstWaveCount, int secondWaveCount)
        {
            _settings.Update();
            _settings.FindProperty("_enemyCount").intValue = firstWaveCount;
            _settings.FindProperty("_waveTwoEnemyCount").intValue = secondWaveCount;
            _settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private void BeginWave(int waveNumber)
        {
            _combatType.GetMethod("BeginWave").Invoke(_combat, new object[] { waveNumber });
        }

        private void AssertSpawningFinishesAt(int count)
        {
            // Advance the spawn counter without instantiating enemies in Edit Mode.
            FieldInfo spawned = _combatType.GetField("_spawned", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo spawningFinished = _combatType.GetProperty("SpawningFinished");
            spawned.SetValue(_combat, count - 1);
            Assert.That(spawningFinished.GetValue(_combat), Is.False);
            spawned.SetValue(_combat, count);
            Assert.That(spawningFinished.GetValue(_combat), Is.True);
        }
    }
}
