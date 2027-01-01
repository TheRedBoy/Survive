using System;
using Survive.Shelter;
using Survive.Persistence;

namespace Survive.Waves
{
    public sealed class RunProgression
    {
        private const string BarbedWire = "barbed-wire-01";
        private const string SecondPost = "front-2";
        public const string SecondDefender = "defender-02";
        private readonly CampaignProgress _campaign;
        private readonly ShelterOperations _operations;
        private readonly GeneratorPower _generatorPower;
        private readonly int _waveClearBonus;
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
            : this(new ProgressSnapshot(balance, currentWave, isFloor2Cleared ? new[] { "floor-2" } :
                    Array.Empty<string>(), hasBarbedWire, isFloor2Cleared && hasHiredFloor2Defender,
                    isFloor2Cleared && hasHiredFloor2Defender && isFloor2DefenderAssigned),
                ShelterRules.Kaj(floor2ClearCost >= 0 ? floor2ClearCost :
                    throw new ArgumentOutOfRangeException(nameof(floor2ClearCost))), waveClearBonus, generatorPower)
        {
        }

        public RunProgression(ProgressSnapshot saved, ShelterRules rules, int waveClearBonus,
            GeneratorPower generatorPower)
        {
            if (waveClearBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(waveClearBonus));

            _campaign = new CampaignProgress(saved, rules);
            _operations = new ShelterOperations(_campaign);
            _generatorPower = generatorPower ?? throw new ArgumentNullException(nameof(generatorPower));
            Abilities = new NightAbilities(this);
            CurrentWave = saved.CurrentWave;
            _waveClearBonus = waveClearBonus;
            if (rules.BarricadeTiers.Count == 0 && HasBarbedWire)
                BarricadeLevel = 2;
            while (NextBarricadeTier != null && _campaign.HasUpgrade(NextBarricadeTier.Id))
                BarricadeLevel++;
        }

        public NightAbilities Abilities { get; }
        public ShelterState Shelter => _campaign.Shelter;
        public ProgressSnapshot CreateSnapshot() => _campaign.Snapshot(CurrentWave);

        public WaveState State => _attempt.State;
        public int Balance => _campaign.Wallet.Balance;
        public int CurrentPower => _generatorPower.Current;
        public int MaxPower => _generatorPower.MaxCapacity;
        public int CurrentWave { get; private set; }
        public bool IsFloor2Cleared => Shelter.GetSlot(SecondPost)?.IsCleared == true;
        public bool IsFloor2Unlocked => CurrentWave >= Shelter.GetSlot(SecondPost)?.Definition.UnlockWave;
        public bool HasBarbedWire => _campaign.HasUpgrade(BarbedWire);
        public int BarricadeLevel { get; private set; } = 1;
        public BarricadeTierRules CurrentBarricadeTier => Shelter.Rules.BarricadeTiers.Count == 0
            ? null : Shelter.Rules.BarricadeTiers[BarricadeLevel - 1];
        public BarricadeTierRules NextBarricadeTier => BarricadeLevel < Shelter.Rules.BarricadeTiers.Count
            ? Shelter.Rules.BarricadeTiers[BarricadeLevel] : null;
        public bool CanUpgradeBarricade => State != WaveState.Active && NextBarricadeTier != null &&
            Balance >= NextBarricadeTier.Cost;
        public bool HasHero(string id) => _campaign.Roster.Contains(id);
        public bool HasHiredFloor2Defender => HasHero(SecondDefender);
        public bool IsFloor2DefenderAssigned => Shelter.GetSlot(SecondPost)?.DefenderId != null;
        public bool IsSecondDefenderAvailable => HasHiredFloor2Defender && !_operations.IsAssigned(SecondDefender);

        public bool IsBlueprintUnlocked(string id) => _campaign.Blueprints.IsUnlocked(id);
        public bool TryUnlockBlueprint(string id) => _campaign.Blueprints.TryUnlock(id);

        public bool CanStartWave
        {
            get
            {
                if (State == WaveState.Active) return false;
                for (int i = 0; i < Shelter.Slots.Count; i++)
                {
                    var slot = Shelter.Slots[i];
                    if (slot.CanAssignDefender && slot.DefenderId != null) return true;
                }
                return false;
            }
        }

        public bool TryStartAttempt()
        {
            if (!CanStartWave)
            {
                return false;
            }

            _attempt = new WaveLifecycle();
            if (!_attempt.TryStart())
            {
                return false;
            }

            _generatorPower.ResetForWave();
            Abilities.Reset();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (State == WaveState.Active)
            {
                _generatorPower.Tick(deltaTime);
                Abilities.Tick(deltaTime);
            }
        }

        // The combat caller reports each kill once with the reward of that enemy.
        public bool TryCreditKill(int reward)
        {
            if (State != WaveState.Active || reward < 0)
            {
                return false;
            }

            _campaign.Wallet.Deposit(reward);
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

            Abilities.Reset();
            if (State == WaveState.Victory)
            {
                _campaign.Wallet.Deposit(_waveClearBonus);
                CurrentWave++;
            }

            return true;
        }

        public bool TryClearRoom(string slotId) =>
            State != WaveState.Active && _operations.TryClearRoom(slotId, CurrentWave);

        public bool TryBuild(string slotId, string blueprintId) =>
            State != WaveState.Active && _operations.TryBuild(slotId, blueprintId);

        public bool TryRetrofit(string slotId, string blueprintId) =>
            State != WaveState.Active && _operations.TryRetrofit(slotId, blueprintId);

        public bool TryDismantle(string slotId) =>
            State != WaveState.Active && _operations.TryDismantle(slotId);

        public bool TryHire(string heroId) =>
            State != WaveState.Active && _operations.TryHire(heroId);

        public bool CanPlaceDefender(string slotId, string heroId) =>
            State != WaveState.Active && _operations.CanPlaceDefender(slotId, heroId);

        public bool TryPlaceDefender(string slotId, string heroId) =>
            State != WaveState.Active && _operations.TryPlaceDefender(slotId, heroId);

        public bool TryAssignDefender(string slotId, string heroId, bool reassign = false) =>
            State != WaveState.Active && _operations.TryAssignDefender(slotId, heroId, reassign);

        public bool TryAssignSpecialist(string slotId, string heroId, bool reassign = false) =>
            State != WaveState.Active && _operations.TryAssignSpecialist(slotId, heroId, reassign);

        public bool TryClearFloor2() => TryClearRoom(SecondPost);

        public bool TryHireFloor2Defender(int cost) =>
            State != WaveState.Active && IsFloor2Cleared && _operations.TryHire(SecondDefender, cost);

        public bool TryAssignFloor2Defender() => TryAssignDefender(SecondPost, SecondDefender);

        public bool TryUpgradeBarricade()
        {
            var next = NextBarricadeTier;
            if (next == null || State == WaveState.Active || !_campaign.Wallet.TrySpend(next.Cost))
                return false;

            _campaign.AddUpgrade(next.Id);
            BarricadeLevel++;
            return true;
        }

        public bool TryBuyBarbedWire(int cost)
        {
            if (CurrentBarricadeTier != null)
                return NextBarricadeTier?.Id == BarbedWire && cost == NextBarricadeTier.Cost && TryUpgradeBarricade();

            if (State == WaveState.Active || HasBarbedWire || cost <= 0 || !_campaign.Wallet.TrySpend(cost))
            {
                return false;
            }

            _campaign.AddUpgrade(BarbedWire);
            BarricadeLevel = 2;
            return true;
        }
    }
}
