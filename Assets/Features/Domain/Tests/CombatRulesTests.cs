using NUnit.Framework;
using Survive.Heroes;
using Survive.Waves;
using System.Linq;

namespace Survive.Domain.Tests
{
    public sealed class CombatRulesTests
    {
        private static EnemyHurtbox Walker(float x, int slot = -1) =>
            new EnemyHurtbox(x - 0.2f, x + 0.2f, 0, 1, slot);

        [TestCase(0, .96f, 4.8f)]
        [TestCase(1, .56f, 2.8f)]
        [TestCase(2, .5f, 2.5f)]
        public void ImpactIsFirstContactOnSlopingSegment(int obstruction, float t, float x)
        {
            ShieldSegment? shield = obstruction == 2 ? new ShieldSegment(2.5f, 0, 1, .5f) : (ShieldSegment?)null;
            var boxes = new[] { Walker(5), new EnemyHurtbox(2.8f, 3.2f, 0, 1, shield: shield) };
            if (obstruction == 0) boxes[1] = Walker(7);
            var hit = ShotResolver.Resolve(0, 1.1f, 0, boxes);
            Assert.AreEqual(obstruction == 0 ? 0 : 1, hit.HitReceiver);
            Assert.AreEqual(obstruction == 2, hit.HitShield);
            Assert.AreEqual(t, hit.ImpactT, .00001f);
            Assert.AreEqual(x, hit.ImpactX, .00001f);
            Assert.AreEqual(1.1f + (.81f - 1.1f) * t, hit.ImpactY, .00001f);
        }

