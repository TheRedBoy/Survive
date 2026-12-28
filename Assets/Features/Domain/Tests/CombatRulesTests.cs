using NUnit.Framework;
using Survive.Heroes;

namespace Survive.Domain.Tests
{
    public sealed class CombatRulesTests
    {
        private static EnemyHurtbox Walker(float x, int slot = -1) =>
            new EnemyHurtbox(x - 0.2f, x + 0.2f, 0, 1, slot);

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
