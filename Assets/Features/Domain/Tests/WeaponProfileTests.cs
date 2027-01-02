using System;
using NUnit.Framework;

namespace Survive.Domain.Tests
{
    public sealed class WeaponProfileTests
    {
        private static WeaponProfile Timed(string id, int damage = 3, int duration = 2, bool enabled = true) =>
            new WeaponProfile(id, "rifle", 10, 1, 0, 1, 5, 1, 5, 6, 1, 0,
                enabled: enabled, damagePerSecond: damage, durationSeconds: duration);

        [Test]
        public void DisabledProfileStaysDisabledAcrossOverridesAndCannotFire()
        {
            var profile = Timed("test", enabled: false).WithDamage(7).WithFireInterval(2).WithMaxRange(9);
            Assert.IsFalse(profile.Enabled);
            Assert.AreEqual(3, profile.DamagePerSecond);
            Assert.AreEqual(2, profile.DurationSeconds);
            var attack = new WeaponAttack(profile);
            Assert.IsFalse(attack.Tick(1, 0, damage => throw new AssertionException("Unexpected hit")));
            Assert.AreEqual(5, attack.AmmoRemaining);
            var effects = new WeaponDamageOverTime();
            effects.Apply(profile);
            Assert.AreEqual(0, effects.Tick(2));
        }

        [Test]
        public void RepeatedHitsRefreshDurationWithoutStackingOrDelayingTicks()
        {
            var effects = new WeaponDamageOverTime();
            effects.Apply(Timed("A"));
            Assert.AreEqual(3, effects.Tick(1.75));
            effects.Apply(Timed("A"));
            Assert.AreEqual(0, effects.Tick(.2));
            Assert.AreEqual(3, effects.Tick(.05));
            Assert.AreEqual(3, effects.Tick(4));
            Assert.AreEqual(0, effects.Tick(1));
        }

        [Test]
        public void DifferentWeaponsTickIndependentlyAndCatchUpOnlyThroughExpiry()
        {
            var effects = new WeaponDamageOverTime();
            effects.Apply(Timed("A"));
            Assert.AreEqual(0, effects.Tick(.5));
            effects.Apply(Timed("B", 5, 3));
            Assert.AreEqual(3, effects.Tick(.5));
            Assert.AreEqual(18, effects.Tick(10));
            Assert.AreEqual(0, effects.Tick(10));
        }

