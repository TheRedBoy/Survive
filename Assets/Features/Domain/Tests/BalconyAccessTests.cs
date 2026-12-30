using NUnit.Framework;
using Survive.Waves;

namespace Survive.Shelter.Tests
{
    public sealed class BalconyAccessTests
    {
        private static ShelterRules Layout(int floorNumber) => new ShelterRules("test",
            new[]
            {
                new SlotRules("post", true, 0, 1, true, "command", null, "guard", floorNumber: floorNumber),
                new SlotRules("rear", false, 10, 1, false, null, null, null, floorNumber: floorNumber),
                new SlotRules("upper", true, 10, 1, false, null, null, null, floorNumber: 2)
            },
            new[] { new BlueprintRules("command", 0, 0) },
            new[] { new HeroRules("guard", 0) }, System.Array.Empty<string>());

        [Test]
        public void UngroupedRoomsKeepIndependentBalconyAccess()
        {
            var rules = Layout(0);
            var run = new RunProgression(rules.CreateStartingSnapshot(10), rules, 0, new GeneratorPower());

            Assert.IsTrue(run.Shelter.GetSlot("post").CanAssignDefender);
            Assert.IsTrue(run.CanStartWave);
        }

        [Test]
        public void RouteOffersTheEarliestUnlockAndOnlyLastClearanceOpensThePost()
        {
            var rules = new ShelterRules("warehouse", new[]
            {
                new SlotRules("east", true, 1, 2, false, null, null, null, floorNumber: 7),
                new SlotRules("west", false, 1, 1, false, null, null, null, floorNumber: 7)
            }, System.Array.Empty<BlueprintRules>(), System.Array.Empty<HeroRules>(), System.Array.Empty<string>());
            var run = new RunProgression(rules.CreateStartingSnapshot(2), rules, 0, new GeneratorPower());
            var east = run.Shelter.GetSlot("east");
            var west = run.Shelter.GetSlot("west");
            Assert.AreSame(west, east.BlockingRoom);
            Assert.IsFalse(west.ClearingOpensBalcony);
            Assert.IsTrue(run.TryClearRoom("west"));
            Assert.AreSame(east, east.BlockingRoom);
            Assert.IsTrue(east.ClearingOpensBalcony);
            Assert.IsFalse(east.HasUsableBalcony);
        }

        [Test]
        public void BlockedRearRoomReleasesSavedDefenderUntilFloorIsClearAndGuardReassigned()
        {
            var saved = Layout(0).CreateStartingSnapshot(10);
            var rules = Layout(1);
            var run = new RunProgression(saved, rules, 0, new GeneratorPower());
            var post = run.Shelter.GetSlot("post");

            Assert.IsTrue(post.IsCleared);
            Assert.IsFalse(post.HasUsableBalcony);
            Assert.IsFalse(post.CanAssignDefender);
            Assert.IsTrue(run.Shelter.ReleasedDefenderOnLoad);
            Assert.IsNull(post.DefenderId);
            Assert.IsTrue(run.HasHero("guard"));
            Assert.IsFalse(run.CanStartWave);
            Assert.IsFalse(run.TryAssignDefender("post", "guard"));
            Assert.IsFalse(run.TryPlaceDefender("post", "guard"));
            Assert.IsTrue(run.Shelter.GetSlot("rear").ClearingOpensBalcony);

            Assert.IsTrue(run.TryClearRoom("rear"));
            Assert.IsFalse(run.Shelter.GetSlot("upper").IsCleared);
            Assert.IsFalse(run.Shelter.GetSlot("rear").HasUsableBalcony);
            Assert.IsTrue(post.HasUsableBalcony);
            Assert.IsNull(post.DefenderId);
            Assert.IsTrue(run.TryAssignDefender("post", "guard"));

            var loaded = new RunProgression(run.CreateSnapshot(), rules, 0, new GeneratorPower());
            Assert.IsFalse(loaded.Shelter.ReleasedDefenderOnLoad);
            Assert.AreEqual("guard", loaded.Shelter.GetSlot("post").DefenderId);
            Assert.IsTrue(loaded.CanStartWave);
        }
    }
}
