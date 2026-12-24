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
        private Component _combat;
        private Component _barricade;
        private Transform _aim;
        private readonly List<int> _rewards = new List<int>();

        [SetUp]
        public void SetUp()
        {
            _rewards.Clear();
            _root = new GameObject("Combat restart test");
            _combat = Child("Combat").AddComponent(RuntimeType("Survive.Waves.FirstWaveCombat"));
            _barricade = Child("Barricade").AddComponent(RuntimeType("Survive.Shelter.BarricadeHealth"));
            _aim = Child("Aim").transform;
            _aim.localRotation = Quaternion.Euler(0, 0, 25);
            GameObject template = Child("Zombie template");
            template.SetActive(false);
            Component movement = template.AddComponent(RuntimeType("Survive.Enemies.ZombieMovement"));
            SetField(_combat, "_barricade", _barricade);
            SetField(_combat, "_defenderAimPivot", _aim);
            SetField(_combat, "_zombieTemplate", movement);
            SetField(_combat, "_spawnX", 1f);
            SetField(_combat, "_spawnInterval", 0.02f);
            _combat.GetType().GetEvent("EnemyKilled").AddEventHandler(_combat, (Action<int>)_rewards.Add);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UnityEngine.Object.Destroy(_root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Defeat_DespawnsSurvivors_AndRestartResetsHealthAndEnemyAttack()
        {
            SetField(_combat, "_defenderEnabled", false);
            SetField(_combat, "_enemyCount", 3);
            SetField(_combat, "_enemyAttackInterval", 10f);
            SetField(_barricade, "_maxHealth", 8);
            Call(_combat, "Begin");
            yield return Until(() => Read<int>(_combat, "LivingEnemyCount") == 3);
            Call(_combat, "Begin");
            Assert.That(Read<int>(_combat, "LivingEnemyCount"), Is.EqualTo(3));
            Assert.That(Read<bool>(_combat, "SpawningFinished"), Is.True);
            Transform oldEnemy = _combat.transform.GetChild(0);
            yield return Until(() => Read<bool>(_barricade, "IsDestroyed"));
            Assert.That(Read<int>(_combat, "LivingEnemyCount"), Is.Zero);
            Assert.That(oldEnemy == null || !oldEnemy.gameObject.activeSelf, Is.True);
            Assert.That(_rewards, Is.Empty);

            Call(_combat, "Stop");
            Call(_combat, "Begin");
            Assert.That(Read<bool>(_combat, "SpawningFinished"), Is.False);
            Assert.That(Read<int>(_barricade, "CurrentHealth"), Is.EqualTo(8));
            yield return Until(() => Read<int>(_combat, "LivingEnemyCount") > 0);
            Assert.That(oldEnemy == null, Is.True, "Unity should have destroyed the old clone.");
            Assert.That(Read<int>(_barricade, "CurrentHealth"), Is.EqualTo(8));
            yield return Until(() => Read<bool>(_barricade, "IsDestroyed"));
            Assert.That(Read<int>(_combat, "LivingEnemyCount"), Is.Zero);
            Assert.That(_rewards, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Victory_RefreshesDefenderCooldown_AndDuplicateBeginKeepsLiveAttempt()
        {
            SetField(_combat, "_enemyCount", 1);
            SetField(_combat, "_enemyHealth", 10);
            SetField(_combat, "_spawnInterval", 30f);
            SetField(_combat, "_defenderAttackInterval", 30f);
            Call(_combat, "Begin");
            yield return Until(() => _rewards.Count == 1);
            Assert.That(Read<bool>(_combat, "SpawningFinished"), Is.True);
            Assert.That(Read<int>(_combat, "LivingEnemyCount"), Is.Zero);
            Assert.That(Quaternion.Angle(_aim.localRotation, Quaternion.Euler(0, 0, 25)), Is.LessThan(0.01f));

            Call(_combat, "Stop");
            Call(_combat, "Begin");
            Call(_barricade, "TakeDamage", 1);
            Call(_combat, "Begin");
            Assert.That(Read<int>(_barricade, "CurrentHealth"), Is.EqualTo(99));
            Assert.That(Read<bool>(_combat, "SpawningFinished"), Is.False);
            yield return Until(() => _rewards.Count == 2);
            yield return null;
            Assert.That(Read<int>(_barricade, "CurrentHealth"), Is.EqualTo(99), "The defender should kill before arrival.");
            Assert.That(_combat.transform.childCount, Is.Zero);
            Assert.That(_rewards, Is.EqualTo(new[] { 20, 20 }));
        }

        [UnityTest]
        public IEnumerator Floor2Defender_ContributesDamageOnlyAfterAssignment_AndKeepsFiringOnRetry()
        {
            Transform floor2Aim = AddFloor2Post();
            SetField(_combat, "_enemyHealth", 20);
            Call(_combat, "SetFloor2DefenderAssigned", false);
            Assert.That(floor2Aim.gameObject.activeSelf, Is.False);

            Call(_combat, "Begin");
            yield return Until(() => Read<int>(_combat, "LivingEnemyCount") == 1);
            Assert.That(_rewards, Is.Empty, "The ground defender alone should leave the enemy alive.");
            Call(_combat, "Stop");

            SetField(_combat, "_enemyCount", 2);
            SetField(_barricade, "_maxHealth", 8);
            Call(_combat, "SetFloor2DefenderAssigned", true);
            Assert.That(floor2Aim.gameObject.activeSelf, Is.True);
            Call(_combat, "Begin");
            yield return Until(() => Read<bool>(_barricade, "IsDestroyed"));
            Assert.That(Read<int>(_combat, "LivingEnemyCount"), Is.Zero);
            Assert.That(_rewards, Is.EqualTo(new[] { 20 }));

            Call(_combat, "Begin");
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
            Call(_combat, "SetFloor2DefenderAssigned", true);

            Call(_combat, "Begin");
            yield return Until(() => _rewards.Count > 0);
            yield return null;

            Assert.That(Read<bool>(_combat, "SpawningFinished"), Is.False);
            Assert.That(Read<int>(_combat, "LivingEnemyCount"), Is.Zero);
            Assert.That(_rewards, Is.EqualTo(new[] { 20 }));
        }

        private Transform AddFloor2Post()
        {
            Transform floor2Aim = Child("Floor 2 aim").transform;
            floor2Aim.localPosition = Vector3.up;
            SetField(_combat, "_floor2DefenderAimPivot", floor2Aim);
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

        private static Type RuntimeType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

        private static T Read<T>(Component component, string property) =>
            (T)component.GetType().GetProperty(property).GetValue(component);

        private static void Call(Component component, string method, params object[] arguments) =>
            component.GetType().GetMethod(method).Invoke(component, arguments);

        private static void SetField(Component component, string field, object value) =>
            component.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(component, value);
    }
}
