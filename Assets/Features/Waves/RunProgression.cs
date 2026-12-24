using System;
using Survive.Shelter;
using Survive.Supplies;

namespace Survive.Waves
{
    public sealed class RunProgression
    {
        private readonly SupplyWallet _wallet;
        private readonly GeneratorPower _generatorPower;
        private readonly ShelterRoomState _floor2;
        private readonly int _waveClearBonus;
        private readonly int _floor2ClearCost;
        private WaveLifecycle _attempt = new WaveLifecycle();

        public RunProgression(int balance, int currentWave, bool isFloor2Cleared,
            int waveClearBonus, int floor2ClearCost)
            : this(balance, currentWave, isFloor2Cleared, waveClearBonus, floor2ClearCost, false)
        {
        }

        public RunProgression(int balance, int currentWave, bool isFloor2Cleared,
            int waveClearBonus, int floor2ClearCost = 60, bool hasBarbedWire = false)
            : this(balance, currentWave, isFloor2Cleared, waveClearBonus, floor2ClearCost,
                hasBarbedWire, false, false)
        {
        }

        public RunProgression(int balance, int currentWave, bool isFloor2Cleared,
            int waveClearBonus, int floor2ClearCost, bool hasBarbedWire,
            bool hasHiredFloor2Defender, bool isFloor2DefenderAssigned)
            : this(balance, currentWave, isFloor2Cleared, waveClearBonus, floor2ClearCost,
                hasBarbedWire, hasHiredFloor2Defender, isFloor2DefenderAssigned, new GeneratorPower())
        {
        }

        public RunProgression(int balance, int currentWave, bool isFloor2Cleared,
            int waveClearBonus, int floor2ClearCost, bool hasBarbedWire,
            bool hasHiredFloor2Defender, bool isFloor2DefenderAssigned, GeneratorPower generatorPower)
        {
            if (currentWave < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(currentWave));
            }

            if (waveClearBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(waveClearBonus));
            }

            if (floor2ClearCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(floor2ClearCost));
            }

            _wallet = new SupplyWallet(balance);
            _generatorPower = generatorPower ?? throw new ArgumentNullException(nameof(generatorPower));
            _floor2 = new ShelterRoomState(isFloor2Cleared);
            CurrentWave = currentWave;
            HasBarbedWire = hasBarbedWire;
            HasHiredFloor2Defender = isFloor2Cleared && hasHiredFloor2Defender;
            IsFloor2DefenderAssigned = HasHiredFloor2Defender && isFloor2DefenderAssigned;
            _waveClearBonus = waveClearBonus;
            _floor2ClearCost = floor2ClearCost;
        }

        public WaveState State => _attempt.State;
        public int Balance => _wallet.Balance;
        public int CurrentPower => _generatorPower.Current;
        public int MaxPower => _generatorPower.MaxCapacity;
        public int CurrentWave { get; private set; }
        public bool IsFloor2Cleared => _floor2.IsCleared;
        public bool IsFloor2Unlocked => CurrentWave > 1;
        public bool HasBarbedWire { get; private set; }
        public bool HasHiredFloor2Defender { get; private set; }
        public bool IsFloor2DefenderAssigned { get; private set; }

        public bool TryStartAttempt()
        {
            if (State == WaveState.Active)
            {
                return false;
            }

            _attempt = new WaveLifecycle();
            if (!_attempt.TryStart())
            {
                return false;
            }

            _generatorPower.ResetForWave();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (State == WaveState.Active)
            {
                _generatorPower.Tick(deltaTime);
            }
        }

        // The combat caller reports each kill once with the reward of that enemy.
        public bool TryCreditKill(int reward)
        {
            if (State != WaveState.Active || reward < 0)
            {
                return false;
            }

            _wallet.Deposit(reward);
            return true;
        }

        // The ability caller checks its ability-specific eligibility before spending.
        public bool TrySpendForAbility(int cost, bool isEligible)
        {
            return State == WaveState.Active && isEligible && _generatorPower.TrySpend(cost);
        }

        public bool TryResolveAttempt(bool spawningFinished, int livingEnemyCount, bool barricadeDestroyed)
        {
            // Validate both victory updates before the lifecycle commits the result.
            if (State == WaveState.Active && !barricadeDestroyed && spawningFinished && livingEnemyCount == 0
                && (CurrentWave == int.MaxValue || Balance > int.MaxValue - _waveClearBonus))
            {
                throw new OverflowException("The wave clear would exceed the supported progression range.");
            }

            if (!_attempt.TryResolve(spawningFinished, livingEnemyCount, barricadeDestroyed))
            {
                return false;
            }

            if (State == WaveState.Victory)
            {
                _wallet.Deposit(_waveClearBonus);
                CurrentWave++;
            }

            return true;
        }

        public bool TryClearFloor2()
        {
            return State != WaveState.Active && IsFloor2Unlocked && !IsFloor2Cleared
                && _wallet.TrySpend(_floor2ClearCost) && _floor2.TryClear();
        }

        public bool TryHireFloor2Defender(int cost)
        {
            if (State == WaveState.Active || !IsFloor2Cleared || HasHiredFloor2Defender
                || cost <= 0 || !_wallet.TrySpend(cost))
            {
                return false;
            }

            HasHiredFloor2Defender = true;
            return true;
        }

        public bool TryAssignFloor2Defender()
        {
            if (State == WaveState.Active || !HasHiredFloor2Defender || IsFloor2DefenderAssigned)
            {
                return false;
            }

            IsFloor2DefenderAssigned = true;
            return true;
        }

        public bool TryBuyBarbedWire(int cost)
        {
            if (State == WaveState.Active || HasBarbedWire || cost <= 0 || !_wallet.TrySpend(cost))
            {
                return false;
            }

            HasBarbedWire = true;
            return true;
        }
    }
}
