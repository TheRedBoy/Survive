using NUnit.Framework;
using Survive.Shelter;
using Survive.Waves;

namespace Survive.Tests.RunProgression
{
    public sealed class RunProgressionTests
    {
        private Waves.RunProgression _run;

        [SetUp]
        public void CreateRun()
        {
            Restore(0, 1, false);
        }

        [Test]
        public void SpotlightSlowsOnlyInsideSpanAndSpendsOncePerCooldown()
        {
            var abilities = _run.Abilities;
            bool Cast() => abilities.TrySpotlight(5f, 30, 4, 10, 2.2f, .65f);
            Assert.IsFalse(Cast());
            Assert.IsTrue(_run.TryStartAttempt());
            Assert.IsFalse(Cast());
            _run.Tick(10);
            Assert.IsTrue(Cast());
            Assert.AreEqual(70, _run.CurrentPower);
            Assert.AreEqual(10f, abilities.SpotlightRemaining);
            Assert.AreEqual(4f, abilities.ActiveRemaining);
            foreach (float x in new[] { 2.81f, 5f, 7.19f })
                Assert.AreEqual(.35f, abilities.SpeedMultiplier(x), .0001f);
            foreach (float x in new[] { 2.79f, 2.8f, 7.2f, 7.21f })
                Assert.AreEqual(1f, abilities.SpeedMultiplier(x));
            _run.Tick(4);
            Assert.AreEqual(1f, abilities.SpeedMultiplier(5));
            Assert.IsFalse(Cast());
            Assert.AreEqual(100, _run.CurrentPower);
            _run.Tick(6);
            Assert.IsTrue(Cast());
            Assert.IsTrue(_run.TryResolveAttempt(false, 1, true));
            Assert.AreEqual(1f, abilities.SpeedMultiplier(5));
            Assert.AreEqual(0, abilities.SpotlightRemaining);
        }

        [Test]
        public void SpotlightDamageUsesOnlyRemainingExposureEvenWithoutSlow()
        {
            var abilities = _run.Abilities;
            Assert.IsTrue(_run.TryStartAttempt());
            Assert.IsFalse(abilities.TrySpotlight(5, 10, .5f, 1, 2, 0, -1));
            Assert.AreEqual(25, _run.CurrentPower);
            Assert.IsTrue(abilities.TrySpotlight(5, 10, .5f, 1, 2, 0, 12));
            Assert.IsTrue(abilities.IsIlluminated(5));
            Assert.IsFalse(abilities.IsIlluminated(7));
            Assert.AreEqual(1, abilities.SpeedMultiplier(5));
            Assert.AreEqual(1.5, abilities.SpotlightDamage(.125f));
            _run.Tick(.125f);
            Assert.AreEqual(4.5, abilities.SpotlightDamage(1));
            _run.Tick(1);
            Assert.AreEqual(0, abilities.SpotlightDamage(1));
            Assert.IsFalse(abilities.IsIlluminated(5));
        }

        [Test]
        public void RepairCooldownIsIndependentOfChargeAndSpotlight()
        {
            var abilities = _run.Abilities;
            Assert.IsTrue(_run.TryStartAttempt());
            Assert.IsFalse(abilities.TryRepair(false, 20, 12));
            Assert.IsTrue(abilities.TryRepair(true, 20, 12));
            Assert.AreEqual(5, _run.CurrentPower);
            _run.Tick(11);
            Assert.IsTrue(abilities.TrySpotlight(1, 30, 4, 10, 2.2f, .65f));
            Assert.IsFalse(abilities.TryRepair(true, 20, 12));
            Assert.AreEqual(63, _run.CurrentPower);
            _run.Tick(1);
            Assert.IsTrue(abilities.TryRepair(true, 20, 12));
            Assert.AreEqual(51, _run.CurrentPower);
        }

        [Test]
        public void AttemptsOnlyStartExplicitlyAndResolveAfterCombat()
        {
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(_run.TryResolveAttempt(true, 0, false), Is.False);
            Assert.That(_run.TryCreditKill(6), Is.False);
            Assert.That(_run.TrySpendForAbility(0, true), Is.False);

            Assert.That(_run.TryStartAttempt(), Is.True);
            Assert.That(_run.TryStartAttempt(), Is.False);
            Assert.That(_run.TryResolveAttempt(false, 0, false), Is.False);
            Assert.That(_run.TryResolveAttempt(true, 1, false), Is.False);
            Assert.That(State, Is.EqualTo(WaveState.Active));
        }

