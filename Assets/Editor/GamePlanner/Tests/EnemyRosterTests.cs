using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Editor.Planner.Tests
{
    public sealed class EnemyRosterTests
    {
        [Test]
        public void PlannerDiscoversWalkerAndEachVariantWithItsOwnSprite()
        {
            string[] variants =
            {
                "Runner", "Brute", "Spitter", "Screamer", "Armored", "Exploder", "Crawler", "InfectedDog", "Variant"
            };
            using var draft = new PlannerDraft();
            draft.Load();
            var enemies = draft.Enemies;
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var enemy in enemies)
            {
                Assert.IsNull(enemy.ValidationError(), enemy.name);
                Assert.IsTrue(ids.Add(enemy.Id), $"Duplicate ID {enemy.Id}");
            }

            const string root = "Assets/Features/Enemies";
            var walker = enemies.Single(e => e.Id == "walker");
            Assert.IsNull(walker.Model, "Walker uses its existing animation set.");
            var firstFrame = AssetDatabase.LoadAssetAtPath<Sprite>($"{root}/Walker/Frames/walker_walk_01.png");
            Assert.IsNotNull(firstFrame);
            var sprites = new HashSet<Sprite> { firstFrame };
            foreach (string key in variants)
            {
                var enemy = enemies.SingleOrDefault(e => e.name == key);
                Assert.IsNotNull(enemy, key);
                Assert.IsNotNull(enemy.Model, key);
                Assert.AreEqual($"{root}/{key}/Frames/{key}.png", AssetDatabase.GetAssetPath(enemy.Model), key);
                Assert.IsTrue(sprites.Add(enemy.Model), $"Duplicate sprite for {key}");
            }
            Assert.AreEqual(10, sprites.Count);
        }
    }
}
