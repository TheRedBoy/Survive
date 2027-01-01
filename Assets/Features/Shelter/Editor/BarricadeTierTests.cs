using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Shelter.Tests
{
    public sealed class BarricadeTierTests
    {
        private static ShelterPresentationCatalog Kaj =>
            AssetDatabase.LoadAssetAtPath<ShelterPresentationCatalog>(
                "Assets/Features/Shelter/Kaj/KajPresentation.asset");

        [Test]
        public void KajLinksEachPurchaseToItsRulesSpriteAndCableAnchor()
        {
            var catalog = Kaj;
            var rules = catalog.Shelter.CreateRules().BarricadeTiers;
            var tier = catalog.Shelter.BarricadeRoot;
            var ids = new[] { "barricade-01", "barbed-wire-01", "barricade-03", "barricade-04", "barricade-05" };
            var costs = new[] { 0, 100, 150, 200, 250 };
            var anchors = new[]
            {
                new Vector2(28, 91), new Vector2(54, 83), new Vector2(55, 86),
                new Vector2(87, 161), new Vector2(86, 158)
            };
            Assert.AreEqual(ids.Length, rules.Count);
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreEqual(ids[i], tier.Id);
                Assert.AreEqual(tier.Id, rules[i].Id);
                Assert.AreEqual(costs[i], rules[i].Cost);
                Assert.AreEqual(i * 25, rules[i].HealthBonus);
                var visual = catalog.BarricadeVisual(i + 1);
                Assert.AreEqual($"barricade_ch1_tier{i + 1:00}", visual.Sprite.name);
                Assert.AreEqual(anchors[i], visual.ShacklePixels);
                tier = tier.Next;
            }
            Assert.IsNull(tier);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => catalog.BarricadeVisual(ids.Length + 1));
        }

        [Test]
        public void TierWithoutArtKeepsPreviousSpriteAndAnchor()
        {
            var catalog = Object.Instantiate(Kaj);
            try
            {
                using var data = new SerializedObject(catalog);
                data.FindProperty("_barricades").arraySize = 4;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual(catalog.BarricadeVisual(4), catalog.BarricadeVisual(5));
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void CreatingRulesRejectsCycles()
        {
            var shelter = Object.Instantiate(Kaj.Shelter);
            var root = Object.Instantiate(shelter.BarricadeRoot);
            try
            {
                using var definition = new SerializedObject(shelter);
                definition.FindProperty("_barricadeRoot").objectReferenceValue = root;
                definition.ApplyModifiedPropertiesWithoutUndo();
                using var tier = new SerializedObject(root);
                tier.FindProperty("_next").objectReferenceValue = root;
                tier.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<System.InvalidOperationException>(() => shelter.CreateRules());
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(shelter);
            }
        }
    }
}
