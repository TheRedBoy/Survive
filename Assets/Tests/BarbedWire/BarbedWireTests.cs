using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Tests.BarbedWire
{
    public sealed class BarbedWireTests
    {
        private static readonly Type ProgressionType =
            Type.GetType("Survive.Waves.RunProgression, Assembly-CSharp", true);
        private static readonly Type BarricadeType =
            Type.GetType("Survive.Shelter.BarricadeHealth, Assembly-CSharp", true);

        [Test]
        public void RestoredPurchaseCannotBeChargedAgain()
        {
            object progression = CreateProgression(60, true);

            Assert.That(Read(progression, "HasBarbedWire"), Is.True);
            Assert.That(Invoke(progression, "TryBuyBarbedWire", 60), Is.False);
            Assert.That(Read(progression, "Balance"), Is.EqualTo(60));
        }

        [TestCase("Ready")]
        [TestCase("Defeat")]
        [TestCase("Victory")]
        public void PurchaseChargesExactBalanceOnceBetweenAttempts(string phase)
        {
            object progression = CreateProgression(60);
            if (phase != "Ready")
            {
                Invoke(progression, "TryStartAttempt");
                Invoke(progression, "TryResolveAttempt", true, 0, phase == "Defeat");
            }

            Assert.That(Read(progression, "State").ToString(), Is.EqualTo(phase));
            Assert.That(Invoke(progression, "TryBuyBarbedWire", 60), Is.True);
            Assert.That(Read(progression, "Balance"), Is.Zero);
            Assert.That(Read(progression, "HasBarbedWire"), Is.True);
            Invoke(progression, "TryStartAttempt");
            Assert.That(Read(progression, "HasBarbedWire"), Is.True);
        }

        [TestCase(0, false)]
        [TestCase(-1, false)]
        [TestCase(61, false)]
        [TestCase(60, true)]
        public void IneligiblePurchasePreservesBalanceAndOwnership(int cost, bool active)
        {
            object progression = CreateProgression(60);
            if (active)
            {
                Invoke(progression, "TryStartAttempt");
            }

            Assert.That(Invoke(progression, "TryBuyBarbedWire", cost), Is.False);
            Assert.That(Read(progression, "Balance"), Is.EqualTo(60));
            Assert.That(Read(progression, "HasBarbedWire"), Is.False);
        }

        [Test]
        public void BonusPreservesDamageAndRepairUsesUpgradedCap()
        {
            WithBarricade(barricade =>
            {
                Invoke(barricade, "TakeDamage", 30);
                Invoke(barricade, "SetBarbedWireHealthBonus", 40);
                Invoke(barricade, "SetBarbedWireHealthBonus", 40);

                Assert.That(Read(barricade, "CurrentHealth"), Is.EqualTo(70));
                Assert.That(Read(barricade, "MaxHealth"), Is.EqualTo(140));
                Assert.That(Invoke(barricade, "TryRepair", int.MaxValue), Is.True);
                Assert.That(Read(barricade, "CurrentHealth"), Is.EqualTo(140));
                Assert.That(Invoke(barricade, "TryRepair", 1), Is.False);
            });
        }

        [Test]
        public void DestroyedBarricadeStaysDestroyedUntilRetry()
        {
            WithBarricade(barricade =>
            {
                Invoke(barricade, "TakeDamage", 100);
                Invoke(barricade, "SetBarbedWireHealthBonus", 40);

                Assert.That(Read(barricade, "IsDestroyed"), Is.True);
                Assert.That(Invoke(barricade, "TryRepair", 10), Is.False);

                Invoke(barricade, "RestoreFullHealth");
                Invoke(barricade, "SetBarbedWireHealthBonus", 40);
                Assert.That(Read(barricade, "CurrentHealth"), Is.EqualTo(140));
            });
        }

        [Test]
        public void BonusBoundsKeepMaximumAndCurrentHealthValid()
        {
            WithBarricade(barricade =>
            {
                Invoke(barricade, "SetBarbedWireHealthBonus", int.MaxValue);
                Assert.That(Read(barricade, "MaxHealth"), Is.EqualTo(int.MaxValue));
                Invoke(barricade, "RestoreFullHealth");

                Invoke(barricade, "SetBarbedWireHealthBonus", -1);
                Assert.That(Read(barricade, "MaxHealth"), Is.EqualTo(100));
                Assert.That(Read(barricade, "CurrentHealth"), Is.EqualTo(100));
            });
        }

        private static object CreateProgression(int balance, bool hasBarbedWire = false)
        {
            return Activator.CreateInstance(ProgressionType, balance, 1, false, 0, 60, hasBarbedWire);
        }

        private static void WithBarricade(Action<Component> check)
        {
            var root = new GameObject("Barbed Wire test");
            try
            {
                check(root.AddComponent(BarricadeType));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static object Read(object target, string property)
        {
            return target.GetType().GetProperty(property).GetValue(target);
        }

        private static object Invoke(object target, string method, params object[] arguments)
        {
            return target.GetType().GetMethod(method).Invoke(target, arguments);
        }
    }
}
