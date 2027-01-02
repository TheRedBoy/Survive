using NUnit.Framework;
using Survive.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace Survive.Shelter.Tests
{
    public sealed class MeleeAnimationTests
    {
        [TestCase("Runner", "runner_run", "runner_attack", 16, 768)]
        [TestCase("Brute", "brute_walk", "brute_smash", 20, 320)]
        public void MovementLoopsAndStrikesUsePackedFrames(string enemy, string gait, string strike,
            int steps, int stridePixels)
        {
            string root = $"Assets/Features/Enemies/{enemy}/{enemy}";
            var set = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(root + ".asset").AnimationSet;
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(root + "Atlas.spriteatlasv2");
            Assert.That(atlas.spriteCount, Is.EqualTo(steps + 16));
            Assert.That(set.FacesRight, Is.True);
            float stride = stridePixels / 335f;
            for (int i = 0; i < steps; i++)
            {
                Sprite pose = set.Walk((i + .5f) * stride / steps);
                Assert.That(pose.name, Is.EqualTo($"{gait}_{i + 1:00}"));
                Assert.That(atlas.CanBindTo(pose), Is.True, pose.name);
            }

            Assert.That(set.Walk(stride + .001f), Is.SameAs(set.Walk(0f)));
            Assert.That(set.AttackWindup, Is.EqualTo(.25f));
            for (int i = 0; i < 16; i++)
            {
                Sprite pose = set.Attack((i + .5f) / 24f);
                Assert.That(pose.name, Is.EqualTo($"{strike}_{i + 1:00}"));
                Assert.That(atlas.CanBindTo(pose), Is.True, pose.name);
            }

            Assert.That(set.FallbackSprite, Is.SameAs(set.Attack(set.AttackDuration)));
        }
    }
}
