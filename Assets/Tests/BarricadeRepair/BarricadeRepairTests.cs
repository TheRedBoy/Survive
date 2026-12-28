using System;
using System.Reflection;
using NUnit.Framework;
using Survive.Shelter;
using Survive.Waves;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Tests.BarricadeRepair
{
    public sealed class BarricadeRepairTests
    {
        private GameObject _root;
        private BarricadeHealth _barricade;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Barricade repair test");
            _barricade = _root.AddComponent<BarricadeHealth>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Repair_RestoresPartOfMissingHealth()
        {
            _barricade.TakeDamage(40);

            Assert.That(_barricade.CanRepair, Is.True);
            Assert.That(_barricade.TryRepair(15), Is.True);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(_barricade.MaxHealth - 25));
            Assert.That(_barricade.CanRepair, Is.True);
        }

        [Test]
        public void Repair_ClampsEvenWithLargestAmount()
        {
            _barricade.TakeDamage(1);

            Assert.That(_barricade.TryRepair(int.MaxValue), Is.True);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(_barricade.MaxHealth));
            Assert.That(_barricade.CanRepair, Is.False);
        }

        [Test]
        public void Repair_RejectsFullHealth()
        {
            Assert.That(_barricade.CanRepair, Is.False);
            Assert.That(_barricade.TryRepair(1), Is.False);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(_barricade.MaxHealth));
        }

        [Test]
        public void Repair_RejectsDestroyedBarricade_AndDoesNotRaiseDestroyedAgain()
        {
            int destroyedCount = 0;
            Action onDestroyed = () => destroyedCount++;
            _barricade.Destroyed += onDestroyed;
            _barricade.TakeDamage(_barricade.MaxHealth);
            _barricade.TakeDamage(1);

            Assert.That(_barricade.CanRepair, Is.False);
            Assert.That(_barricade.TryRepair(int.MaxValue), Is.False);
            Assert.That(_barricade.CurrentHealth, Is.Zero);
            Assert.That(destroyedCount, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Repair_RejectsNonpositiveAmount(int amount)
        {
            _barricade.TakeDamage(20);

            Assert.That(_barricade.TryRepair(amount), Is.False);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(_barricade.MaxHealth - 20));
            Assert.That(_barricade.CanRepair, Is.True);
        }

        [Test]
        public void Reset_RestoresFullHealthAndAllowsRepairAfterDamage()
        {
            _barricade.TakeDamage(_barricade.MaxHealth);
            _barricade.RestoreFullHealth();

            Assert.That(_barricade.CurrentHealth, Is.EqualTo(_barricade.MaxHealth));
            Assert.That(_barricade.CanRepair, Is.False);
            _barricade.TakeDamage(10);
            Assert.That(_barricade.CanRepair, Is.True);
            Assert.That(_barricade.TryRepair(10), Is.True);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(_barricade.MaxHealth));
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
            var combat = _root.AddComponent<FirstWaveCombat>();
            var wave = _root.AddComponent<FirstWaveController>();
            var run = new Waves.RunProgression(0, 1, false, 25, 60);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            combat.GetType().GetField("_barricade", fields).SetValue(combat, _barricade);
            wave.GetType().GetField("_combat", fields).SetValue(wave, combat);
            wave.GetType().GetField("_progression", fields).SetValue(wave, run);
            if (active)
            {
                Assert.IsTrue(run.TryStartAttempt());
            }

            _barricade.TakeDamage(damage);
            Assert.That(wave.TryEmergencyRepair(), Is.EqualTo(expectedSuccess));
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(expectedHealth));
            Assert.That(wave.TryEmergencyRepair(), Is.False);
            Assert.That(_barricade.CurrentHealth, Is.EqualTo(expectedHealth));
            Assert.That(run.CurrentPower, Is.EqualTo(expectedSuccess ? 5 : 25));
            Assert.That(run.Balance, Is.Zero);
        }
    }
}
