using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Shelter;
using Survive.Waves;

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

        private static ShelterRules ExpandedRules()
        {
            var kaj = ShelterRules.Kaj();
            return new ShelterRules(kaj.Id, kaj.Slots.ToArray(),
                kaj.Blueprints.Append(new BlueprintRules("clinic", 30, 10))
                    .Append(new BlueprintRules("vault", 35, 15, unlockedByDefault: false)).ToArray(),
                kaj.Heroes.ToArray(), kaj.UpgradeIds.ToArray());
        }

        [Test]
        public void ReturningCampaign_CanBuildNewDefaultAndSaveWithoutRewritingOnLoad()
        {
            var expanded = ExpandedRules();
            var validator = new CampaignValidator(expanded);
            var store = new ProgressStore(_directory, validator.IsValid);
            _store.Save(Campaign());
            byte[] original = File.ReadAllBytes(store.SavePath);
            Assert.That(store.Load(out var previous), Is.EqualTo(ProgressLoadStatus.Loaded));
            var run = new RunProgression(previous, expanded, 0, new GeneratorPower());
            Assert.That(run.TryBuild("front-3", "clinic"), Is.True);
            Assert.That(previous.BlueprintIds, Does.Not.Contain("clinic"));
            Assert.That(File.ReadAllBytes(store.SavePath), Is.EqualTo(original));
            var updated = run.CreateSnapshot();
            Assert.Throws<ArgumentException>(() => _store.Save(updated));
            store.Save(updated);
            Assert.That(store.Load(out var reopened), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(reopened.Version, Is.EqualTo(2));
            Assert.That(reopened.WalletBalance, Is.EqualTo(69));
            Assert.That(reopened.BlueprintIds, Is.EquivalentTo(previous.BlueprintIds.Append("clinic")));
            var slot = reopened.Slots.Single(s => s.Id == "front-3");
            Assert.That(slot.Blueprint, Is.EqualTo("clinic"));
            Assert.That(reopened.HeroIds, Is.EquivalentTo(previous.HeroIds));
            Assert.That(reopened.UnknownRoomIds, Is.EquivalentTo(previous.UnknownRoomIds));
            Assert.That(validator.HasProgress(reopened), Is.True);
        }

        [Test]
        public void DefaultCatalogGrowth_DoesNotCountAsPlayerProgress()
        {
            var rules = ExpandedRules();
            var validator = new CampaignValidator(rules);
            var previous = ShelterRules.Kaj().CreateStartingSnapshot(0);
            Assert.That(validator.IsValid(previous), Is.True);
            Assert.That(validator.HasProgress(previous), Is.False);
            var restored = new RunProgression(previous, rules, 0, new GeneratorPower()).CreateSnapshot();
            Assert.That(restored.BlueprintIds, Does.Contain("clinic"));
            Assert.That(validator.HasProgress(restored), Is.False);
        }

        [Test]
        public void LockedBlueprint_CannotBeBuiltOrRetrofittedAndCostsNothing()
        {
            var rules = ExpandedRules();
            var start = rules.CreateStartingSnapshot(0);
            Assert.That(start.BlueprintIds, Does.Not.Contain("vault"));
            var run = new RunProgression(Campaign(), rules, 0, new GeneratorPower());
            Assert.That(run.TryBuild("front-3", "vault"), Is.False);
            Assert.That(run.TryRetrofit("front-2", "vault"), Is.False);
            Assert.That(run.Balance, Is.EqualTo(99));
            Assert.That(run.Shelter.GetSlot("front-2").BlueprintId, Is.EqualTo("workshop"));
            Assert.That(run.Shelter.GetSlot("front-3").BlueprintId, Is.Null);
        }

        [Test]
        public void EarnedBlueprintAlone_EnablesContinueAndSurvivesReload()
        {
            var rules = ExpandedRules();
            var validator = new CampaignValidator(rules);
            var run = new RunProgression(rules.CreateStartingSnapshot(0), rules, 0, new GeneratorPower());
            Assert.That(run.IsBlueprintUnlocked("vault"), Is.False);
            Assert.That(run.TryUnlockBlueprint("vault"), Is.True);
            var store = new ProgressStore(_directory, validator.IsValid);
            store.Save(run.CreateSnapshot());
            Assert.That(store.Load(out var reopened), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(validator.HasProgress(reopened), Is.True);
            var restored = new RunProgression(reopened, rules, 0, new GeneratorPower());
            Assert.That(restored.IsBlueprintUnlocked("vault"), Is.True);
            Assert.That(restored.TryUnlockBlueprint("vault"), Is.False);
        }

        [Test]
        public void Unlock_RejectsUnknownAndRepeatedGrantsAndLeavesOtherCampaignsAlone()
        {
            var rules = ExpandedRules();
            var start = rules.CreateStartingSnapshot(95);
            var campaign = new CampaignProgress(start, rules);
            Assert.That(campaign.Blueprints.TryUnlock("unknown"), Is.False);
            Assert.That(campaign.Blueprints.TryUnlock("clinic"), Is.False);
            Assert.That(campaign.Blueprints.TryUnlock("vault"), Is.True);
            Assert.That(campaign.Blueprints.TryUnlock("vault"), Is.False);
            Assert.That(campaign.Blueprints.Unlocked, Is.EquivalentTo(start.BlueprintIds.Append("vault")));
            Assert.That(new CampaignProgress(start, rules).Blueprints.IsUnlocked("vault"), Is.False);
            var operations = new ShelterOperations(campaign);
            Assert.That(operations.TryClearRoom("front-2", 2), Is.True);
            Assert.That(operations.TryBuild("front-2", "vault"), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NewGame_RequiresConfirmationThenReplacesOnlyTheSlot(bool legacy)
        {
            var rules = ShelterRules.Kaj();
            var validator = new CampaignValidator(rules);
            var starting = rules.CreateStartingSnapshot(0);
            if (legacy)
                File.WriteAllText(_store.SavePath, "{\"_version\":1,\"_walletBalance\":8,\"_currentWave\":2,\"_clearedRoomIds\":[]}");
            else
                _store.Save(Campaign());

            var original = File.ReadAllBytes(_store.SavePath);
            Assert.That(_store.TryStartNewGame(starting, validator.IsValid, validator.HasProgress, false), Is.False);
            Assert.That(File.ReadAllBytes(_store.SavePath), Is.EqualTo(original));
            Assert.That(_store.TryStartNewGame(starting, validator.IsValid, validator.HasProgress, true), Is.True);
            Assert.That(Directory.GetFiles(_directory), Is.EquivalentTo(new[] { _store.SavePath }));
            Assert.That(_store.Load(out var reset), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(validator.HasProgress(reset), Is.False);
        }

        [Test]
        public void NewGame_SkipsConfirmationForMissingAndUnplayedSlots()
        {
            var rules = ExpandedRules();
            var validator = new CampaignValidator(rules);
            var starting = rules.CreateStartingSnapshot(0);
            var store = new ProgressStore(_directory);
            Assert.That(store.TryStartNewGame(starting, validator.IsValid, validator.HasProgress, false), Is.True);
            Assert.That(Directory.GetFiles(_directory), Is.Empty);
            _store.Save(ShelterRules.Kaj().CreateStartingSnapshot(0));
            Assert.That(store.TryStartNewGame(starting, validator.IsValid, validator.HasProgress, false), Is.True);
            Assert.That(store.Load(out var reset), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(reset.BlueprintIds, Is.EquivalentTo(starting.BlueprintIds));
        }

        [TestCase("{")]
        [TestCase("{\"_version\":999}")]
        [TestCase(null)]
        public void NewGame_ProtectsUnreadableOrIncompatibleProgressEvenWhenConfirmed(string json)
        {
            var rules = ShelterRules.Kaj();
            var validator = new CampaignValidator(rules);
            var store = new ProgressStore(_directory);
            if (json == null)
                store.Save(ExpandedRules().CreateStartingSnapshot(0));
            else
                File.WriteAllText(store.SavePath, json);
            var original = File.ReadAllBytes(store.SavePath);
            Assert.Throws<InvalidOperationException>(() => store.TryStartNewGame(
                rules.CreateStartingSnapshot(0), validator.IsValid, validator.HasProgress, true));
            Assert.That(File.ReadAllBytes(store.SavePath), Is.EqualTo(original));
        }

        [Test]
        public void NewGame_InvalidStartingLayoutLeavesProgressIntact()
        {
            var validator = new CampaignValidator(ShelterRules.Kaj());
            _store.Save(Campaign());
            var original = File.ReadAllBytes(_store.SavePath);
            Assert.Throws<InvalidOperationException>(() => _store.TryStartNewGame(
                ExpandedRules().CreateStartingSnapshot(0), validator.IsValid, validator.HasProgress, true));
            Assert.That(File.ReadAllBytes(_store.SavePath), Is.EqualTo(original));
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
