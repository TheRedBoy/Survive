using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Survive.Tests.FirstWaveCombatRestart
{
    public sealed class FirstWaveCombatRestartTests
    {
        private GameObject _root;
        private Waves.FirstWaveCombat _combat;
        private Shelter.BarricadeHealth _barricade;
        private Transform _aim;
        private readonly List<int> _rewards = new List<int>();

        [SetUp]
        public void SetUp()
        {
            _rewards.Clear();
            _root = new GameObject("Combat restart test");
            _combat = Child("Combat").AddComponent<Waves.FirstWaveCombat>();
            SetField(_combat, "_campaign", UnityEditor.AssetDatabase.LoadAssetAtPath<Waves.WaveCampaign>(
                "Assets/Features/Waves/Definitions/Campaign.asset"));
            _barricade = Child("Barricade").AddComponent<Shelter.BarricadeHealth>();
            _aim = Child("Aim").transform;
            _aim.localRotation = Quaternion.Euler(0, 0, 25);
            GameObject template = Child("Zombie template");
            template.SetActive(false);
            var movement = template.AddComponent<Enemies.ZombieMovement>();
            SetField(_combat, "_barricade", _barricade);
            var ground = new Waves.DefenderPost(_aim);
            Assign(ground, "starter");
            SetField(_combat, "_posts", new[] { ground });
            SetField(_combat, "_attackSlots", new[] { Child("Attack slot").transform });
            SetField(_combat, "_enemyDamage", 8);
            SetField(_combat, "_zombieTemplate", movement);
            SetField(_combat, "_spawnX", 1f);
            SetField(_combat, "_spawnInterval", 0.02f);
            _combat.EnemyKilled += _rewards.Add;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UnityEngine.Object.Destroy(_root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpotlightCarriesFractionalDamagePerAttackerAndCreditsEachKillOnce()
        {
            var run = new Waves.RunProgression(0, 1, false, 15, 60);
            Assert.IsTrue(run.TryStartAttempt());
            _combat.Abilities = run.Abilities;
            SetField(_combat, "_defenderEnabled", false);
            SetField(_combat, "_enemyCount", 3);
            SetField(_combat, "_enemyHealth", 1);
            SetField(_combat, "_spawnX", 0f);
            _combat.Begin();
            SetField(_combat, "_passThrough", true);
            yield return Until(() => _barricade.CurrentHealth <= 76);

            Assert.IsTrue(run.Abilities.TrySpotlight(0, 10, .5f, 1, 1, 0, 2));
            Transform lateArrival = _combat.transform.GetChild(0);
            lateArrival.position = Vector3.right * 2;
            _combat.ApplySpotlightDamage(.25f);
            run.Tick(.25f);
            Assert.That(_rewards, Is.Empty);
            lateArrival.position = Vector3.zero;
            _combat.ApplySpotlightDamage(1);
            run.Tick(1);
            _combat.ApplySpotlightDamage(1);
            Assert.AreEqual(1, _combat.LivingEnemyCount);
            Assert.That(_rewards, Is.EqualTo(new[] { 20, 20 }));
        }

        [UnityTest]
        public IEnumerator Defeat_DespawnsSurvivors_AndRestartResetsHealthAndEnemyAttack()
        {
            SetField(_combat, "_defenderEnabled", false);
            SetField(_combat, "_enemyCount", 3);
            SetField(_combat, "_enemyAttackInterval", 10f);
            SetField(_barricade, "_maxHealth", 8);
            _combat.Begin();
            yield return Until(() => _combat.LivingEnemyCount == 3);
            _combat.Begin();
            Assert.That(_combat.LivingEnemyCount, Is.EqualTo(3));
            Assert.That(_combat.SpawningFinished, Is.True);
            Transform oldEnemy = _combat.transform.GetChild(0);
            yield return Until(() => _barricade.IsDestroyed);
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(oldEnemy == null || !oldEnemy.gameObject.activeSelf, Is.True);
            Assert.That(_rewards, Is.Empty);

            _combat.Stop();
            _combat.Begin();
            Assert.That(_combat.SpawningFinished, Is.False);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(8));
            yield return Until(() => _combat.LivingEnemyCount > 0);
            Assert.That(oldEnemy == null, Is.True, "Unity should have destroyed the old clone.");
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(8));
            yield return Until(() => _barricade.IsDestroyed);
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(_rewards, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Victory_RefreshesDefenderCooldown_AndDuplicateBeginKeepsLiveAttempt()
        {
            SetField(_combat, "_enemyCount", 1);
            SetField(_combat, "_enemyHealth", 10);
            SetField(_combat, "_spawnInterval", 30f);
            SetField(_combat, "_defenderAttackInterval", 30f);
            _combat.Begin();
            yield return Until(() => _rewards.Count == 1);
            Assert.That(_combat.SpawningFinished, Is.True);
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(Quaternion.Angle(_aim.localRotation, Quaternion.Euler(0, 0, 25)), Is.LessThan(0.01f));

            _combat.Stop();
            _combat.Begin();
            _barricade.TakeDamage(1);
            _combat.Begin();
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(99));
            Assert.That(_combat.SpawningFinished, Is.False);
            yield return Until(() => _rewards.Count == 2);
            yield return null;
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(99), "The defender should kill before arrival.");
            Assert.That(_combat.transform.childCount, Is.Zero);
            Assert.That(_rewards, Is.EqualTo(new[] { 20, 20 }));
        }

        [UnityTest]
        public IEnumerator Floor2Defender_ContributesDamageOnlyAfterAssignment_AndKeepsFiringOnRetry()
        {
            Transform floor2Aim = AddFloor2Post();
            SetField(_combat, "_enemyHealth", 20);
            Assign(_combat.Posts[1], null);
            Assert.That(floor2Aim.gameObject.activeSelf, Is.False);

            _combat.Begin();
            yield return Until(() => _combat.LivingEnemyCount == 1);
            Assert.That(_rewards, Is.Empty, "The ground defender alone should leave the enemy alive.");
            _combat.Stop();

            SetField(_combat, "_enemyCount", 2);
            SetField(_barricade, "_maxHealth", 8);
            Assign(_combat.Posts[1], "defender-02");
            Assert.That(floor2Aim.gameObject.activeSelf, Is.True);
            _combat.Begin();
            yield return Until(() => _barricade.IsDestroyed);
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(_rewards, Is.EqualTo(new[] { 20 }));

            _combat.Begin();
            yield return Until(() => _rewards.Count == 2);
            Assert.That(_rewards, Is.EqualTo(new[] { 20, 20 }));
        }

        [UnityTest]
        public IEnumerator TwoDefendersReadyToFire_OnlyCreditOneKillPerEnemy()
        {
            AddFloor2Post();
            SetField(_combat, "_enemyCount", 2);
            SetField(_combat, "_enemyHealth", 10);
            SetField(_combat, "_spawnInterval", 30f);
            Assign(_combat.Posts[1], "defender-02");

            _combat.Begin();
            yield return Until(() => _rewards.Count > 0);
            yield return null;

            Assert.That(_combat.SpawningFinished, Is.False);
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(_rewards, Is.EqualTo(new[] { 20 }));
        }

        private Transform AddFloor2Post()
        {
            Transform floor2Aim = Child("Floor 2 aim").transform;
            floor2Aim.localPosition = Vector3.up;
            var upstairs = new Waves.DefenderPost(floor2Aim);
            Assign(upstairs, "defender-02");
            SetField(_combat, "_posts", new[] { _combat.Posts[0], upstairs });
            SetField(_combat, "_enemyCount", 1);
            SetField(_combat, "_defenderAttackInterval", 30f);
            return floor2Aim;
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform, false);
            return child;
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Combat condition timed out.");
                yield return null;
            }
        }

        private static void Assign(Waves.DefenderPost post, string hero) =>
            typeof(Waves.DefenderPost).GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(post, new object[] { hero, null });

        private static void SetField(Component component, string field, object value) =>
            component.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(component, value);
    }
}
