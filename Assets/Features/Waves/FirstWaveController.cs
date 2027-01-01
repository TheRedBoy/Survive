using System;
using System.Linq;
using System.IO;
using Survive.Persistence;
using Survive.Shelter;
using UnityEngine;

namespace Survive.Waves
{
    [DisallowMultipleComponent]
    public sealed class FirstWaveController : MonoBehaviour
    {
        [SerializeField] private FirstWaveCombat _combat;
        [SerializeField] private Camera _camera;
        private RoomSlotView _clearableRoom;
        [SerializeField] private ShelterPresentationCatalog _presentation;
        [SerializeField] private ShelterShellView _shell;
        public ShelterShellView Shell => _shell;
        [SerializeField, Min(0)] private int _initialSupplies;
        [SerializeField, Tooltip("Use temporary progress and let the design UI handle input.")] private bool _designPreview;
        [SerializeField, Min(0)] private int _previewCoins = 125;
        [SerializeField, Min(1)] private int _previewWave = 2;
        private int _roomClearCost;
        private int _floor2DefenderCost;
        [SerializeField, Min(0)] private int _waveClearBonus = 25;
        [SerializeField, Min(1)] private int _generatorCapacity = 100;
        [SerializeField, Min(0)] private int _generatorStartingCharge = 25;
        [SerializeField, Min(0)] private float _generatorFillRatePerSecond = 8f;
        [SerializeField, Min(1), Tooltip("Generator power per emergency repair")] private int _repairCost = 20;
        [SerializeField, Min(1)] private int _repairAmount = 25;
        [SerializeField, Min(0)] private float _repairCooldown = 12f;
        [SerializeField, Min(0)] private float _spotlightCooldown = 10f;
        [SerializeField, Min(.1f)] private float _spotlightRadius = 2.2f;
        [SerializeField, Min(1)] private int _barbedWireCost = 100;
        [SerializeField, Min(1)] private int _barbedWireHealthBonus = 25;
        [SerializeField] private BarricadePresentation _barricadeVisual;
        public Rect RoomBounds(int index) => _shell.Rooms[index].WorldBounds;

        private const string Floor2Id = "front-2";
#if UNITY_EDITOR
        public static string SaveDirectoryOverride { get; set; }
        public const string PlannerWaveKey = "Survive.Planner.TestWave";
        public const string PlannerNightKey = "Survive.Planner.EntireNight";

        private void Start()
        {
            if (!_designPreview && _writer == null && _canPlay)
                TryStartWave();
        }
#endif
        private RunProgression _progression;
        [SerializeField, Min(0.1f)] private float _waveBreakSeconds = 3f;
        private int _previewSingleWave;
        private int _firstWave;
        private float _breakRemaining;
        public int WaveInNight { get; private set; } = 1;
        public int WavesTonight { get; private set; } = 1;
        public int BreakSeconds => Mathf.CeilToInt(_breakRemaining);
        [SerializeField, Min(0.1f)] private float _checkpointSeconds = 3f;
        private ProgressWriter _writer;
        private bool _canPlay = true;
        private string _loadMessage;
        private readonly ShelterHud _hud = new ShelterHud();

        public bool CanPlay => _canPlay;
        public bool SaveFailed => _writer?.Failed == true;
        public FirstWaveCombat Combat => _combat;
        public NightAbilities Abilities => _progression.Abilities;
        public float RepairCooldown => _repairCooldown;
        public float RepairRemaining => Abilities.RepairRemaining;
        public int SpotlightCost => _combat.Campaign.UvPowerCost;
        public float SpotlightRadius => _spotlightRadius;
        public float SpotlightCooldown => _spotlightCooldown;
        public float SpotlightRemaining => Abilities.SpotlightRemaining;
        public bool CanSpotlight => _canPlay && State == WaveState.Active && SpotlightRemaining <= 0
            && Abilities.ActiveRemaining <= 0 && CurrentPower >= SpotlightCost;
        internal bool ShowDefenderAction => State != WaveState.Active && IsRoomCleared && !IsFloor2DefenderAssigned
            && (!HasHiredFloor2Defender || _progression.IsSecondDefenderAvailable);
        internal int BarricadeHealth => CurrentHealth;
        internal int Floor2DefenderCost => _floor2DefenderCost;

