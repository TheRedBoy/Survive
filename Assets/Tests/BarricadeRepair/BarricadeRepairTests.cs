using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Tests.BarricadeRepair
{
    public sealed class BarricadeRepairTests
    {
        private GameObject _root;
        private Component _barricade;
        private Type _barricadeType;

        [SetUp]
        public void SetUp()
        {
            _barricadeType = Type.GetType("Survive.Shelter.BarricadeHealth, Assembly-CSharp", true);
            _root = new GameObject("Barricade repair test");
            _barricade = _root.AddComponent(_barricadeType);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Repair_RestoresPartOfMissingHealth()
        {
            TakeDamage(40);

            Assert.That(CanRepair, Is.True);
            Assert.That(TryRepair(15), Is.True);
            Assert.That(CurrentHealth, Is.EqualTo(MaxHealth - 25));
            Assert.That(CanRepair, Is.True);
        }

        [Test]
        public void Repair_ClampsEvenWithLargestAmount()
        {
            TakeDamage(1);

            Assert.That(TryRepair(int.MaxValue), Is.True);
            Assert.That(CurrentHealth, Is.EqualTo(MaxHealth));
            Assert.That(CanRepair, Is.False);
        }

        [Test]
        public void Repair_RejectsFullHealth()
        {
            Assert.That(CanRepair, Is.False);
            Assert.That(TryRepair(1), Is.False);
            Assert.That(CurrentHealth, Is.EqualTo(MaxHealth));
        }

        [Test]
        public void Repair_RejectsDestroyedBarricade_AndDoesNotRaiseDestroyedAgain()
        {
            int destroyedCount = 0;
            Action onDestroyed = () => destroyedCount++;
            _barricadeType.GetEvent("Destroyed").AddEventHandler(_barricade, onDestroyed);
            TakeDamage(MaxHealth);
            TakeDamage(1);

            Assert.That(CanRepair, Is.False);
            Assert.That(TryRepair(int.MaxValue), Is.False);
            Assert.That(CurrentHealth, Is.Zero);
            Assert.That(destroyedCount, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Repair_RejectsNonpositiveAmount(int amount)
        {
            TakeDamage(20);

            Assert.That(TryRepair(amount), Is.False);
            Assert.That(CurrentHealth, Is.EqualTo(MaxHealth - 20));
            Assert.That(CanRepair, Is.True);
        }

        [Test]
        public void Reset_RestoresFullHealthAndAllowsRepairAfterDamage()
        {
            TakeDamage(MaxHealth);
            _barricadeType.GetMethod("RestoreFullHealth").Invoke(_barricade, null);

            Assert.That(CurrentHealth, Is.EqualTo(MaxHealth));
            Assert.That(CanRepair, Is.False);
            TakeDamage(10);
            Assert.That(CanRepair, Is.True);
            Assert.That(TryRepair(10), Is.True);
            Assert.That(CurrentHealth, Is.EqualTo(MaxHealth));
        }

        [TestCase(false, 40, false, 60)]
        [TestCase(true, 0, false, 100)]
        [TestCase(true, 100, false, 0)]
        [TestCase(true, 10, true, 100)]
        [TestCase(true, 50, true, 75)]
        public void EmergencyRepairUsesOnlyPowerWithAnEmptyWallet(bool active, int damage,
            bool expectedSuccess, int expectedHealth)
        {
            // Wire the controller without running scene initialization or touching a save file.
            _root.SetActive(false);
            Component combat = _root.AddComponent(Type.GetType("Survive.Waves.FirstWaveCombat, Assembly-CSharp", true));
            Component wave = _root.AddComponent(Type.GetType("Survive.Waves.FirstWaveController, Assembly-CSharp", true));
            Type rules = Type.GetType("Survive.Waves.RunProgression, Assembly-CSharp", true);
            object run = Activator.CreateInstance(rules, 0, 1, false, 25, 60);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            combat.GetType().GetField("_barricade", fields).SetValue(combat, _barricade);
            wave.GetType().GetField("_combat", fields).SetValue(wave, combat);
            wave.GetType().GetField("_progression", fields).SetValue(wave, run);
            if (active)
            {
                rules.GetMethod("TryStartAttempt").Invoke(run, null);
            }

            TakeDamage(damage);
            MethodInfo repair = wave.GetType().GetMethod("TryEmergencyRepair");
            Assert.That(repair.Invoke(wave, null), Is.EqualTo(expectedSuccess));
            Assert.That(CurrentHealth, Is.EqualTo(expectedHealth));
            Assert.That(repair.Invoke(wave, null), Is.False);
            Assert.That(CurrentHealth, Is.EqualTo(expectedHealth));
            Assert.That(rules.GetProperty("CurrentPower").GetValue(run), Is.EqualTo(expectedSuccess ? 5 : 25));
            Assert.That(rules.GetProperty("Balance").GetValue(run), Is.Zero);
        }

        private bool CanRepair => Read<bool>("CanRepair");
        private int CurrentHealth => Read<int>("CurrentHealth");
        private int MaxHealth => Read<int>("MaxHealth");

        private T Read<T>(string propertyName)
        {
            return (T)_barricadeType.GetProperty(propertyName).GetValue(_barricade);
        }

        private void TakeDamage(int amount)
        {
            _barricadeType.GetMethod("TakeDamage").Invoke(_barricade, new object[] { amount });
        }

        private bool TryRepair(int amount)
        {
            return (bool)_barricadeType.GetMethod("TryRepair").Invoke(_barricade, new object[] { amount });
        }
    }
}
