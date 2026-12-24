using System;
using System.Reflection;
using NUnit.Framework;

namespace Survive.Tests.RunProgression
{
    public sealed class RunProgressionTests
    {
        // Gameplay is compiled into Assembly-CSharp, which named test assemblies cannot reference.
        private static readonly Type RulesType = Type.GetType("Survive.Waves.RunProgression, Assembly-CSharp", true);
        private object _run;

        [SetUp]
        public void CreateRun()
        {
            Restore(0, 1, false);
        }

        [Test]
        public void AttemptsOnlyStartExplicitlyAndResolveAfterCombat()
        {
            Assert.That(State, Is.EqualTo("Ready"));
            Assert.That(Call("TryResolveAttempt", true, 0, false), Is.False);
            Assert.That(Call("TryCreditKill", 6), Is.False);
            Assert.That(Call("TrySpendForAbility", 0, true), Is.False);

            Assert.That(Call("TryStartAttempt"), Is.True);
            Assert.That(Call("TryStartAttempt"), Is.False);
            Assert.That(Call("TryResolveAttempt", false, 0, false), Is.False);
            Assert.That(Call("TryResolveAttempt", true, 1, false), Is.False);
            Assert.That(State, Is.EqualTo("Active"));
        }

        [Test]
        public void DefeatKeepsAllEarnedCoinsAndRetryEarnsMoreOnTheSameWave()
        {
            Call("TryStartAttempt");
            Assert.That(Call("TryCreditKill", 20), Is.True);
            Assert.That(Call("TryCreditKill", 7), Is.True);
            Assert.That(Call("TryCreditKill", -1), Is.False);
            Assert.That(Balance, Is.EqualTo(27));
            Assert.That(Call("TrySpendForAbility", 26, true), Is.False);
            Assert.That(Call("TrySpendForAbility", 5, false), Is.False);
            Assert.That(Call("TrySpendForAbility", 0, true), Is.False);
            Assert.That(Call("TrySpendForAbility", -1, true), Is.False);
            Assert.That(CurrentPower, Is.EqualTo(25));
            Assert.That(Balance, Is.EqualTo(27));
            Assert.That(Call("TrySpendForAbility", 8, true), Is.True);

            Assert.That(Call("TryResolveAttempt", true, 0, true), Is.True);
            Assert.That(Call("TryResolveAttempt", true, 0, false), Is.False);
            Assert.That(Call("TryCreditKill", 7), Is.False);
            Assert.That(Call("TrySpendForAbility", 8, true), Is.False);
            Assert.That(State, Is.EqualTo("Defeat"));
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(CurrentPower, Is.EqualTo(17));
            Assert.That(Balance, Is.EqualTo(27));

            Assert.That(Call("TryStartAttempt"), Is.True);
            Assert.That(Call("TryCreditKill", 7), Is.True);
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(Balance, Is.EqualTo(34));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PowerOnlyFillsInCombatAndResetsOnRetryOrNextWave(bool defeat)
        {
            Tick(1f);
            Assert.That(CurrentPower, Is.EqualTo(25));
            Assert.That(Read<int>("MaxPower"), Is.EqualTo(100));
            Assert.That(Call("TrySpendForAbility", 20, true), Is.False);
            Assert.That(Call("TryStartAttempt"), Is.True);
            Tick(1f);
            Assert.That(CurrentPower, Is.EqualTo(33));
            Assert.That(Call("TryStartAttempt"), Is.False);
            Assert.That(CurrentPower, Is.EqualTo(33));
            Assert.That(Call("TryResolveAttempt", true, 0, defeat), Is.True);
            Tick(1f);
            Assert.That(Call("TrySpendForAbility", 20, true), Is.False);
            Assert.That(CurrentPower, Is.EqualTo(33));
            Assert.That(Call("TryStartAttempt"), Is.True);
            Assert.That(CurrentPower, Is.EqualTo(25));
        }

        [TestCase(-1, 0)]
        [TestCase(50, 40)]
        public void CustomGeneratorClampsStartingChargeAndKeepsFractionalPowerWhenSpending(int start, int expected)
        {
            Type generatorType = Type.GetType("Survive.Shelter.GeneratorPower, Assembly-CSharp", true);
            object generator = Activator.CreateInstance(generatorType, 40, start, 2f);
            _run = Activator.CreateInstance(RulesType, 0, 1, false, 25, 60, false, false, false, generator);
            Assert.That(CurrentPower, Is.EqualTo(expected));
            Assert.That(Read<int>("MaxPower"), Is.EqualTo(40));
            Call("TryStartAttempt");
            Tick(30f);
            Assert.That(CurrentPower, Is.EqualTo(40));
            Assert.That(Call("TrySpendForAbility", 39, true), Is.True);
            Tick(0.25f);
            Assert.That(CurrentPower, Is.EqualTo(1));
            Assert.That(Call("TrySpendForAbility", 2, true), Is.False);
            Assert.That(Call("TrySpendForAbility", 1, true), Is.True);
            Tick(0.25f);
            Assert.That(CurrentPower, Is.EqualTo(1));
            Assert.That(Balance, Is.Zero);
        }

        [Test]
        public void VictoryPaysOnceAndWaitsForThePlayerToStartTheNextWave()
        {
            Call("TryStartAttempt");
            Call("TryCreditKill", 20);
            Assert.That(Call("TryResolveAttempt", true, 0, false), Is.True);
            Assert.That(Call("TryResolveAttempt", true, 0, false), Is.False);
            Assert.That(Call("TryCreditKill", 20), Is.False);
            Assert.That(State, Is.EqualTo("Victory"));
            Assert.That(Balance, Is.EqualTo(35));
            Assert.That(CurrentWave, Is.EqualTo(2));

            Assert.That(Call("TryStartAttempt"), Is.True);
            Assert.That(State, Is.EqualTo("Active"));
            Assert.That(CurrentWave, Is.EqualTo(2));
            Assert.That(Call("TryResolveAttempt", true, 0, false), Is.True);
            Assert.That(CurrentWave, Is.EqualTo(3));
            Assert.That(Balance, Is.EqualTo(50));
        }

        [Test]
        public void Floor2SpendsSixtyOnceBetweenAttemptsAfterTheFirstClear()
        {
            Restore(60, 1, false);
            Assert.That(Call("TryClearFloor2"), Is.False);
            Call("TryStartAttempt");
            Assert.That(Call("TryClearFloor2"), Is.False);
            Call("TryResolveAttempt", true, 0, false);
            Assert.That(Call("TryClearFloor2"), Is.True);
            Assert.That(Read<bool>("IsFloor2Cleared"), Is.True);
            Assert.That(Call("TryClearFloor2"), Is.False);
            Assert.That(Balance, Is.EqualTo(15));
        }

        [Test]
        public void Floor2RejectsInsufficientFundsAndStaysUnlockedAfterLaterDefeat()
        {
            Restore(59, 2, false);
            Assert.That(Call("TryClearFloor2"), Is.False);
            Assert.That(Balance, Is.EqualTo(59));
            Call("TryStartAttempt");
            Call("TryCreditKill", 2);
            Assert.That(Call("TryClearFloor2"), Is.False);
            Call("TryResolveAttempt", false, 1, true);

            Assert.That(Call("TryClearFloor2"), Is.True);
            Assert.That(Balance, Is.EqualTo(1));
        }

        [Test]
        public void RestoreKeepsBalanceWaveAndPurchasedRoom()
        {
            Restore(120, 4, true);
            Assert.That(State, Is.EqualTo("Ready"));
            Assert.That(CurrentWave, Is.EqualTo(4));
            Assert.That(Read<bool>("IsFloor2Cleared"), Is.True);
            Assert.That(Call("TryClearFloor2"), Is.False);
            Assert.That(Balance, Is.EqualTo(120));

            Restore(60, 2, false);
            Assert.That(State, Is.EqualTo("Ready"));
            Assert.That(Call("TryClearFloor2"), Is.True);
            Assert.That(Balance, Is.Zero);
        }

        [Test]
        public void Floor2HireSpendsOnceAndAssignmentIsSeparateAndFree()
        {
            Restore(160, 2, false);
            Assert.That(Call("TryHireFloor2Defender", 50), Is.False);
            Assert.That(Balance, Is.EqualTo(160));
            Assert.That(Call("TryClearFloor2"), Is.True);
            Assert.That(Balance, Is.EqualTo(100));
            Assert.That(Call("TryAssignFloor2Defender"), Is.False);

            Assert.That(Call("TryHireFloor2Defender", 50), Is.True);
            Assert.That(Read<bool>("HasHiredFloor2Defender"), Is.True);
            Assert.That(Read<bool>("IsFloor2DefenderAssigned"), Is.False);
            Assert.That(Call("TryHireFloor2Defender", 50), Is.False);
            Assert.That(Balance, Is.EqualTo(50));

            Assert.That(Call("TryAssignFloor2Defender"), Is.True);
            Assert.That(Read<bool>("IsFloor2DefenderAssigned"), Is.True);
            Assert.That(Call("TryAssignFloor2Defender"), Is.False);
            Assert.That(Balance, Is.EqualTo(50));
        }

        [Test]
        public void Floor2HireAndAssignmentAreBlockedDuringActiveAttempts()
        {
            Restore(50, 2, true);
            Call("TryStartAttempt");
            Assert.That(Call("TryHireFloor2Defender", 50), Is.False);
            Assert.That(Read<bool>("HasHiredFloor2Defender"), Is.False);
            Assert.That(Balance, Is.EqualTo(50));
            Call("TryResolveAttempt", false, 1, true);
            Assert.That(Call("TryHireFloor2Defender", 50), Is.True);

            Call("TryStartAttempt");
            Assert.That(Call("TryAssignFloor2Defender"), Is.False);
            Assert.That(Read<bool>("IsFloor2DefenderAssigned"), Is.False);
            Call("TryResolveAttempt", false, 1, true);
            Assert.That(Call("TryAssignFloor2Defender"), Is.True);
        }

        [TestCase(50)]
        [TestCase(0)]
        [TestCase(-1)]
        public void Floor2RejectsUnaffordableOrInvalidHireWithoutChangingProgress(int cost)
        {
            Restore(49, 2, true);
            Assert.That(Call("TryHireFloor2Defender", cost), Is.False);
            Assert.That(Read<bool>("HasHiredFloor2Defender"), Is.False);
            Assert.That(Balance, Is.EqualTo(49));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RestoreKeepsFloor2HireAndAssignment(bool assigned)
        {
            _run = Activator.CreateInstance(RulesType, 0, 2, true, 15, 60, false, true, assigned);

            Assert.That(Read<bool>("HasHiredFloor2Defender"), Is.True);
            Assert.That(Read<bool>("IsFloor2DefenderAssigned"), Is.EqualTo(assigned));
            Assert.That(Call("TryAssignFloor2Defender"), Is.EqualTo(!assigned));
            Assert.That(Balance, Is.Zero);
        }

        private string State => Read<object>("State").ToString();
        private int Balance => Read<int>("Balance");
        private int CurrentPower => Read<int>("CurrentPower");
        private int CurrentWave => Read<int>("CurrentWave");

        private void Tick(float deltaTime)
        {
            RulesType.GetMethod("Tick").Invoke(_run, new object[] { deltaTime });
        }

        private void Restore(int balance, int wave, bool isFloor2Cleared)
        {
            _run = Activator.CreateInstance(RulesType, balance, wave, isFloor2Cleared, 15, 60);
        }

        private T Read<T>(string property)
        {
            return (T)RulesType.GetProperty(property).GetValue(_run);
        }

        private bool Call(string method, params object[] arguments)
        {
            return (bool)RulesType.InvokeMember(method, BindingFlags.InvokeMethod, null, _run, arguments);
        }
    }
}
