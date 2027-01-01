using NUnit.Framework;
using Survive.Waves;

namespace Survive.Domain.Tests
{
    public sealed class SpawnScheduleTests
    {
        [Test]
        public void DelayedOverlappingGroupsDrainInTimeThenAuthoredOrder()
        {
            var groups = new[]
            {
                new SpawnBatch(2, 2, 0, 30, 2),
                new SpawnBatch(3, 1, 1, 10, 4)
            };
            var schedule = new SpawnSchedule(groups);
            groups[0] = default;
            Assert.That(schedule.Total, Is.EqualTo(5));
            Assert.That(schedule.TryTakeDue(.99, out _), Is.False);
            Assert.That(schedule.TryTakeDue(1, out var first), Is.True);
            Assert.That(first.Health, Is.EqualTo(10));
            Assert.That(schedule.TryTakeDue(1.99, out _), Is.False);
            foreach (int health in new[] { 30, 30, 10, 10 })
            {
                Assert.That(schedule.TryTakeDue(5, out var spawn), Is.True);
                Assert.That(spawn.Health, Is.EqualTo(health));
            }
            Assert.That(schedule.TryTakeDue(9, out _), Is.False);
        }
    }
}
