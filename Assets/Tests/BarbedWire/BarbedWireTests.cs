using System;
using NUnit.Framework;
using Survive.Shelter;
using Survive.Waves;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Tests.BarbedWire
{
    public sealed class BarbedWireTests
    {
        [Test]
        public void RestoredPurchaseCannotBeChargedAgain()
        {
            var progression = CreateProgression(60, true);

            Assert.That(progression.HasBarbedWire, Is.True);
            Assert.That(progression.TryBuyBarbedWire(60), Is.False);
            Assert.That(progression.Balance, Is.EqualTo(60));
        }

        [TestCase(WaveState.Ready)]
        [TestCase(WaveState.Defeat)]
        [TestCase(WaveState.Victory)]
        public void PurchaseChargesExactBalanceOnceBetweenAttempts(WaveState phase)
        {
            var progression = CreateProgression(60);
            if (phase != WaveState.Ready)
            {
                progression.TryStartAttempt();
                progression.TryResolveAttempt(true, 0, phase == WaveState.Defeat);
            }

            Assert.That(progression.State, Is.EqualTo(phase));
            Assert.That(progression.TryBuyBarbedWire(60), Is.True);
            Assert.That(progression.Balance, Is.Zero);
            Assert.That(progression.HasBarbedWire, Is.True);
            progression.TryStartAttempt();
            Assert.That(progression.HasBarbedWire, Is.True);
        }

        [TestCase(0, false)]
        [TestCase(-1, false)]
        [TestCase(61, false)]
        [TestCase(60, true)]
        public void IneligiblePurchasePreservesBalanceAndOwnership(int cost, bool active)
        {
            var progression = CreateProgression(60);
            if (active)
            {
                progression.TryStartAttempt();
            }

            Assert.That(progression.TryBuyBarbedWire(cost), Is.False);
            Assert.That(progression.Balance, Is.EqualTo(60));
            Assert.That(progression.HasBarbedWire, Is.False);
        }

        [Test]
        public void BonusPreservesDamageAndRepairUsesUpgradedCap()
        {
            WithBarricade(barricade =>
            {
                barricade.TakeDamage(30);
                barricade.SetBarbedWireHealthBonus(40);
                barricade.SetBarbedWireHealthBonus(40);

                Assert.That(barricade.CurrentHealth, Is.EqualTo(70));
                Assert.That(barricade.MaxHealth, Is.EqualTo(140));
                Assert.That(barricade.TryRepair(int.MaxValue), Is.True);
                Assert.That(barricade.CurrentHealth, Is.EqualTo(140));
                Assert.That(barricade.TryRepair(1), Is.False);
            });
        }

        [Test]
        public void DestroyedBarricadeStaysDestroyedUntilRetry()
        {
            WithBarricade(barricade =>
            {
                barricade.TakeDamage(100);
                barricade.SetBarbedWireHealthBonus(40);

                Assert.That(barricade.IsDestroyed, Is.True);
                Assert.That(barricade.TryRepair(10), Is.False);

                barricade.RestoreFullHealth();
                barricade.SetBarbedWireHealthBonus(40);
                Assert.That(barricade.CurrentHealth, Is.EqualTo(140));
            });
        }

        [Test]
        public void BonusBoundsKeepMaximumAndCurrentHealthValid()
        {
            WithBarricade(barricade =>
            {
                barricade.SetBarbedWireHealthBonus(int.MaxValue);
                Assert.That(barricade.MaxHealth, Is.EqualTo(int.MaxValue));
                barricade.RestoreFullHealth();

                barricade.SetBarbedWireHealthBonus(-1);
                Assert.That(barricade.MaxHealth, Is.EqualTo(100));
                Assert.That(barricade.CurrentHealth, Is.EqualTo(100));
            });
        }

        private static Waves.RunProgression CreateProgression(int balance, bool hasBarbedWire = false)
        {
            return new Waves.RunProgression(balance, 1, false, 0, 60, hasBarbedWire);
        }

        private static void WithBarricade(Action<BarricadeHealth> check)
        {
            var root = new GameObject("Barbed Wire test");
            try
            {
                check(root.AddComponent<BarricadeHealth>());
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
