using System;
using System.IO;
using NUnit.Framework;
using Survive.Shelter;

namespace Survive.Persistence.Tests
{
    public sealed class ProgressStoreCacheTests
    {
        private string _directory;
        private ProgressStore _store;
        private int _validations;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            _validations = 0;
            _store = CreateStore();
        }

        private ProgressStore CreateStore()
        {
            var validator = new CampaignValidator(ShelterRules.Kaj());
            return new ProgressStore(_directory, snapshot =>
            {
                _validations++;
                return validator.IsValid(snapshot);
            });
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [Test]
        public void UnchangedFileAfterLoadOrWriteValidatesOnlyIncomingSnapshot([Values] bool reopen)
        {
            _store.Save(new ProgressSnapshot(5, 1, new[] { new string('x', 8192) }));
            if (reopen)
            {
                _store = CreateStore();
                Assert.That(_store.Load(out _), Is.EqualTo(ProgressLoadStatus.Loaded));
            }

            _validations = 0;
            _store.Save(new ProgressSnapshot(8, 1, Array.Empty<string>()));
            Assert.That(_validations, Is.EqualTo(1));
            Assert.That(CreateStore().Load(out var updated), Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(updated.WalletBalance, Is.EqualTo(8));
        }

        [TestCase("\"_version\":2", "\"_version\":3")]
        [TestCase("armory", "absent")]
        [TestCase("]}", "]!")]
        public void SameLengthReplacementWithOriginalTimestampCannotBypassValidation(string before, string after)
        {
            var snapshot = new ProgressSnapshot(5, 1, new[] { new string('x', 8192) });
            _store.Save(snapshot);
            string path = _store.SavePath;
            var timestamp = File.GetLastWriteTimeUtc(path);
            string original = File.ReadAllText(path);
            string replacement = original.Replace(before, after);
            Assert.That(replacement, Is.Not.EqualTo(original));
            File.WriteAllText(path, replacement);
            File.SetLastWriteTimeUtc(path, timestamp);
            Assert.That(File.GetLastWriteTimeUtc(path), Is.EqualTo(timestamp));
            byte[] bytes = File.ReadAllBytes(path);
            Assert.That(bytes.Length, Is.EqualTo(original.Length));

            Assert.Throws<InvalidOperationException>(() => _store.Save(snapshot));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(path));
        }

        [Test]
        public void LegacyReplacementAfterCachedWriteIsBackedUpExactlyOnce()
        {
            var snapshot = new ProgressSnapshot(5, 1, Array.Empty<string>());
            _store.Save(snapshot);
            File.WriteAllText(_store.SavePath,
                " {\"_version\":1,\"_walletBalance\":3,\"_currentWave\":1,\"_clearedRoomIds\":[]}\n");
            byte[] legacy = File.ReadAllBytes(_store.SavePath);
            _store.Save(snapshot);
            _store.Save(snapshot);
            CollectionAssert.AreEqual(legacy, File.ReadAllBytes(Path.Combine(_directory, "progress.v1.bak")));
        }
    }
}