        [Test]
        public void DefeatKeepsAllEarnedCoinsAndRetryEarnsMoreOnTheSameWave()
        {
            _run.TryStartAttempt();
            Assert.That(_run.TryCreditKill(20), Is.True);
            Assert.That(_run.TryCreditKill(7), Is.True);
            Assert.That(_run.TryCreditKill(-1), Is.False);
            Assert.That(Balance, Is.EqualTo(27));
            Assert.That(_run.TrySpendForAbility(26, true), Is.False);
            Assert.That(_run.TrySpendForAbility(5, false), Is.False);
            Assert.That(_run.TrySpendForAbility(0, true), Is.False);
            Assert.That(_run.TrySpendForAbility(-1, true), Is.False);
            Assert.That(CurrentPower, Is.EqualTo(25));
            Assert.That(Balance, Is.EqualTo(27));
            Assert.That(_run.TrySpendForAbility(8, true), Is.True);

            Assert.That(_run.TryResolveAttempt(true, 0, true), Is.True);
            Assert.That(_run.TryResolveAttempt(true, 0, false), Is.False);
            Assert.That(_run.TryCreditKill(7), Is.False);
            Assert.That(_run.TrySpendForAbility(8, true), Is.False);
            Assert.That(State, Is.EqualTo(WaveState.Defeat));
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(CurrentPower, Is.EqualTo(17));
            Assert.That(Balance, Is.EqualTo(27));

            Assert.That(_run.TryStartAttempt(), Is.True);
            Assert.That(_run.TryCreditKill(7), Is.True);
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(Balance, Is.EqualTo(34));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PowerOnlyFillsInCombatAndResetsOnRetryOrNextWave(bool defeat)
        {
            _run.Tick(1f);
            Assert.That(CurrentPower, Is.EqualTo(25));
            Assert.That(_run.MaxPower, Is.EqualTo(100));
            Assert.That(_run.TrySpendForAbility(20, true), Is.False);
            Assert.That(_run.TryStartAttempt(), Is.True);
            _run.Tick(1f);
            Assert.That(CurrentPower, Is.EqualTo(33));
            Assert.That(_run.TryStartAttempt(), Is.False);
            Assert.That(CurrentPower, Is.EqualTo(33));
            Assert.That(_run.TryResolveAttempt(true, 0, defeat), Is.True);
            _run.Tick(1f);
            Assert.That(_run.TrySpendForAbility(20, true), Is.False);
            Assert.That(CurrentPower, Is.EqualTo(33));
            Assert.That(_run.TryStartAttempt(), Is.True);
            Assert.That(CurrentPower, Is.EqualTo(25));
        }

        [TestCase(-1, 0)]
        [TestCase(50, 40)]
        public void CustomGeneratorClampsStartingChargeAndKeepsFractionalPowerWhenSpending(int start, int expected)
        {
            var generator = new GeneratorPower(40, start, 2f);
            _run = new Waves.RunProgression(0, 1, false, 25, 60, false, false, false, generator);
            Assert.That(CurrentPower, Is.EqualTo(expected));
            Assert.That(_run.MaxPower, Is.EqualTo(40));
            _run.TryStartAttempt();
            _run.Tick(30f);
            Assert.That(CurrentPower, Is.EqualTo(40));
            Assert.That(_run.TrySpendForAbility(39, true), Is.True);
            _run.Tick(0.25f);
            Assert.That(CurrentPower, Is.EqualTo(1));
            Assert.That(_run.TrySpendForAbility(2, true), Is.False);
            Assert.That(_run.TrySpendForAbility(1, true), Is.True);
            _run.Tick(0.25f);
            Assert.That(CurrentPower, Is.EqualTo(1));
            Assert.That(Balance, Is.Zero);
        }

        [Test]
        public void VictoryPaysOnceAndWaitsForThePlayerToStartTheNextWave()
        {
            _run.TryStartAttempt();
            _run.TryCreditKill(20);
            Assert.That(_run.TryResolveAttempt(true, 0, false), Is.True);
            Assert.That(_run.TryResolveAttempt(true, 0, false), Is.False);
            Assert.That(_run.TryCreditKill(20), Is.False);
            Assert.That(State, Is.EqualTo(WaveState.Victory));
            Assert.That(Balance, Is.EqualTo(35));
            Assert.That(CurrentWave, Is.EqualTo(2));

            Assert.That(_run.TryStartAttempt(), Is.True);
            Assert.That(State, Is.EqualTo(WaveState.Active));
            Assert.That(CurrentWave, Is.EqualTo(2));
            Assert.That(_run.TryResolveAttempt(true, 0, false), Is.True);
            Assert.That(CurrentWave, Is.EqualTo(3));
            Assert.That(Balance, Is.EqualTo(50));
        }

        [Test]
        public void Floor2SpendsSixtyOnceBetweenAttemptsAfterTheFirstClear()
        {
            Restore(60, 1, false);
            Assert.That(_run.TryClearFloor2(), Is.False);
            _run.TryStartAttempt();
            Assert.That(_run.TryClearFloor2(), Is.False);
            _run.TryResolveAttempt(true, 0, false);
            Assert.That(_run.TryClearFloor2(), Is.True);
            Assert.That(_run.IsFloor2Cleared, Is.True);
            Assert.That(_run.TryClearFloor2(), Is.False);
            Assert.That(Balance, Is.EqualTo(15));
        }

        [Test]
        public void Floor2RejectsInsufficientFundsAndStaysUnlockedAfterLaterDefeat()
        {
            Restore(59, 2, false);
            Assert.That(_run.TryClearFloor2(), Is.False);
            Assert.That(Balance, Is.EqualTo(59));
            _run.TryStartAttempt();
            _run.TryCreditKill(2);
            Assert.That(_run.TryClearFloor2(), Is.False);
            _run.TryResolveAttempt(false, 1, true);

            Assert.That(_run.TryClearFloor2(), Is.True);
            Assert.That(Balance, Is.EqualTo(1));
        }

        [Test]
        public void RestoreKeepsBalanceWaveAndPurchasedRoom()
        {
            Restore(120, 4, true);
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(CurrentWave, Is.EqualTo(4));
            Assert.That(_run.IsFloor2Cleared, Is.True);
            Assert.That(_run.TryClearFloor2(), Is.False);
            Assert.That(Balance, Is.EqualTo(120));

            Restore(60, 2, false);
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(_run.TryClearFloor2(), Is.True);
            Assert.That(Balance, Is.Zero);
        }

        [Test]
        public void Floor2HireSpendsOnceAndAssignmentIsSeparateAndFree()
        {
            Restore(160, 2, false);
            Assert.That(_run.TryHireFloor2Defender(50), Is.False);
            Assert.That(Balance, Is.EqualTo(160));
            Assert.That(_run.TryClearFloor2(), Is.True);
            Assert.That(Balance, Is.EqualTo(100));
            Assert.That(_run.TryAssignFloor2Defender(), Is.False);

            Assert.That(_run.TryHireFloor2Defender(50), Is.True);
            Assert.That(_run.HasHiredFloor2Defender, Is.True);
            Assert.That(_run.IsFloor2DefenderAssigned, Is.False);
            Assert.That(_run.TryHireFloor2Defender(50), Is.False);
            Assert.That(Balance, Is.EqualTo(50));

            Assert.That(_run.TryAssignFloor2Defender(), Is.True);
            Assert.That(_run.IsFloor2DefenderAssigned, Is.True);
            Assert.That(_run.TryAssignFloor2Defender(), Is.False);
            Assert.That(Balance, Is.EqualTo(50));
        }

        [Test]
        public void Floor2HireAndAssignmentAreBlockedDuringActiveAttempts()
        {
            Restore(50, 2, true);
            _run.TryStartAttempt();
            Assert.That(_run.TryHireFloor2Defender(50), Is.False);
            Assert.That(_run.HasHiredFloor2Defender, Is.False);
            Assert.That(Balance, Is.EqualTo(50));
            _run.TryResolveAttempt(false, 1, true);
            Assert.That(_run.TryHireFloor2Defender(50), Is.True);

            _run.TryStartAttempt();
            Assert.That(_run.TryAssignFloor2Defender(), Is.False);
            Assert.That(_run.IsFloor2DefenderAssigned, Is.False);
            _run.TryResolveAttempt(false, 1, true);
            Assert.That(_run.TryAssignFloor2Defender(), Is.True);
        }

        [TestCase(50)]
        [TestCase(0)]
        [TestCase(-1)]
        public void Floor2RejectsUnaffordableOrInvalidHireWithoutChangingProgress(int cost)
        {
            Restore(49, 2, true);
            Assert.That(_run.TryHireFloor2Defender(cost), Is.False);
            Assert.That(_run.HasHiredFloor2Defender, Is.False);
            Assert.That(Balance, Is.EqualTo(49));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RestoreKeepsFloor2HireAndAssignment(bool assigned)
        {
            _run = new Waves.RunProgression(0, 2, true, 15, 60, false, true, assigned);

            Assert.That(_run.HasHiredFloor2Defender, Is.True);
            Assert.That(_run.IsFloor2DefenderAssigned, Is.EqualTo(assigned));
            Assert.That(_run.TryAssignFloor2Defender(), Is.EqualTo(!assigned));
            Assert.That(Balance, Is.Zero);
        }

        private WaveState State => _run.State;
        private int Balance => _run.Balance;
        private int CurrentPower => _run.CurrentPower;
        private int CurrentWave => _run.CurrentWave;

        private void Restore(int balance, int wave, bool isFloor2Cleared)
        {
            _run = new Waves.RunProgression(balance, wave, isFloor2Cleared, 15, 60);
        }
    }
}
