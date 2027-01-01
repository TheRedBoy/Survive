using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;

namespace Survive.Shelter.Tests
{
    public sealed class BarricadeProgressionTests
    {
        private static ShelterRules Layout(int count = 10)
        {
            var kaj = ShelterRules.Kaj();
            var tiers = Enumerable.Range(1, count).Select(level => new BarricadeTierRules(
                level == 2 ? "barbed-wire-01" : $"barricade-{level:00}",
                (level - 1) * 10, (level - 1) * 25)).ToArray();
            return new ShelterRules(kaj.Id, kaj.Slots.ToArray(), kaj.Blueprints.ToArray(),
                kaj.Heroes.ToArray(), kaj.UpgradeIds.ToArray(), tiers);
        }

        [TestCase(0, 25)]
        [TestCase(100, 0)]
        public void InvalidUpgradeCannotEnterThePurchaseChain(int cost, int bonus)
        {
            var tiers = new[] { new BarricadeTierRules("base", 0, 0), new BarricadeTierRules("wire", cost, bonus) };
            Assert.Throws<System.ArgumentException>(() => new ShelterRules("test", new SlotRules[0],
                new BlueprintRules[0], new HeroRules[0], new string[0], tiers));
        }

        [Test]
        public void TenLevelsPersistAcrossReloadsAndStopUntilAnotherTierIsAdded()
        {
            var rules = Layout();
            var run = new RunProgression(rules.CreateStartingSnapshot(600), rules, 0, new GeneratorPower());
            Assert.AreEqual(1, run.BarricadeLevel);
            Assert.AreEqual(9, rules.UpgradeIds.Count);
            Assert.IsFalse(rules.UpgradeIds.Contains("barricade-01"));
            int balance = 600;
            for (int level = 2; level <= 10; level++)
            {
                Assert.AreSame(rules.BarricadeTiers[level - 1], run.NextBarricadeTier);
                Assert.IsTrue(run.CanUpgradeBarricade);
                Assert.IsTrue(run.TryUpgradeBarricade());
                balance -= (level - 1) * 10;
                var saved = run.CreateSnapshot();
                Assert.AreEqual(level - 1, saved.UpgradeIds.Count);
                run = new RunProgression(saved, rules, 0, new GeneratorPower());
                Assert.AreEqual(balance, run.Balance);
                Assert.AreEqual(level, run.BarricadeLevel);
                Assert.AreEqual((level - 1) * 25, run.CurrentBarricadeTier.HealthBonus);
            }

            Assert.IsNull(run.NextBarricadeTier);
            Assert.IsFalse(run.CanUpgradeBarricade);
            Assert.IsFalse(run.TryUpgradeBarricade());
            Assert.AreEqual(150, run.Balance);
            var extended = new RunProgression(run.CreateSnapshot(), Layout(11), 0, new GeneratorPower());
            Assert.IsTrue(extended.TryUpgradeBarricade());
            Assert.AreEqual(11, extended.BarricadeLevel);
        }

        [Test]
        public void OnlyTheConfiguredPriceWorksAndWireCanBePurchasedOnce()
        {
            var rules = Layout();
            var run = new RunProgression(rules.CreateStartingSnapshot(100), rules, 0, new GeneratorPower());
            Assert.IsFalse(run.TryBuyBarbedWire(1));
            Assert.IsTrue(run.TryBuyBarbedWire(10));
            Assert.IsTrue(run.HasBarbedWire);
            Assert.IsFalse(run.TryBuyBarbedWire(20));
            Assert.AreEqual(90, run.Balance);
            Assert.AreEqual(2, run.BarricadeLevel);
        }

        [Test]
        public void InsufficientFundsAndActiveWaveBlockPurchaseUntilVictory()
        {
            var rules = Layout();
            var run = new RunProgression(rules.CreateStartingSnapshot(9), rules, 0, new GeneratorPower());
            Assert.IsFalse(run.CanUpgradeBarricade);
            Assert.IsFalse(run.TryUpgradeBarricade());
            Assert.IsTrue(run.TryStartAttempt());
            Assert.IsTrue(run.TryCreditKill(1));
            Assert.IsFalse(run.CanUpgradeBarricade);
            Assert.IsFalse(run.TryUpgradeBarricade());
            Assert.AreEqual(10, run.Balance);
            Assert.IsTrue(run.TryResolveAttempt(true, 0, false));
            Assert.IsTrue(run.TryUpgradeBarricade());
            Assert.AreEqual(0, run.Balance);
        }

        [Test]
        public void SavesRequireAllEarlierTiersInAnyOrder()
        {
            var rules = Layout();
            var validator = new CampaignValidator(rules);
            var start = rules.CreateStartingSnapshot(0);
            ProgressSnapshot WithUpgrades(params string[] ids) => new ProgressSnapshot(0, 1, start.ShelterId,
                start.Slots, start.HeroIds, start.BlueprintIds, ids, start.UnknownRoomIds);

            Assert.IsTrue(validator.IsValid(WithUpgrades("barbed-wire-01")));
            Assert.IsTrue(validator.IsValid(WithUpgrades("barricade-03", "barbed-wire-01")));
            Assert.IsFalse(validator.IsValid(WithUpgrades("barricade-03")));
            Assert.IsFalse(validator.IsValid(WithUpgrades("barbed-wire-01", "barricade-04")));
        }
    }
}