        public bool IsDesignPreview => _designPreview;
        public bool CanStartWave => _canPlay && _progression.CanStartWave;
        public bool IsBlueprintUnlocked(string id) => _progression.IsBlueprintUnlocked(id);
        public ShelterState Shelter => _progression.Shelter;
        public ShelterRules Rules => Shelter.Rules;
        public int CurrentHealth => _combat.Barricade.CurrentHealth;
        public int MaxHealth => _combat.Barricade.MaxHealth;
        public int RepairCost => _repairCost;
        public int RepairAmount => _repairAmount;
        public int BarbedWireCost => _barbedWireCost;
        public int BarbedWireHealthBonus => _barbedWireHealthBonus;
        public int MaxPower => _progression.MaxPower;
        public WaveState State => _progression.State;
        public int Balance => _progression.Balance;
        public int CurrentPower => _progression.CurrentPower;
        // Existing saves and unlock rules count completed defense attempts, now entire nights.
        public int CurrentNight => _progression.CurrentWave;
        public int CurrentWave => CurrentNight;
        public bool IsRoomCleared => _progression.IsFloor2Cleared;
        public bool HasBarbedWire => _progression.HasBarbedWire;
        public bool HasHiredFloor2Defender => _progression.HasHiredFloor2Defender;
        public bool IsFloor2DefenderAssigned => _progression.IsFloor2DefenderAssigned;
        internal bool CanHireFloor2Defender => _canPlay && State != WaveState.Active && IsRoomCleared
            && !HasHiredFloor2Defender && _floor2DefenderCost > 0 && Balance >= _floor2DefenderCost;
        private bool CanTapRoom => _canPlay && State != WaveState.Active && _progression.IsFloor2Unlocked && !IsRoomCleared;
        public bool CanRepair => _canPlay && State == WaveState.Active && _repairCost > 0
            && RepairRemaining <= 0 && _repairAmount > 0 && CurrentPower >= _repairCost && _combat.Barricade.CanRepair;
        public bool CanBuyBarbedWire => _canPlay && State != WaveState.Active && !HasBarbedWire
            && _barbedWireCost > 0 && _barbedWireHealthBonus > 0 && Balance >= _barbedWireCost;

        public string StatusText
        {
            get
            {
                string heading = State switch
                {
                    WaveState.Active => $"Night {CurrentNight}  |  Wave {WaveInNight}/{WavesTonight}",
                    WaveState.Victory => $"Night {CurrentNight - 1} cleared  |  Next night {CurrentNight}",
                    WaveState.Defeat => $"Night {CurrentNight} defeated",
                    _ => $"Night {CurrentNight} ready"
                };
                string status = $"{heading}\nBarricade {_combat.Barricade.CurrentHealth}/{_combat.Barricade.MaxHealth}  |  Coins {Balance}";

                if (State == WaveState.Active)
                {
                    status += $"\nGenerator Power {CurrentPower}/{_progression.MaxPower}";
                }
                else if (IsRoomCleared)
                {
                    status += IsFloor2DefenderAssigned ? "\nFloor 2 defended"
                        : HasHiredFloor2Defender ? "\nDefender hired, post vacant" : "\nFloor 2 cleared";
                }
                else if (CanTapRoom)
                {
                    status += Balance >= _roomClearCost
                        ? $"\nTap Floor 2 to clear ({_roomClearCost} coins)"
                        : $"\nFloor 2 requires {_roomClearCost} coins";
                }

                if (HasBarbedWire)
                {
                    status += "\nBarbed Wire installed";
                }

                return _writer?.Failed == true ? status + "\nSave failed. Retrying…"
                    : status + _loadMessage;
            }
        }

