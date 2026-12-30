using NUnit.Framework;
using Survive.Waves;

namespace Survive.Shelter.Tests
{
    public sealed class ShelterOperationsTests
    {
        [Test]
        public void HireClearAndInstallSpendIndependentlyAndNeverAutoAssign()
        {
            var run = new RunProgression(150, 2, false, 125);
            var slot = run.Shelter.GetSlot("front-2");
            Assert.That(run.TryHire("defender-02"), Is.True);
            Assert.That(run.Balance, Is.EqualTo(100));
            Assert.That(run.TryHire("defender-02"), Is.False);
            Assert.That(run.TryAssignDefender("front-2", "defender-02"), Is.False);
            Assert.That(run.TryBuild("front-2", "armory"), Is.False);
            Assert.That(slot.Status, Is.EqualTo(RoomStatus.Blocked));
            Assert.That(run.TryClearRoom("front-2"), Is.True);
            Assert.That(run.Balance, Is.EqualTo(40));
            Assert.That(slot.DefenderId, Is.Null);
            Assert.That(run.TryAssignSpecialist("front-2", "defender-02"), Is.False);
            Assert.That(run.TryBuild("front-2", "armory"), Is.True);
            Assert.That(run.Balance, Is.Zero);
            Assert.That(slot.SpecialistId, Is.Null);
        }

        [Test]
        public void ReassignmentIsExplicitFreeAndCannotDisplaceAnotherHero()
        {
            var run = new RunProgression(150, 3, true, 125);
            Assert.That(run.TryClearRoom("front-3"), Is.True);
            Assert.That(run.TryBuild("front-3", "workshop"), Is.True);
            Assert.That(run.TryHire("defender-02"), Is.True);
            Assert.That(run.TryAssignDefender("front-2", "defender-02"), Is.True);
            Assert.That(run.TryAssignDefender("front-2", "starter", reassign: true), Is.False);
            Assert.That(run.TryAssignSpecialist("front-3", "defender-02"), Is.False);
            Assert.That(run.Shelter.GetSlot("front-2").DefenderId, Is.EqualTo("defender-02"));
            Assert.That(run.TryAssignSpecialist("front-3", "defender-02", reassign: true), Is.True);
            Assert.That(run.Shelter.GetSlot("front-2").DefenderId, Is.Null);
            Assert.That(run.Shelter.GetSlot("front-3").SpecialistId, Is.EqualTo("defender-02"));
            Assert.That(run.TryDismantle("front-3"), Is.True);
            Assert.That(run.Shelter.GetSlot("front-3").SpecialistId, Is.Null);
            Assert.That(run.TryAssignDefender("front-2", "defender-02"), Is.True);
            Assert.That(run.Balance, Is.Zero);
        }

