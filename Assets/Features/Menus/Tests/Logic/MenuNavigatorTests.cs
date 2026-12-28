using System;
using System.IO;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Shelter;

namespace Survive.Menus.Tests
{
    public sealed class MenuNavigatorTests
    {
        private readonly CampaignValidator _validator = new CampaignValidator(ShelterRules.Kaj());

        [Test]
        public void ContinueChecksMigrationDeletionAndStartingGrantsWithoutWriting()
        {
            string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var store = new ProgressStore(directory);
                File.WriteAllText(store.SavePath,
                    "{\"_version\":1,\"_walletBalance\":0,\"_currentWave\":1,\"_clearedRoomIds\":[\"floor-3\"]}");
                byte[] original = File.ReadAllBytes(store.SavePath);
                Assert.That(new MenuNavigator(store.Load(out var migrated), migrated, _validator).CanContinue, Is.True);
                Assert.That(File.ReadAllBytes(store.SavePath), Is.EqualTo(original));
                Assert.That(Directory.GetFiles(directory), Has.Length.EqualTo(1));
                File.Delete(store.SavePath);
                Assert.That(new MenuNavigator(store.Load(out var missing), missing, _validator).CanContinue, Is.False);
                store.Save(new ProgressSnapshot(0, 1, Array.Empty<string>()));
                Assert.That(new MenuNavigator(store.Load(out var fresh), fresh, _validator).CanContinue, Is.False);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [TestCase(ProgressLoadStatus.Missing)]
        [TestCase(ProgressLoadStatus.Corrupt)]
        [TestCase(ProgressLoadStatus.UnsupportedVersion)]
        public void FailedLoadBlocksContinueEvenWithStaleProgress(ProgressLoadStatus status)
        {
            var menu = new MenuNavigator(status, new ProgressSnapshot(5, 2, Array.Empty<string>()), _validator);
            Assert.That(menu.CanContinue, Is.False);
            Assert.That(menu.Open(MenuScreenId.Continue), Is.False);
            if (status != ProgressLoadStatus.Missing)
            {
                Assert.That(menu.Current, Is.EqualTo(MenuScreenId.SaveRecovery));
                Assert.That(menu.Back(), Is.True);
            }
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
            Assert.That(menu.Open(MenuScreenId.NewGame), Is.True);
        }

        [Test]
        public void LoadedWithoutSnapshotBlocksContinue()
        {
            var menu = new MenuNavigator(ProgressLoadStatus.Loaded, null, _validator);
            Assert.That(menu.CanContinue, Is.False);
            Assert.That(menu.Open(MenuScreenId.Continue), Is.False);
        }

        [TestCase(0, 1, false, false, false, false, false)]
        [TestCase(1, 1, false, false, false, false, true)]
        [TestCase(0, 2, false, false, false, false, true)]
        [TestCase(0, 1, true, false, false, false, true)]
        [TestCase(0, 1, false, true, false, false, true)]
        [TestCase(0, 1, false, false, true, false, true)]
        [TestCase(0, 1, false, false, false, true, true)]
        public void ContinueRequiresProgress(int balance, int wave, bool cleared, bool wire,
            bool hired, bool assigned, bool expected)
        {
            var rooms = cleared ? new[] { "floor2" } : Array.Empty<string>();
            var snapshot = new ProgressSnapshot(balance, wave, rooms, wire, hired, assigned);
            var menu = new MenuNavigator(ProgressLoadStatus.Loaded, snapshot, _validator);

            Assert.That(menu.CanContinue, Is.EqualTo(expected));
            Assert.That(menu.Open(MenuScreenId.Continue), Is.EqualTo(expected));
            Assert.That(menu.Current, Is.EqualTo(expected ? MenuScreenId.Continue : MenuScreenId.Home));
        }

        [TestCase(MenuScreenId.Continue)]
        [TestCase(MenuScreenId.NewGame)]
        [TestCase(MenuScreenId.Endless)]
        [TestCase(MenuScreenId.Store)]
        [TestCase(MenuScreenId.Settings)]
        [TestCase(MenuScreenId.Credits)]
        [TestCase(MenuScreenId.Exit)]
        public void SecondaryScreensReturnDirectlyHome(MenuScreenId screen)
        {
            var menu = new MenuNavigator(ProgressLoadStatus.Loaded, new ProgressSnapshot(0, 2, Array.Empty<string>()), _validator);
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
            Assert.That(menu.Open(screen), Is.True);
            Assert.That(menu.Open(screen), Is.False);
            Assert.That(menu.Open(MenuScreenId.Settings), Is.False);
            Assert.That(menu.Current, Is.EqualTo(screen));
            Assert.That(menu.Back(), Is.True);
            Assert.That(menu.Back(), Is.False);
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
        }

        [Test]
        public void ExitCanBeCancelledAndReopenedWithoutProgress()
        {
            var menu = new MenuNavigator(ProgressLoadStatus.Missing, null, _validator);
            Assert.That(menu.Open(MenuScreenId.Settings), Is.True);
            Assert.That(menu.Open(MenuScreenId.Exit), Is.False);
            Assert.That(menu.Back(), Is.True);
            Assert.That(menu.Open(MenuScreenId.Exit), Is.True);
            Assert.That(menu.Back(), Is.True);
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
            Assert.That(menu.Open(MenuScreenId.Exit), Is.True);
        }

        [Test]
        public void HomeRejectsInvalidDestinations()
        {
            var menu = new MenuNavigator(ProgressLoadStatus.Missing, null, _validator);
            Assert.That(menu.Open(MenuScreenId.Home), Is.False);
            Assert.That(menu.Open((MenuScreenId)99), Is.False);
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
        }
    }
}
