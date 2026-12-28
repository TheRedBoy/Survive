using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;

namespace Survive.Shelter.Tests
{
    public sealed class RoomSlotStateTests
    {
        [Test]
        public void KajAssetResolvesStartingGrantsAndAuthoritativePrices()
        {
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<ShelterDefinition>(
                "Assets/Features/Shelter/Kaj/KajStreetReliefBase.asset");
            var rules = definition.CreateRules();
            var start = rules.CreateStartingSnapshot(0);
            Assert.That(new CampaignValidator(rules).HasProgress(start), Is.False);
            Assert.That(start.Slots.Single(s => s.Cleared).Defender, Is.EqualTo("starter"));
            Assert.That(rules.Heroes.Single(h => h.Id == "defender-02").HireCost, Is.EqualTo(50));
            Assert.That(rules.Slots.Single(s => s.Id == "front-2").ClearCost, Is.EqualTo(60));
            Assert.That(rules.Slots.All(s => s.HasBalcony), Is.True);
        }

        [Test]
        public void BalconyOpensOnClearAndRemainsUsableAcrossInstallations()
        {
            var run = new RunProgression(120, 2, false, 125);
            var slot = run.Shelter.GetSlot("front-2");
            Assert.That(slot.Status, Is.EqualTo(RoomStatus.Blocked));
            Assert.That(slot.HasUsableBalcony, Is.False);
            Assert.That(run.TryClearRoom("front-2"), Is.True);
            Assert.That(slot.Status, Is.EqualTo(RoomStatus.Empty));
            Assert.That(slot.HasUsableBalcony, Is.True);
            Assert.That(run.TryClearRoom("front-2"), Is.False);
            Assert.That(run.TryAssignDefender("front-2", "starter", reassign: true), Is.True);
            Assert.That(run.TryBuild("front-2", "workshop"), Is.True);
            Assert.That(slot.Status, Is.EqualTo(RoomStatus.Built));
            Assert.That(slot.SpecialistId, Is.Null);
            Assert.That(run.TryRetrofit("front-2", "armory"), Is.True);
            Assert.That(slot.BlueprintId, Is.EqualTo("armory"));
            Assert.That(run.Balance, Is.Zero);
            Assert.That(run.TryDismantle("front-2"), Is.True);
            Assert.That(slot.Status, Is.EqualTo(RoomStatus.Empty));
            Assert.That(slot.DefenderId, Is.EqualTo("starter"));
            Assert.That(slot.HasUsableBalcony, Is.True);
        }

        [Test]
        public void InteriorOnlyRoomNeverAllowsABalconyDefender()
        {
            var kaj = ShelterRules.Kaj();
            var slots = kaj.Slots.ToArray();
            slots[1] = new SlotRules("front-2", false, 60, 2, false, null, null, null);
            var rules = new ShelterRules(kaj.Id, slots, kaj.Blueprints.ToArray(), kaj.Heroes.ToArray(),
                kaj.UpgradeIds.ToArray());
            var saved = new ProgressSnapshot(40, 2, new[] { "floor-2" });
            var run = new RunProgression(saved, rules, 125, new GeneratorPower());
            Assert.That(run.TryBuild("front-2", "workshop"), Is.True);
            Assert.That(run.Shelter.GetSlot("front-2").HasUsableBalcony, Is.False);
            Assert.That(run.TryAssignDefender("front-2", "starter", reassign: true), Is.False);
            Assert.That(run.Shelter.GetSlot("front-1").DefenderId, Is.EqualTo("starter"));
        }

        [Test]
        public void CommandAndMinaStayFixed()
        {
            var run = new RunProgression(100, 2, true, 125);
            Assert.That(run.TryRetrofit("front-1", "armory"), Is.False);
            Assert.That(run.TryDismantle("front-1"), Is.False);
            Assert.That(run.TryAssignDefender("front-2", "mina", reassign: true), Is.False);
            var command = run.Shelter.GetSlot("front-1");
            Assert.That(command.BlueprintId, Is.EqualTo("command"));
            Assert.That(command.SpecialistId, Is.EqualTo("mina"));
            Assert.That(run.Balance, Is.EqualTo(100));
        }
    }
}