        [Test]
        public void PlacementMovesThenSwapsPostedDefendersAndSurvivesReload()
        {
            var run = new RunProgression(50, 2, true, 125);
            Assert.IsTrue(run.TryHire("defender-02"));
            Assert.IsTrue(run.TryPlaceDefender("front-2", "starter"));
            Assert.IsNull(run.Shelter.GetSlot("front-1").DefenderId);
            Assert.IsTrue(run.TryPlaceDefender("front-1", "defender-02"));
            Assert.IsTrue(run.CanPlaceDefender("front-2", "defender-02"));
            Assert.AreEqual("starter", run.Shelter.GetSlot("front-2").DefenderId);
            Assert.IsTrue(run.TryPlaceDefender("front-2", "defender-02"));

            run = new RunProgression(run.CreateSnapshot(), ShelterRules.Kaj(), 125, new GeneratorPower());
            Assert.AreEqual("starter", run.Shelter.GetSlot("front-1").DefenderId);
            Assert.AreEqual("mina", run.Shelter.GetSlot("front-1").SpecialistId);
            Assert.AreEqual("defender-02", run.Shelter.GetSlot("front-2").DefenderId);
            Assert.AreEqual(0, run.Balance);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlacingReserveOrSpecialistReleasesOutgoingDefender(bool fromIndoors)
        {
            var run = new RunProgression(90, 2, true, 125);
            Assert.IsTrue(run.TryHire("defender-02"));
            Assert.IsTrue(run.TryBuild("front-2", "workshop"));
            if (fromIndoors)
                Assert.IsTrue(run.TryAssignSpecialist("front-2", "defender-02"));

            Assert.IsTrue(run.CanPlaceDefender("front-1", "defender-02"));
            Assert.IsTrue(run.TryPlaceDefender("front-1", "defender-02"));
            Assert.AreEqual("defender-02", run.Shelter.GetSlot("front-1").DefenderId);
            Assert.IsNull(run.Shelter.GetSlot("front-2").SpecialistId);
            Assert.IsTrue(run.TryAssignDefender("front-2", "starter"));
        }

        [TestCase("front-2", "mina")]
        [TestCase("front-1", "starter")]
        [TestCase("front-1", "defender-02")]
        [TestCase("front-3", "starter")]
        [TestCase("missing", "starter")]
        public void InvalidPlacementPreservesExistingAssignments(string slot, string hero)
        {
            var run = new RunProgression(100, 2, true, 125);
            Assert.IsFalse(run.CanPlaceDefender(slot, hero));
            Assert.IsFalse(run.TryPlaceDefender(slot, hero));
            Assert.AreEqual("starter", run.Shelter.GetSlot("front-1").DefenderId);
            Assert.AreEqual("mina", run.Shelter.GetSlot("front-1").SpecialistId);
            Assert.IsNull(run.Shelter.GetSlot("front-2").DefenderId);
        }

        [Test]
        public void InvalidOrDuplicateInstallationsCannotSpendOrReplaceAnExistingRoom()
        {
            var run = new RunProgression(200, 3, true, 125);
            Assert.That(run.TryClearRoom("front-3"), Is.True);
            Assert.That(run.TryBuild("front-2", "workshop"), Is.True);
            Assert.That(run.TryBuild("front-3", "workshop"), Is.False);
            Assert.That(run.TryBuild("front-3", "unknown"), Is.False);
            Assert.That(run.TryBuild("front-2", "armory"), Is.False);
            Assert.That(run.TryRetrofit("front-3", "armory"), Is.False);
            Assert.That(run.TryClearRoom("unknown"), Is.False);
            Assert.That(run.TryClearRoom("front-4"), Is.False);
            Assert.That(run.Balance, Is.EqualTo(100));
            Assert.That(run.Shelter.GetSlot("front-3").Status, Is.EqualTo(RoomStatus.Empty));
            Assert.That(run.TryBuild("front-3", "armory"), Is.True);
            Assert.That(run.TryRetrofit("front-2", "armory"), Is.False);
            Assert.That(run.Shelter.GetSlot("front-2").BlueprintId, Is.EqualTo("workshop"));
            Assert.That(run.Balance, Is.EqualTo(60));
        }

        [Test]
        public void InsufficientFundsPreserveStateAndBalance()
        {
            var run = new RunProgression(39, 3, true, 125);
            Assert.That(run.TryClearRoom("front-3"), Is.False);
            Assert.That(run.TryBuild("front-2", "armory"), Is.False);
            Assert.That(run.TryHire("defender-02"), Is.False);
            Assert.That(run.HasHiredFloor2Defender, Is.False);
            Assert.That(run.Shelter.GetSlot("front-3").IsCleared, Is.False);
            Assert.That(run.Shelter.GetSlot("front-2").Status, Is.EqualTo(RoomStatus.Empty));
            Assert.That(run.Balance, Is.EqualTo(39));
        }

        [TestCase("front-3")]
        [TestCase("front-4")]
        public void UpperBalconiesAllowDefendersAfterClearanceAndRetainThemOnLoad(string id)
        {
            var run = new RunProgression(100, 4, true, 25);
            Assert.IsFalse(run.TryAssignDefender(id, "starter", reassign: true));
            Assert.IsTrue(run.TryClearRoom(id));
            Assert.IsTrue(run.Shelter.GetSlot(id).HasUsableBalcony);
            Assert.IsTrue(run.TryAssignDefender(id, "starter", reassign: true));
            Assert.IsNull(run.Shelter.GetSlot("front-1").DefenderId);
            run = new RunProgression(run.CreateSnapshot(), ShelterRules.Kaj(), 25, new GeneratorPower());
            Assert.AreEqual("starter", run.Shelter.GetSlot(id).DefenderId);
            Assert.IsTrue(run.CanStartWave);
            Assert.IsTrue(run.TryBuild(id, "workshop"));
            Assert.IsTrue(run.TryAssignSpecialist(id, "starter", reassign: true));
            Assert.IsFalse(run.CanStartWave);
        }

        [Test]
        public void DaytimeVacancyBlocksLaunchWithoutChangingProgress()
        {
            var run = new RunProgression(100, 2, true, 25);
            Assert.IsTrue(run.TryBuild("front-2", "workshop"));
            Assert.IsTrue(run.TryAssignSpecialist("front-2", "starter", reassign: true));
            Assert.IsFalse(run.CanStartWave);
            Assert.IsFalse(run.TryStartAttempt());
            Assert.AreEqual(WaveState.Ready, run.State);
            Assert.AreEqual(60, run.Balance);
            Assert.AreEqual("starter", run.Shelter.GetSlot("front-2").SpecialistId);
        }

        [Test]
        public void StaffingOnlyAnUpperReadyPostEnablesLaunch()
        {
            var run = new RunProgression(100, 2, true, 25);
            Assert.IsTrue(run.TryAssignDefender("front-2", "starter", reassign: true));
            Assert.IsTrue(run.CanStartWave);
            Assert.IsTrue(run.TryStartAttempt());
            Assert.IsFalse(run.CanStartWave);
            Assert.IsFalse(run.TryStartAttempt());
        }

        [Test]
        public void NightLocksAllShelterOperations()
        {
            var run = new RunProgression(200, 4, true, 125);
            Assert.That(run.TryClearRoom("front-3"), Is.True);
            Assert.That(run.TryBuild("front-2", "workshop"), Is.True);
            Assert.That(run.TryStartAttempt(), Is.True);
            Assert.That(run.TryClearRoom("front-4"), Is.False);
            Assert.That(run.TryBuild("front-3", "armory"), Is.False);
            Assert.That(run.TryRetrofit("front-2", "armory"), Is.False);
            Assert.That(run.TryHire("defender-02"), Is.False);
            Assert.That(run.TryAssignDefender("front-2", "starter", reassign: true), Is.False);
            Assert.IsFalse(run.CanPlaceDefender("front-2", "starter"));
            Assert.IsFalse(run.TryPlaceDefender("front-2", "starter"));
            Assert.That(run.TryAssignSpecialist("front-2", "starter", reassign: true), Is.False);
            Assert.That(run.TryDismantle("front-2"), Is.False);
            Assert.That(run.Balance, Is.EqualTo(100));
        }
    }
}
