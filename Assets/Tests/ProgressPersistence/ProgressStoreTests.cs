using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Survive.Persistence.Tests
{
    public sealed class ProgressStoreTests
    {
        private string _directory;
        private ProgressStore _store;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "Survive-progress-" + Guid.NewGuid().ToString("N"));
            _store = new ProgressStore(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, recursive: true);
        }

        [Test]
        public void DefaultStoreUsesUnityPersistentDirectory()
        {
            Assert.That(new ProgressStore().SavePath,
                Is.EqualTo(Path.GetFullPath(Path.Combine(Application.persistentDataPath, ProgressStore.FileName))));
        }

        [Test]
        public void MissingFileReturnsMissingAndNoSnapshot()
        {
            Assert.That(_store.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.Missing));
            Assert.That(snapshot, Is.Null);
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("{ bad }")]
        [TestCase("{}")]
        [TestCase("{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":1,\"_clearedRoomIds\":[]}{}")]
        [TestCase("{\"_version\":1,\"_walletBalance\":\"3\",\"_currentWave\":1,\"_clearedRoomIds\":[]}")]
        [TestCase("{\"_version\":1,\"_currentWave\":1,\"_clearedRoomIds\":[]}")]
        [TestCase("{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":0,\"_clearedRoomIds\":[]}")]
        [TestCase("{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":1}")]
        [TestCase("{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":1,\"_clearedRoomIds\":[\"floor-2\",\"floor-2\"]}")]
        public void InvalidFileReturnsCorruptAndNoSnapshot(string json)
        {
            WriteSaveFile(json);
            Assert.That(_store.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.Corrupt));
            Assert.That(snapshot, Is.Null);
            Assert.That(File.ReadAllText(_store.SavePath), Is.EqualTo(json));
        }

        [Test]
        public void UnsupportedVersionIsReportedAndPreservedOnSave()
        {
            const string futureSave = "{\"_version\":2,\"futureField\":true}";
            WriteSaveFile(futureSave);

            Assert.That(_store.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.UnsupportedVersion));
            Assert.That(snapshot, Is.Null);
            Assert.Throws<InvalidOperationException>(() => _store.Save(new ProgressSnapshot(0, 1, Array.Empty<string>())));
            Assert.That(File.ReadAllText(_store.SavePath), Is.EqualTo(futureSave));
        }

        [TestCase("", false)]
        [TestCase(",\"_hasBarbedWire\":true", true)]
        public void LegacyVersionOneSaveDefaultsFloor2DefenderFlagsToFalse(string optionalFields, bool hasBarbedWire)
        {
            WriteSaveFile("{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":2,\"_clearedRoomIds\":[\"floor-2\"]"
                + optionalFields + "}");

            Assert.That(_store.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(snapshot.HasBarbedWire, Is.EqualTo(hasBarbedWire));
            Assert.That(snapshot.HasHiredFloor2Defender, Is.False);
            Assert.That(snapshot.IsFloor2DefenderAssigned, Is.False);
        }

        [TestCase("null")]
        [TestCase("1")]
        [TestCase("\"true\"")]
        public void MalformedBarbedWireFieldIsCorrupt(string value)
        {
            InvalidFileReturnsCorruptAndNoSnapshot(
                "{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":1,\"_clearedRoomIds\":[]," +
                "\"_hasBarbedWire\":" + value + "}");
        }

        [TestCase("_hasHiredFloor2Defender", "null")]
        [TestCase("_hasHiredFloor2Defender", "\"true\"")]
        [TestCase("_isFloor2DefenderAssigned", "null")]
        [TestCase("_isFloor2DefenderAssigned", "1")]
        public void MalformedFloor2DefenderFieldIsCorrupt(string field, string value)
        {
            InvalidFileReturnsCorruptAndNoSnapshot(
                "{\"_version\":1,\"_walletBalance\":3,\"_currentWave\":2,\"_clearedRoomIds\":[\"floor-2\"]," +
                "\"" + field + "\":" + value + "}");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RoundTripPreservesFloor2DefenderHireAndAssignment(bool assigned)
        {
            _store.Save(new ProgressSnapshot(15, 2, new[] { "floor-2" },
                hasHiredFloor2Defender: true, isFloor2DefenderAssigned: assigned));

            var reopened = new ProgressStore(_directory);
            Assert.That(reopened.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(snapshot.WalletBalance, Is.EqualTo(15));
            Assert.That(snapshot.HasHiredFloor2Defender, Is.True);
            Assert.That(snapshot.IsFloor2DefenderAssigned, Is.EqualTo(assigned));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RoundTripAcrossStoreInstancesPreservesZeroBalanceAndRoomIds(bool hasBarbedWire)
        {
            _store.Save(new ProgressSnapshot(0, 3, new[] { "floor-2", "floor-3" }, hasBarbedWire));

            var reopened = new ProgressStore(_directory);
            Assert.That(reopened.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(snapshot.Version, Is.EqualTo(1));
            Assert.That(snapshot.WalletBalance, Is.Zero);
            Assert.That(snapshot.CurrentWave, Is.EqualTo(3));
            Assert.That(snapshot.ClearedRoomIds, Is.EqualTo(new[] { "floor-2", "floor-3" }));
            Assert.That(snapshot.HasBarbedWire, Is.EqualTo(hasBarbedWire));
        }

        [Test]
        public void VictoryAndRoomPurchasePersistCompleteSnapshots()
        {
            _store.Save(new ProgressSnapshot(100, 1, Array.Empty<string>()));
            _store.Save(new ProgressSnapshot(125, 2, Array.Empty<string>()));
            AssertProgress(125, 2, false);

            _store.Save(new ProgressSnapshot(65, 2, new[] { "floor-2" }));
            AssertProgress(65, 2, false, "floor-2");
            Assert.That(Directory.GetFiles(_directory), Is.EqualTo(new[] { _store.SavePath }));
        }

#if UNITY_EDITOR_WIN
        [Test]
        public void FailedReplacementPreservesPriorSnapshotAndCleansTemporaryFile()
        {
            _store.Save(new ProgressSnapshot(100, 1, Array.Empty<string>()));
            using (File.Open(_store.SavePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                // Reading remains permitted while Windows refuses to replace the open file.
                Assert.Catch<IOException>(() =>
                    _store.Save(new ProgressSnapshot(75, 2, Array.Empty<string>(), hasBarbedWire: true)));
            }

            AssertProgress(100, 1, false);
            Assert.That(Directory.GetFiles(_directory), Is.EqualTo(new[] { _store.SavePath }));
        }
#endif

        private void WriteSaveFile(string json)
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_store.SavePath, json);
        }

        private void AssertProgress(int walletBalance, int currentWave, bool hasBarbedWire,
            params string[] clearedRoomIds)
        {
            var reopened = new ProgressStore(_directory);
            Assert.That(reopened.Load(out ProgressSnapshot snapshot), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(snapshot.WalletBalance, Is.EqualTo(walletBalance));
            Assert.That(snapshot.CurrentWave, Is.EqualTo(currentWave));
            Assert.That(snapshot.ClearedRoomIds, Is.EqualTo(clearedRoomIds));
            Assert.That(snapshot.HasBarbedWire, Is.EqualTo(hasBarbedWire));
        }
    }
}
