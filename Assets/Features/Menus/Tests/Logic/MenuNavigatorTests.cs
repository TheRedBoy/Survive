using System;
using NUnit.Framework;
using Survive.Persistence;

namespace Survive.Menus.Tests
{
    public sealed class MenuNavigatorTests
    {
        [TestCase(ProgressLoadStatus.Missing)]
        [TestCase(ProgressLoadStatus.Corrupt)]
        [TestCase(ProgressLoadStatus.UnsupportedVersion)]
        public void FailedLoadBlocksContinueEvenWithStaleProgress(ProgressLoadStatus status)
        {
            var menu = new MenuNavigator(status, new ProgressSnapshot(5, 2, Array.Empty<string>()));
            Assert.That(menu.CanContinue, Is.False);
            Assert.That(menu.Open(MenuScreenId.Continue), Is.False);
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
            Assert.That(menu.Open(MenuScreenId.NewGame), Is.True);
        }

        [Test]
        public void LoadedWithoutSnapshotBlocksContinue()
        {
            var menu = new MenuNavigator(ProgressLoadStatus.Loaded, null);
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
            var menu = new MenuNavigator(ProgressLoadStatus.Loaded, snapshot);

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
            var menu = new MenuNavigator(ProgressLoadStatus.Loaded, new ProgressSnapshot(0, 2, Array.Empty<string>()));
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
            var menu = new MenuNavigator(ProgressLoadStatus.Missing, null);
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
            var menu = new MenuNavigator(ProgressLoadStatus.Missing, null);
            Assert.That(menu.Open(MenuScreenId.Home), Is.False);
            Assert.That(menu.Open((MenuScreenId)99), Is.False);
            Assert.That(menu.Current, Is.EqualTo(MenuScreenId.Home));
        }
    }
}
