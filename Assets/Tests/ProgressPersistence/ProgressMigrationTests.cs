using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Shelter;

namespace Survive.Persistence.Tests
{
    public sealed class ProgressMigrationTests
    {
        private string _directory;
        private ProgressStore _store;

        [SetUp]
        public void SetUp()
        {
            _directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            _store = new ProgressStore(_directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_directory, true);

        [Test]
        public void MinimalSaveGetsOnlyStartingGrants()
        {
            var snapshot = Load("[]");
            Assert.That(snapshot.ShelterId, Is.EqualTo("kaj-relief-base"));
            Assert.That(new CampaignValidator(ShelterRules.Kaj()).HasProgress(snapshot), Is.False);
            Assert.That(snapshot.HeroIds, Is.EquivalentTo(new[] { "starter", "mina" }));
            Assert.That(snapshot.BlueprintIds, Is.EquivalentTo(new[] { "command", "workshop", "armory" }));
            var command = snapshot.Slots.Single(s => s.Cleared);
            Assert.That(command.Id, Is.EqualTo("front-1"));
            Assert.That(command.Blueprint, Is.EqualTo("command"));
            Assert.That(command.Specialist, Is.EqualTo("mina"));
            Assert.That(command.Defender, Is.EqualTo("starter"));
        }

        [Test]
        public void LegacyRoomMapping_DoesNotDependOnStringLength()
        {
            var snapshot = new ProgressSnapshot(0, 1, "other", new[]
                {
                    new SlotSnapshot("x", true),
                    new SlotSnapshot("front-21", true),
                    new SlotSnapshot("front-3", true)
                }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), new[] { "floor-21" });
            Assert.That(snapshot.ClearedRoomIds, Is.EqualTo(new[] { "floor-3", "floor-21" }));
        }

        [Test]
        public void AllKnownFloorsMapAndUnknownIdsSurviveV2Save()
        {
            var snapshot = Load("[\"floor-4\",\"annex\",\"floor-3\",\"floor-2\"]");
            Assert.That(snapshot.Slots.Where(s => s.Cleared).Select(s => s.Id),
                Is.EquivalentTo(new[] { "front-1", "front-2", "front-3", "front-4" }));
            _store.Save(snapshot);
            Assert.That(_store.Load(out var reopened), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(reopened.UnknownRoomIds, Is.EqualTo(new[] { "annex" }));
        }

        [Test]
        public void PurchaseFlagsRespectLegacyPrerequisites([Values] bool cleared, [Values] bool wire,
            [Values] bool hired, [Values] bool assigned)
        {
            var snapshot = Load(cleared ? "[\"floor-2\"]" : "[]",
                $",\"_hasBarbedWire\":{Flag(wire)},\"_hasHiredFloor2Defender\":{Flag(hired)}," +
                $"\"_isFloor2DefenderAssigned\":{Flag(assigned)}");
            Assert.That(snapshot.UpgradeIds.Contains("barbed-wire-01"), Is.EqualTo(wire));
            Assert.That(snapshot.HeroIds.Contains("defender-02"), Is.EqualTo(cleared && hired));
            Assert.That(snapshot.Slots.Single(s => s.Id == "front-2").Defender,
                Is.EqualTo(cleared && hired && assigned ? "defender-02" : null));
        }

        private static string Flag(bool value) => value ? "true" : "false";

        private ProgressSnapshot Load(string rooms, string flags = "")
        {
            var json = "{\"_version\":1,\"_walletBalance\":0,\"_currentWave\":1,\"_clearedRoomIds\":" + rooms + flags + "}";
            File.WriteAllText(_store.SavePath, json);
            Assert.That(_store.Load(out var snapshot), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(File.ReadAllText(_store.SavePath), Is.EqualTo(json));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(1));
            return snapshot;
        }
    }
}
