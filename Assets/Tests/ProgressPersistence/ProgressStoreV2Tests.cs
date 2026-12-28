using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Shelter;

namespace Survive.Persistence.Tests
{
    public sealed class ProgressStoreV2Tests
    {
        private string _directory;
        private ProgressStore _store;

        [SetUp]
        public void SetUp()
        {
            _directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            _store = new ProgressStore(_directory, new CampaignValidator(ShelterRules.Kaj()).IsValid);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_directory, true);

        private static ProgressSnapshot Campaign() => new ProgressSnapshot(99, 3, "kaj-relief-base",
            new[]
            {
                new SlotSnapshot("front-1", true, "command", "mina"),
                new SlotSnapshot("front-2", true, "workshop", "defender-02"),
                new SlotSnapshot("front-3", true, defender: "starter"),
                new SlotSnapshot("front-4", false)
            },
            new[] { "mina", "starter", "defender-02" }, new[] { "command", "workshop", "armory" },
            new[] { "barbed-wire-01" }, new[] { "old-room" });

        [Test]
        public void UnknownCatalogEntry_DoesNotDestroySave()
        {
            _store.Save(Campaign());
            string json = File.ReadAllText(_store.SavePath).Replace("armory", "missing-blueprint");
            File.WriteAllText(_store.SavePath, json);
            byte[] original = File.ReadAllBytes(_store.SavePath);
            Assert.That(new ProgressStore(_directory).Load(out var parsed), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(parsed.BlueprintIds, Does.Contain("missing-blueprint"));
            Assert.That(_store.Load(out var rejected), Is.EqualTo(ProgressLoadStatus.Corrupt));
            Assert.That(rejected, Is.Null);
            Assert.Throws<InvalidOperationException>(() => _store.Save(Campaign()));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(_store.SavePath));
        }

        [Test]
        public void NewBlueprint_RequiresNoPersistenceCodeChange()
        {
            var kaj = ShelterRules.Kaj();
            var expanded = new ShelterRules(kaj.Id, kaj.Slots.ToArray(),
                kaj.Blueprints.Append(new BlueprintRules("clinic", 30, 10)).ToArray(),
                kaj.Heroes.ToArray(), kaj.UpgradeIds.ToArray());
            var validator = new CampaignValidator(expanded);
            var store = new ProgressStore(_directory, validator.IsValid);
            _store.Save(kaj.CreateStartingSnapshot(0));
            Assert.That(store.Load(out var previous), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(validator.HasProgress(previous), Is.False);

            var start = expanded.CreateStartingSnapshot(0);
            var slots = start.Slots.ToArray();
            slots[1] = new SlotSnapshot("front-2", true, "clinic");
            var updated = new ProgressSnapshot(0, 2, start.ShelterId, slots, start.HeroIds,
                start.BlueprintIds, start.UpgradeIds, start.UnknownRoomIds);
            Assert.Throws<ArgumentException>(() => _store.Save(updated));
            store.Save(updated);
            Assert.That(store.Load(out var reopened), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(reopened.Slots.Single(s => s.Id == "front-2").Blueprint, Is.EqualTo("clinic"));
            Assert.That(validator.HasProgress(reopened), Is.True);
        }

        [Test]
        public void FirstWriteBacksUpOriginalBytesAndRoundTripsNewAssignments()
        {
            File.WriteAllText(_store.SavePath, " {\"_version\":1,\"_walletBalance\":8,\"_currentWave\":2,\"_clearedRoomIds\":[]}\n");
            byte[] original = File.ReadAllBytes(_store.SavePath);
            _store.Save(Campaign());
            var backup = Path.Combine(_directory, "progress.v1.bak");
            Assert.That(File.ReadAllBytes(backup), Is.EqualTo(original));
            Assert.That(_store.Load(out var snapshot), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(snapshot.Version, Is.EqualTo(2));
            Assert.That(snapshot.CurrentWave, Is.EqualTo(3));
            Assert.That(snapshot.WalletBalance, Is.EqualTo(99));
            Assert.That(snapshot.Slots.Single(s => s.Blueprint == "workshop").Specialist, Is.EqualTo("defender-02"));
            Assert.That(snapshot.Slots.Single(s => s.Id == "front-3").Defender, Is.EqualTo("starter"));
            Assert.That(snapshot.UnknownRoomIds, Does.Contain("old-room"));
            Assert.That(snapshot.HasBarbedWire, Is.True);
            _store.Save(new ProgressSnapshot(2, 1, Array.Empty<string>()));
            Assert.That(File.ReadAllBytes(backup), Is.EqualTo(original));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(2));
        }

        [TestCase("99", "-1")]
        [TestCase("99", "99.0")]
        [TestCase("99", "99,\"_walletBalance\":99")]
        [TestCase("front-2", "front-3")]
        [TestCase("front-2", "rear-2")]
        [TestCase("kaj-relief-base", "missing")]
        [TestCase("barbed-wire-01", "missing")]
        [TestCase("armory", "workshop")]
        [TestCase("\"starter\",\"defender-02\"", "\"starter\"")]
        [TestCase("\"starter\",\"defender-02\"", "\"starter\",\"starter\"")]
        [TestCase("\"_specialist\":\"defender-02\"", "\"_specialist\":\"starter\"")]
        [TestCase("\"_blueprint\":\"workshop\"", "\"_blueprint\":\"command\"")]
        [TestCase("\"_blueprint\":\"workshop\"", "\"_blueprint\":null")]
        [TestCase("\"_cleared\":true", "\"_cleared\":false")]
        [TestCase("\"_version\":2", "{")]
        public void CorruptCampaignIsReportedAndProtected(string field, string replacement)
        {
            _store.Save(Campaign());
            string original = File.ReadAllText(_store.SavePath);
            string invalid = original.Replace(field, replacement);
            Assert.That(invalid, Is.Not.EqualTo(original));
            File.WriteAllText(_store.SavePath, invalid);
            Assert.That(_store.Load(out var snapshot), Is.EqualTo(ProgressLoadStatus.Corrupt));
            Assert.That(snapshot, Is.Null);
            Assert.Throws<InvalidOperationException>(() => _store.Save(Campaign()));
            Assert.That(File.ReadAllText(_store.SavePath), Is.EqualTo(invalid));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(1));
        }
    }
}
