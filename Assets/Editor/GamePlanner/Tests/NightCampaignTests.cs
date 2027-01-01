using NUnit.Framework;
using Survive.Waves;
using UnityEditor;
using UnityEngine;

namespace Survive.Editor.Planner.Tests
{
    public sealed class NightCampaignTests
    {
        private WaveCampaign _campaign;

        [SetUp]
        public void SetUp()
        {
            _campaign = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WaveCampaign>(
                "Assets/Features/Waves/Definitions/Campaign.asset"));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_campaign);

        [Test]
        public void SingleWaveNightsKeepProgressNumbers()
        {
            Configure(1, 1, 1, 1, 1, 1);
            Assert.That(_campaign.ValidationError(), Is.Null);
            Assert.That(_campaign.Position(1), Is.EqualTo((1, 1, 1)));
            Assert.That(_campaign.Position(2), Is.EqualTo((2, 1, 1)));
        }

        [Test]
        public void BoundariesAndRepeatedWavesMapBackToGlobalProgress()
        {
            Configure(2, 1, 3);
            Assert.That(_campaign.ValidationError(), Is.Null);
            Assert.That(_campaign.NightCount, Is.EqualTo(3));
            Assert.That(_campaign.Position(0), Is.EqualTo((1, 1, 2)));
            Assert.That(_campaign.Position(2), Is.EqualTo((1, 2, 2)));
            Assert.That(_campaign.Position(3), Is.EqualTo((2, 1, 1)));
            Assert.That(_campaign.Position(4), Is.EqualTo((3, 1, 3)));
            Assert.That(_campaign.Position(6), Is.EqualTo((3, 3, 3)));
            Assert.That(_campaign.Position(7), Is.EqualTo((4, 1, 1)));
            Assert.That(_campaign.Position(9), Is.EqualTo((6, 1, 1)));
            Assert.That(_campaign.ForWave(9), Is.SameAs(_campaign.Waves[5]));
            for (int global = 1; global <= 9; global++)
            {
                var position = _campaign.Position(global);
                Assert.That(_campaign.CountForNight(position.Night), Is.EqualTo(position.Count));
                Assert.That(_campaign.FirstWaveOfNight(position.Night) + position.Wave - 1, Is.EqualTo(global));
            }
            Assert.That(_campaign.Position(int.MaxValue), Is.EqualTo((int.MaxValue - 3, 1, 1)));
            Assert.That(_campaign.FirstWaveOfNight(int.MaxValue), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void LegacyCampaignWithoutCountsUsesOneWavePerNight()
        {
            Configure();
            Assert.That(_campaign.ValidationError(), Is.Null);
            Assert.That(_campaign.NightCount, Is.EqualTo(6));
            Assert.That(_campaign.Position(6), Is.EqualTo((6, 1, 1)));
            Assert.That(_campaign.FirstWaveOfNight(7), Is.EqualTo(7));
            Assert.That(_campaign.CountForNight(4), Is.EqualTo(1));
        }

        [TestCase(0, 6)]
        [TestCase(7, -1)]
        [TestCase(2, 3)]
        [TestCase(4, 3)]
        public void InvalidNightCountsPreventValidation(int first, int second)
        {
            Configure(first, second);
            Assert.That(_campaign.ValidationError(), Is.Not.Null);
        }

        private void Configure(params int[] counts)
        {
            using var data = new SerializedObject(_campaign);
            var waves = data.FindProperty("_waves");
            waves.arraySize = 6;
            for (int i = 0; i < waves.arraySize; i++)
                waves.GetArrayElementAtIndex(i).objectReferenceValue = _campaign.ForWave(i + 1);
            var nights = data.FindProperty("_nightWaveCounts");
            nights.arraySize = counts.Length;
            for (int i = 0; i < counts.Length; i++)
                nights.GetArrayElementAtIndex(i).intValue = counts[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