        [Test]
        public void TimedDamageIsOptionalAndRejectsNegativeValues()
        {
            var effects = new WeaponDamageOverTime();
            effects.Apply(CreateAk());
            effects.Apply(Timed("A", 0));
            effects.Apply(Timed("B", duration: 0));
            Assert.AreEqual(0, effects.Tick(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => Timed("A", -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Timed("B", duration: -1));
        }

        private static WeaponProfile CreateAk() => new WeaponProfile(
            "ak-service", "rifle", 10, 3, 0.083f, 1.4f, 30, 1.8f, 6.75f, 6.75f, 1.0f, 0f, 48f, 1.25f);

        private static WeaponProfile CreateShotgun() => new WeaponProfile(
            "pump-classic", "shotgun", 36, 1, 0f, 1.2f, 6, 2.4f, 4.4f, 6.35f, 0.3f, 0.45f, 48f, 1.3f);

        [Test]
        public void BurstCadenceFiresThreeRoundsAtIntraBurstIntervalThenWaitsPostBurstCooldown()
        {
            var attack = new WeaponAttack(CreateAk());
            int hp = 100;
            int shots = 0;

            Assert.IsTrue(attack.Tick(0, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.AreEqual(1, shots);
            Assert.AreEqual(90, hp);

            Assert.IsFalse(attack.Tick(0.05, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.IsTrue(attack.Tick(0.04, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.AreEqual(2, shots);

            Assert.IsTrue(attack.Tick(0.083, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.AreEqual(3, shots);
            Assert.AreEqual(70, hp);

            // Next burst waits the full post-burst interval (1.4s), not intra-burst spacing.
            Assert.IsFalse(attack.Tick(1.0, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.IsTrue(attack.Tick(0.4, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.AreEqual(4, shots);
        }

        [Test]
        public void OneTapFinisherCancelsRemainingBurstRounds()
        {
            var attack = new WeaponAttack(CreateAk());
            int hp = 10;
            int shots = 0;

            Assert.IsTrue(attack.Tick(0, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.AreEqual(1, shots);
            Assert.AreEqual(0, attack.BurstRemaining);
            Assert.AreEqual(29, attack.AmmoRemaining);

            // Proportional early-burst recovery: 1 of 3 rounds fired => 1.4 / 3 ≈ 0.467s cooldown.
            Assert.IsFalse(attack.Tick(0.083, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.IsFalse(attack.Tick(0.35, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.IsTrue(attack.Tick(0.05, 3f, dmg => { shots++; hp -= dmg; return hp; }));
            Assert.AreEqual(2, shots);
        }

        [Test]
        public void LinearFalloffMatchesCloseFloor4AndMaxEdgeAndNeverDealsZero()
        {
            WeaponProfile shotgun = CreateShotgun();
            Assert.AreEqual(1f, shotgun.DamageMultiplier(2.5f), 0.0001f);
            Assert.AreEqual(36, shotgun.EffectiveDamage(4.4f));
            Assert.AreEqual(18, shotgun.EffectiveDamage(5.82f));
            Assert.AreEqual(0.3f, shotgun.DamageMultiplier(6.35f), 0.0001f);
            Assert.AreEqual(11, shotgun.EffectiveDamage(6.35f));
            Assert.AreEqual(11, shotgun.EffectiveDamage(9.0f));

            var tiny = new WeaponProfile("tiny", "pistol", 1, 1, 0f, 1f, 0, 0f, 2f, 6.35f, 0.25f, 0f);
            Assert.AreEqual(1, tiny.EffectiveDamage(6.35f));
        }

        [Test]
        public void ShotgunDominatesCloseWhileRifleHoldsSuperiorFarDps()
        {
            WeaponProfile shotgun = CreateShotgun();
            WeaponProfile ak = CreateAk();

            Assert.Greater(shotgun.RawDps, ak.RawDps);
            Assert.Greater(shotgun.SustainedDps(), ak.SustainedDps());

            float shotgunEdgeSustained = shotgun.SustainedDps() * shotgun.DamageMultiplier(6.35f);
            float akEdgeSustained = ak.SustainedDps() * ak.DamageMultiplier(6.35f);
            Assert.Greater(akEdgeSustained, shotgunEdgeSustained);
            Assert.Greater(ak.MaxRange, shotgun.MaxRange);
        }

        [Test]
        public void MagazineReloadUsesMultiplierAndZeroMagazineNeverReloads()
        {
            var attack = new WeaponAttack(CreateShotgun());
            int shots = 0;

            for (int i = 0; i < 6; i++)
            {
                double elapsed = i == 0 ? 0 : 1.2;
                Assert.IsTrue(attack.Tick(elapsed, 3f, _ => { shots++; return 50; }, reloadMultiplier: 0.75));
            }

            Assert.AreEqual(6, shots);
            Assert.IsTrue(attack.IsReloading);
            // Base reload 2.4s * 0.75 = 1.8s (Home-Turf Grit).
            Assert.IsFalse(attack.Tick(1.75, 3f, _ => { shots++; return 50; }));
            Assert.IsTrue(attack.Tick(0.05, 3f, _ => { shots++; return 50; }));
            Assert.IsFalse(attack.IsReloading);
            Assert.AreEqual(5, attack.AmmoRemaining);

            var continuous = new WeaponAttack(WeaponProfile.Continuous("cont", 10, 0.5f, 6.35f));
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(continuous.Tick(i == 0 ? 0 : 0.5, 3f, _ => 50));
                Assert.IsFalse(continuous.IsReloading);
            }
        }

        [Test]
        public void SwapAppliesEachDefendersOwnTransitSecondsPerFloor()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TacticalDefender("too-fast", CreateAk(), 1.14f));

            var arash = new TacticalDefender("starter", CreateAk(), 1.45f);
            var rahman = new TacticalDefender("defender-02", CreateShotgun(), 2.0f);

            Assert.IsTrue(TacticalDefender.TryMove(ref arash, ref rahman, 2, true));
            // References swapped: 'arash' variable now holds Rahman and 'rahman' variable holds Arash.
            Assert.AreEqual("defender-02", arash.Id);
            Assert.AreEqual("starter", rahman.Id);
            Assert.AreEqual(4.0f, arash.TransitDuration, 0.0001f);
            Assert.AreEqual(2.9f, rahman.TransitDuration, 0.0001f);
        }
    }
}