        private void Awake()
        {
            ShelterRules rules = _presentation.Shelter.CreateRules();
            int previewWave = _designPreview ? _previewWave : 0;
#if UNITY_EDITOR
            // Planner sessions keep the full night HUD, but never open the campaign store.
            if (!_designPreview)
            {
                int selected = UnityEditor.SessionState.GetInt(PlannerWaveKey, 0);
                if (selected > 0)
                {
                    var position = _combat.Campaign.Position(selected);
                    previewWave = position.Night;
                    if (!UnityEditor.SessionState.GetBool(PlannerNightKey, false))
                        _previewSingleWave = position.Wave;
                }
            }
#endif
            ProgressSnapshot saved = previewWave > 0 ? CreatePreview(rules, previewWave) : LoadCampaign(rules);
            // Legacy first-wave shortcuts are optional on other shelter layouts.
            _clearableRoom = _shell.Rooms.SingleOrDefault(room => room.SlotId == Floor2Id);
            _roomClearCost = rules.Slots.SingleOrDefault(slot => slot.Id == Floor2Id)?.ClearCost ?? 0;
            _floor2DefenderCost = rules.Heroes.SingleOrDefault(hero => hero.Id == RunProgression.SecondDefender)?.HireCost ?? 0;
            _progression = new RunProgression(saved, rules, _waveClearBonus,
                new GeneratorPower(_generatorCapacity, _generatorStartingCharge, _generatorFillRatePerSecond));
            _combat.Abilities = Abilities;
            BindPosts();
            if (_progression.Shelter.ReleasedDefenderOnLoad)
                _loadMessage = "\nUpper post offline. Defender returned to roster.";
            ApplyRoomVisuals();
            ApplyBarbedWire();
            if (HasBarbedWire)
            {
                _combat.Barricade.RestoreFullHealth();
            }
            _combat.EnemyKilled += CreditKill;
        }

        private ProgressSnapshot CreatePreview(ShelterRules rules, int wave)
        {
            var start = rules.CreateStartingSnapshot(_previewCoins);
            return new ProgressSnapshot(start.WalletBalance, wave, start.ShelterId, start.Slots,
                start.HeroIds, start.BlueprintIds, start.UpgradeIds, start.UnknownRoomIds);
        }

