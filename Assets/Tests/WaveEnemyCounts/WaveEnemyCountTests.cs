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
        private Waves.FirstWaveCombat _combat;
        private SerializedObject _settings;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Wave enemy count test");
            _combat = _root.AddComponent<Waves.FirstWaveCombat>();
            _settings = new SerializedObject(_combat);
            _settings.FindProperty("_campaign").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Waves.WaveCampaign>(
                "Assets/Features/Waves/Definitions/Campaign.asset");
            _settings.FindProperty("_barricade").objectReferenceValue = _root.AddComponent<Shelter.BarricadeHealth>();
            var slots = _settings.FindProperty("_attackSlots");
            slots.arraySize = 1;
            slots.GetArrayElementAtIndex(0).objectReferenceValue = _root.transform;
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
            _combat.BeginWave(waveNumber);

            AssertSpawningFinishesAt(expectedCount);
        }

        [TestCase(1, 3)]
        [TestCase(2, 8)]
        [TestCase(9, 8)]
        public void BeginWave_UsesSerializedCount(int waveNumber, int expectedCount)
        {
            TuneCounts(3, 8);

            _combat.BeginWave(waveNumber);

            AssertSpawningFinishesAt(expectedCount);
        }

        [Test]
        public void Begin_StartsWaveOneWithSerializedCount()
        {
            TuneCounts(3, 8);

            _combat.Begin();

            AssertSpawningFinishesAt(3);
        }

        [Test]
        public void ActiveAttempt_KeepsCountUntilFreshStart()
        {
            _combat.BeginWave(2);
            TuneCounts(3, 8);
            _combat.BeginWave(1);

            AssertSpawningFinishesAt(6);

            _combat.Stop();
            _combat.BeginWave(2);

            AssertSpawningFinishesAt(8);
        }

        private void TuneCounts(int firstWaveCount, int secondWaveCount)
        {
            _settings.Update();
            _settings.FindProperty("_enemyCount").intValue = firstWaveCount;
            _settings.FindProperty("_waveTwoEnemyCount").intValue = secondWaveCount;
            _settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertSpawningFinishesAt(int count)
        {
            // Advance the spawn counter without instantiating enemies in Edit Mode.
            FieldInfo spawned = typeof(Waves.FirstWaveCombat).GetField("_spawned", BindingFlags.Instance | BindingFlags.NonPublic);
            spawned.SetValue(_combat, count - 1);
            Assert.That(_combat.SpawningFinished, Is.False);
            spawned.SetValue(_combat, count);
            Assert.That(_combat.SpawningFinished, Is.True);
        }
    }
}