        [Test]
        public void MovingPreservesBlockedLockAndCooldownUntilTheTargetDiesOrLeavesRange()
        {
            var from = new TacticalDefender("starter", 1, 10);
            TacticalDefender to = null;
            var target = new EnemyHurtbox(4.8f, 5.2f, 0, 1, enemyId: 7);
            var boxes = new[] { Walker(3), target };
            Assert.IsTrue(from.TryLock(0, .81f, 6, target));
            int damage = 0;
            from.Attack.Tick(0, amount => damage += amount);
            Assert.IsFalse(TacticalDefender.TryMove(ref from, ref to, 2, false));
            Assert.IsTrue(TacticalDefender.TryMove(ref from, ref to, -2, true));
            Assert.IsNull(from);
            Assert.AreEqual(3, to.TransitRemaining);
            to.AdvanceTransit(2.75f);
            Assert.AreEqual(-1, to.Select(0, .81f, 6, boxes));
            Assert.IsFalse(TacticalDefender.TryMove(ref to, ref from, 2, true));
            to.AdvanceTransit(.25f);
            int index = to.Select(0, .81f, 6, boxes);
            Assert.AreEqual(1, index);
            Assert.AreEqual(0, ShotResolver.Resolve(0, .81f, index, boxes).HitReceiver);
            to.Attack.Tick(.5, amount => damage += amount);
            Assert.AreEqual(10, damage);
            Assert.AreEqual(0, to.Select(0, .81f, 6, new[] { target }));
            Assert.AreEqual(7, to.ManualTargetId);
            Assert.AreEqual(0, to.Select(0, .81f, 4, boxes));
            Assert.IsNull(to.ManualTargetId);
            Assert.IsTrue(to.TryLock(0, .81f, 6, target));
            Assert.AreEqual(0, to.Select(0, .81f, 6, new[] { Walker(3) }));
            Assert.IsNull(to.ManualTargetId);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SwapMovesBothDefendersWithoutChangingCampaign(bool defeat)
        {
            var run = new RunProgression(0, 2, true, 125, 60, false, true, true);
            Assert.IsTrue(run.TryStartAttempt());
            int power = run.CurrentPower;
            var first = new TacticalDefender(run.Shelter.GetSlot("front-1").DefenderId, 1, 10);
            var second = new TacticalDefender(run.Shelter.GetSlot("front-2").DefenderId, 1, 10);
            Assert.IsTrue(TacticalDefender.TryMove(ref first, ref second, 1, true));
            Assert.AreEqual("defender-02", first.Id);
            Assert.AreEqual("starter", second.Id);
            Assert.AreEqual(1.5f, first.TransitRemaining);
            Assert.AreEqual(1.5f, second.TransitRemaining);
            Assert.AreEqual(power, run.CurrentPower);
            Assert.IsTrue(run.TryResolveAttempt(true, defeat ? 1 : 0, defeat));
            var saved = run.CreateSnapshot();
            Assert.AreEqual("starter", saved.Slots.Single(s => s.Id == "front-1").Defender);
            Assert.AreEqual("defender-02", saved.Slots.Single(s => s.Id == "front-2").Defender);
        }

        [TestCase(0.81f, 1)]
        [TestCase(3.91f, 0)]
        [TestCase(5.46f, 0)]
        public void OnlyTheFirstBodyAlongTheShotReceivesDamage(float height, int receiver)
        {
            var bodies = new[] { Walker(6), Walker(3, 0), Walker(4) };
            ShotHit shot = ShotResolver.Resolve(0, height, 0, bodies);
            Assert.AreEqual(receiver, shot.HitReceiver);
            Assert.IsFalse(shot.HitShield);
        }

        [Test]
        public void FrontRowOccupantsShareDepthOnlyWhenAimingAtTheFrontRow()
        {
            var bodies = new[] { Walker(3, 0), Walker(3.25f, 1), Walker(3.5f, 2), Walker(5) };
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(i, ShotResolver.Resolve(0, 0.81f, i, bodies).HitReceiver);
            Assert.AreEqual(0, ShotResolver.Resolve(0, 0.81f, 3, bodies).HitReceiver);
        }

        [Test]
        public void ShieldProtectsOnlyItsFrontalSpan()
        {
            var shield = new ShieldSegment(2.6f, 0, 0.95f, 0.6f);
            var bodies = new[] { Walker(5), new EnemyHurtbox(2.8f, 3.2f, 0, 1, 0, shield) };
            ShotHit hit = ShotResolver.Resolve(0, 0.81f, 0, bodies);
            Assert.AreEqual(1, hit.HitReceiver);
            Assert.IsTrue(hit.HitShield);
            Assert.AreEqual(0.6f, bodies[hit.HitReceiver].Shield.DamageReduction);
            Assert.IsFalse(ShotResolver.Resolve(0, 4, 1, bodies).HitShield);
            Assert.IsFalse(ShotResolver.Resolve(4, 0.81f, 1, bodies).HitShield);
        }

        [Test]
        public void VisibleAttackersTakePriorityThenDistanceThenSpawnOrder()
        {
            var bodies = new[] { Walker(6), Walker(3.3f, 0), Walker(3, 1), Walker(3, 2) };
            Assert.AreEqual(2, TargetingRules.Select(0, 0.81f, 8, bodies));
            Assert.AreEqual(-1, TargetingRules.Select(0, 0.81f, 2, bodies));

            var blocked = new[] { Walker(3.3f, 0), Walker(2.9f) };
            Assert.AreEqual(1, TargetingRules.Select(0, 0.81f, 8, blocked));
            Assert.AreEqual(0, TargetingRules.Select(0, 5.46f, 8, blocked));
        }

        [TestCase(0, 1f)]
        [TestCase(1, 1f)]
        [TestCase(2, 1f)]
        [TestCase(3, 1.25f)]
        public void AllPostsCanShootAtTheBarricadeWithSoftSteepPenalty(int level, float expectedInterval)
        {
            float y = 0.81f + level * 1.55f;
            var bodies = new[] { Walker(3.1f, 0) };
            Assert.AreEqual(0, TargetingRules.Select(0, y, 6, bodies));
            Assert.AreEqual(0, ShotResolver.Resolve(0, y, 0, bodies).HitReceiver);
            float interval = TargetingRules.IntervalMultiplier(0, y, bodies[0], 48, 1.25f);
            Assert.AreEqual(expectedInterval, interval);

            var attack = new StarterDefenderAttack(1, 10);
            int total = 0;
            attack.Tick(0, damage => total += damage, interval);
            attack.Tick(1, damage => total += damage);
            Assert.AreEqual(level == 3 ? 10 : 20, total);
            attack.Tick(0.25, damage => total += damage);
            Assert.AreEqual(20, total);
        }

        [Test]
        public void QueueFillsFreedSlotsInOrderWithoutShufflingSurvivingAttackers()
        {
            var queue = new BarricadeQueue(3);
            for (int i = 0; i < 6; i++) queue.Add();
            Assert.AreEqual(0, queue.SlotIndex(0));
            Assert.AreEqual(1, queue.SlotIndex(1));
            Assert.AreEqual(2, queue.SlotIndex(2));
            Assert.AreEqual(-1, queue.QueueIndex(2));
            Assert.AreEqual(-1, queue.SlotIndex(3));
            Assert.AreEqual(0, queue.QueueIndex(3));
            Assert.AreEqual(2, queue.QueueIndex(5));
            queue.RemoveAt(1);
            Assert.AreEqual(0, queue.SlotIndex(0));
            Assert.AreEqual(2, queue.SlotIndex(1));
            Assert.AreEqual(1, queue.SlotIndex(2));
            Assert.AreEqual(0, queue.QueueIndex(3));
            queue.RemoveAt(3);
            Assert.AreEqual(0, queue.QueueIndex(3));
            queue.RemoveAt(0);
            Assert.AreEqual(0, queue.SlotIndex(2));
            queue.RemoveAt(1);
            queue.Add();
            Assert.AreEqual(1, queue.SlotIndex(2));
            queue.Clear();
            queue.Add();
            Assert.AreEqual(0, queue.SlotIndex(0));
        }
    }
}