        private ProgressSnapshot LoadCampaign(ShelterRules rules)
        {
            string directory = Application.persistentDataPath;
#if UNITY_EDITOR
            directory = SaveDirectoryOverride ?? directory;
#endif
            var store = new ProgressStore(directory, new CampaignValidator(rules).IsValid);
            ProgressSnapshot saved = null;
            try
            {
                ProgressLoadStatus status = store.Load(out saved);
                if (status == ProgressLoadStatus.UnsupportedVersion)
                {
                    _canPlay = false;
                    _loadMessage = "\nSave version unsupported.";
                }
                else if (status == ProgressLoadStatus.Corrupt)
                {
                    _canPlay = false;
                    _loadMessage = "\nSave needs recovery. Progress preserved.";
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                _canPlay = false;
                _loadMessage = "\nCould not read the save.";
                Debug.LogWarning(exception.Message, this);
            }

            _writer = new ProgressWriter(() => store.Save(_progression.CreateSnapshot()), _checkpointSeconds);
            _writer.WriteFailed += message => Debug.LogWarning(message, this);
            return saved ?? rules.CreateStartingSnapshot(_initialSupplies);
        }

        private void OnDestroy()
        {
            _combat.EnemyKilled -= CreditKill;
            FlushPendingProgress();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                FlushPendingProgress();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                FlushPendingProgress();
        }

        private void OnApplicationQuit() => FlushPendingProgress();

        private void FlushPendingProgress()
        {
            if (_writer?.Pending == true)
                SaveProgress();
        }

        // A valid unstaffed save must be recoverable.
        public bool TryRestoreStartingDefender()
        {
            if (!_canPlay || State == WaveState.Active || CanStartWave) return false;
            foreach (var slot in Shelter.Slots)
            {
                string hero = slot.Definition.StartingDefender;
                if (hero == null || !_progression.TryAssignDefender(slot.Definition.Id, hero, reassign: true))
                    continue;

                BindPosts();
                return CommitRoomChange();
            }
            return false;
        }

        public bool TryStartWave()
        {
            var campaign = _combat.Campaign;
            if (!_canPlay || !campaign || !CanStartWave || campaign.ValidationError() != null)
                return false;
            if (!_progression.TryStartAttempt()) return false;
            _firstWave = campaign.FirstWaveOfNight(CurrentNight);
            WavesTonight = campaign.CountForNight(CurrentNight);
            WaveInNight = Mathf.Max(1, _previewSingleWave);
            _breakRemaining = 0;
            _combat.ContinueAfterClear = _previewSingleWave == 0 && WaveInNight < WavesTonight;
            _combat.BeginWave(_firstWave + (WaveInNight - 1));
            return true;
        }

        private void Update()
        {
            // Use the active time left before the ability clock advances and resolve UV kills this frame.
            _combat.ApplySpotlightDamage(Time.deltaTime);
            bool destroyed = _combat.Barricade.IsDestroyed;
            if (State == WaveState.Active && !destroyed && _combat.ContinueAfterClear &&
                _combat.SpawningFinished && _combat.LivingEnemyCount == 0)
            {
                if (_breakRemaining <= 0) _breakRemaining = Mathf.Max(0.1f, _waveBreakSeconds);
                _breakRemaining = Mathf.Max(0, _breakRemaining - Time.deltaTime);
                if (_breakRemaining <= 0)
                {
                    WaveInNight++;
                    _combat.ContinueAfterClear = WaveInNight < WavesTonight;
                    _combat.ContinueWave(_firstWave + (WaveInNight - 1));
                }
            }
            else if (_progression.TryResolveAttempt(_combat.SpawningFinished, _combat.LivingEnemyCount, destroyed))
            {
                _breakRemaining = 0;
                _combat.Stop();
                if (State == WaveState.Victory)
                {
                    _previewSingleWave = 0;
                    SaveProgress();
                }
                else
                    FlushPendingProgress();
            }

            _progression.Tick(Time.deltaTime);

            if (_writer?.IsDue(Time.unscaledTime) == true)
            {
                SaveProgress();
            }
        }

        private void CreditKill(int reward)
        {
            if (_progression.TryCreditKill(reward) && reward > 0)
                _writer?.MarkDirty(Time.unscaledTime);
        }

        public bool TrySpendForAbility(int cost, bool isEligible)
        {
            return _progression.TrySpendForAbility(cost, isEligible);
        }

        public bool TrySpotlight(float x)
        {
            if (!CanSpotlight) return false;
            var campaign = _combat.Campaign;
            if (!Abilities.TrySpotlight(x, campaign.UvPowerCost, campaign.UvDuration, _spotlightCooldown,
                    _spotlightRadius, campaign.UvSlowPercent / 100f, campaign.UvDamagePerSecond)) return false;
            if (_shell) _shell.SignalCommand();
            return true;
        }

        public bool TryEmergencyRepair()
        {
            if (!Abilities.TryRepair(CanRepair, _repairCost, _repairCooldown))
            {
                return false;
            }

            // Eligibility and repair run synchronously, with no barricade changes between them.
            bool repaired = _combat.Barricade.TryRepair(_repairAmount);
            Debug.Assert(repaired);
            if (repaired && _shell) _shell.SignalCommand();
            return repaired;
        }

        public bool TryBuyBarbedWire()
        {
            if (!CanBuyBarbedWire || !_progression.TryBuyBarbedWire(_barbedWireCost))
            {
                return false;
            }

            ApplyBarbedWire();
            SaveProgress();
            return true;
        }

        private void ApplyBarbedWire()
        {
            _combat.Barricade.SetMaxHealthBonus(HasBarbedWire ? _barbedWireHealthBonus : 0);
            _barricadeVisual?.ShowUpgrade(HasBarbedWire);
        }

        public bool IsRoomTap(Vector2 screenPosition) =>
            _clearableRoom && RoomInteraction.IsRoomTap(_camera, _clearableRoom.transform, _clearableRoom.LocalBounds, screenPosition);

        public bool TryClearRoomAt(Vector2 screenPosition)
        {
            return !_hud.Contains(screenPosition) && IsRoomTap(screenPosition) && TryClearRoom();
        }

        public bool TryClearRoom()
        {
            if (!CanTapRoom || !_progression.TryClearFloor2())
            {
                return false;
            }

            return CommitRoomChange();
        }

        public bool HasUsableBalcony(string slotId) => _progression.Shelter.GetSlot(slotId)?.HasUsableBalcony == true;
        public string GetBlueprintId(string slotId) => _progression.Shelter.GetSlot(slotId)?.BlueprintId;

        public bool TryClearSlot(string id) =>
            _canPlay && _progression.TryClearRoom(id) && CommitRoomChange();

        public bool TryDismantle(string id) =>
            _canPlay && _progression.TryDismantle(id) && CommitRoomChange();

        public bool HasHero(string id) => _progression.HasHero(id);
        public bool TryHireHero(string heroId) => Hire(heroId);

        private bool Hire(string heroId)
        {
            if (!_canPlay || !_progression.TryHire(heroId)) return false;
            SaveProgress();
            return true;
        }

        public bool CanPlaceDefender(string slotId, string heroId) =>
            _canPlay && _progression.CanPlaceDefender(slotId, heroId);

        public bool TryPlaceDefender(string slotId, string heroId)
        {
            if (!_canPlay || !_progression.TryPlaceDefender(slotId, heroId))
                return false;

            BindPosts();
            return CommitRoomChange();
        }

        public bool TryAssignHero(string id, string heroId, bool specialist)
        {
            if (!_canPlay || State == WaveState.Active)
                return false;

            bool assigned = specialist
                ? _progression.TryAssignSpecialist(id, heroId, reassign: true)
                : _progression.TryAssignDefender(id, heroId, reassign: true);
            if (!assigned)
                return false;

            BindPosts();
            return CommitRoomChange();
        }

        public bool TryBuild(string slotId, string blueprintId) =>
            _canPlay && _progression.TryBuild(slotId, blueprintId) && CommitRoomChange();

        public bool TryRetrofit(string slotId, string blueprintId) =>
            _canPlay && _progression.TryRetrofit(slotId, blueprintId) && CommitRoomChange();

        private bool CommitRoomChange()
        {
            ApplyRoomVisuals();
            SaveProgress();
            return true;
        }

        public bool TryHireFloor2Defender() => CanHireFloor2Defender && Hire(RunProgression.SecondDefender);

        public bool TryAssignFloor2Defender()
        {
            if (!_canPlay || !_progression.TryAssignFloor2Defender())
            {
                return false;
            }

            BindPosts();
            SaveProgress();
            return true;
        }

        private void BindPosts()
        {
            _combat.ConfigurePosts(_progression.Shelter, _presentation, _shell.Rooms);
        }

        private void ApplyRoomVisuals()
        {
            foreach (RoomSlotView room in _shell.Rooms)
                room.Refresh(_progression.Shelter.GetSlot(room.SlotId));
        }

        private void SaveProgress()
        {
            if (_writer == null)
                return;

            _writer.SaveNow(Time.unscaledTime);
            if (!_writer.Failed)
                _loadMessage = null;
            _hud.Invalidate();
        }

    }
}
