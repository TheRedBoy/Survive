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
        [SerializeField] private Transform _roomTapOrigin;
        [SerializeField] private Rect _roomTapArea = new Rect(-7.04f, 0.13f, 5.61f, 1.52f);
        [SerializeField] private ShelterDefinition _definition;
        [SerializeField] private RoomSlotView[] _rooms;
        [SerializeField, Min(0)] private int _initialSupplies;
        private int _roomClearCost;
        private int _floor2DefenderCost;
        [SerializeField, Min(0)] private int _waveClearBonus = 25;
        [SerializeField, Min(1)] private int _generatorCapacity = 100;
        [SerializeField, Min(0)] private int _generatorStartingCharge = 25;
        [SerializeField, Min(0)] private float _generatorFillRatePerSecond = 8f;
        [SerializeField, Min(1), Tooltip("Generator power per emergency repair")] private int _repairCost = 20;
        [SerializeField, Min(1)] private int _repairAmount = 25;
        [SerializeField, Min(1)] private int _barbedWireCost = 100;
        [SerializeField, Min(1)] private int _barbedWireHealthBonus = 25;
        [SerializeField] private SpriteRenderer _baseBarricadeVisual;
        [SerializeField] private SpriteRenderer _upgradedBarricadeVisual;

        private const string Floor2Id = "front-2";
#if UNITY_EDITOR
        public static string SaveDirectoryOverride { get; set; }
        // Legacy scene tests inspect the second post directly.
        private GameObject[] _roomRubble;
#endif
        private RunProgression _progression;
        private ProgressStore _store;
        private bool _canPlay = true;
        private bool _savePending;
        private float _nextSaveRetry;
        private string _loadMessage;
        private GUIStyle _statusStyle;
        private GUIStyle _buttonStyle;
        private readonly GUIContent _statusContent = new GUIContent();
        private readonly GUIContent _repairContent = new GUIContent();
        private readonly GUIContent _barbedWireContent = new GUIContent();
        private readonly GUIContent _hireContent = new GUIContent();
        private readonly GUIContent _assignContent = new GUIContent("Assign to Floor 2");
        private int _displayedHireCost = int.MinValue;
        private int _displayedRepairCost = int.MinValue;
        private int _displayedBarbedWireCost = int.MinValue;
        private WaveState _displayedState;
        private int _displayedHealth = -1;
        private int _displayedBalance = -1;
        private int _displayedPower = -1;
        private bool _refreshStatus = true;
        private Rect _hudArea;

        public WaveState State => _progression.State;
        public int Balance => _progression.Balance;
        public int CurrentPower => _progression.CurrentPower;
        public int CurrentWave => _progression.CurrentWave;
        public bool IsRoomCleared => _progression.IsFloor2Cleared;
        public bool HasBarbedWire => _progression.HasBarbedWire;
        public bool HasHiredFloor2Defender => _progression.HasHiredFloor2Defender;
        public bool IsFloor2DefenderAssigned => _progression.IsFloor2DefenderAssigned;
        private bool CanHireFloor2Defender => _canPlay && State != WaveState.Active && IsRoomCleared
            && !HasHiredFloor2Defender && _floor2DefenderCost > 0 && Balance >= _floor2DefenderCost;
        private bool CanTapRoom => _canPlay && State != WaveState.Active && _progression.IsFloor2Unlocked && !IsRoomCleared;
        private bool CanRepair => _canPlay && State == WaveState.Active && _repairCost > 0
            && _repairAmount > 0 && CurrentPower >= _repairCost && _combat.Barricade.CanRepair;
        private bool CanBuyBarbedWire => _canPlay && State != WaveState.Active && !HasBarbedWire
            && _barbedWireCost > 0 && _barbedWireHealthBonus > 0 && Balance >= _barbedWireCost;

        public string StatusText
        {
            get
            {
                string heading = State switch
                {
                    WaveState.Active => $"Wave {CurrentWave} in progress",
                    WaveState.Victory => $"Wave {CurrentWave - 1} cleared  |  Next wave {CurrentWave}",
                    WaveState.Defeat => $"Wave {CurrentWave} defeated",
                    _ => $"Wave {CurrentWave} ready"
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

                return _savePending ? status + "\nSave failed. Retrying…"
                    : status + _loadMessage;
            }
        }

        private void Awake()
        {
            ShelterRules rules = _definition.CreateRules();
            string directory = Application.persistentDataPath;
#if UNITY_EDITOR
            directory = SaveDirectoryOverride ?? directory;
#endif
            _store = new ProgressStore(directory, new CampaignValidator(rules).IsValid);
            ProgressSnapshot saved = null;
            try
            {
                ProgressLoadStatus status = _store.Load(out saved);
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

            _roomClearCost = rules.Slots.Single(slot => slot.Id == Floor2Id).ClearCost;
            _floor2DefenderCost = rules.Heroes.Single(hero => hero.Id == "defender-02").HireCost;
#if UNITY_EDITOR
            _roomRubble = _rooms.Single(room => room.SlotId == Floor2Id).Rubble;
#endif
            _progression = new RunProgression(saved ?? rules.CreateStartingSnapshot(_initialSupplies), rules, _waveClearBonus,
                new GeneratorPower(_generatorCapacity, _generatorStartingCharge, _generatorFillRatePerSecond));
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

        private void OnDestroy()
        {
            _combat.EnemyKilled -= CreditKill;
        }

        public bool TryStartWave()
        {
            if (!_canPlay || !_progression.TryStartAttempt())
            {
                return false;
            }

            _combat.BeginWave(CurrentWave);
            return true;
        }

        private void Update()
        {
            if (_progression.TryResolveAttempt(_combat.SpawningFinished, _combat.LivingEnemyCount, _combat.Barricade.IsDestroyed))
            {
                _combat.Stop();
                if (State == WaveState.Victory)
                {
                    SaveProgress();
                }
            }

            _progression.Tick(Time.deltaTime);
            if (CanTapRoom)
            {
                ReadRoomTap();
            }

            if (_savePending && Time.unscaledTime >= _nextSaveRetry)
            {
                SaveProgress();
            }
        }

        private void CreditKill(int reward)
        {
            if (_progression.TryCreditKill(reward) && reward > 0)
            {
                SaveProgress();
            }
        }

        public bool TrySpendForAbility(int cost, bool isEligible)
        {
            return _progression.TrySpendForAbility(cost, isEligible);
        }

        public bool TryEmergencyRepair()
        {
            if (!TrySpendForAbility(_repairCost, CanRepair))
            {
                return false;
            }

            // Eligibility and repair run synchronously, with no barricade changes between them.
            bool repaired = _combat.Barricade.TryRepair(_repairAmount);
            Debug.Assert(repaired);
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
            _refreshStatus = true;
            return true;
        }

        private void ApplyBarbedWire()
        {
            _combat.Barricade.SetMaxHealthBonus(HasBarbedWire ? _barbedWireHealthBonus : 0);
            if (_baseBarricadeVisual != null)
            {
                _baseBarricadeVisual.enabled = !HasBarbedWire;
            }
            if (_upgradedBarricadeVisual != null)
            {
                _upgradedBarricadeVisual.enabled = HasBarbedWire;
            }
        }

        public bool IsRoomTap(Vector2 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            Plane roomPlane = new Plane(_roomTapOrigin.forward, _roomTapOrigin.position);
            return roomPlane.Raycast(ray, out float distance)
                && _roomTapArea.Contains(_roomTapOrigin.InverseTransformPoint(ray.GetPoint(distance)));
        }

        public bool TryClearRoomAt(Vector2 screenPosition)
        {
            return !IsHudTap(screenPosition) && IsRoomTap(screenPosition) && TryClearRoom();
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

        public bool TryBuild(string slotId, string blueprintId) =>
            _canPlay && _progression.TryBuild(slotId, blueprintId) && CommitRoomChange();

        public bool TryRetrofit(string slotId, string blueprintId) =>
            _canPlay && _progression.TryRetrofit(slotId, blueprintId) && CommitRoomChange();

        private bool CommitRoomChange()
        {
            ApplyRoomVisuals();
            SaveProgress();
            _refreshStatus = true;
            return true;
        }

        public bool TryHireFloor2Defender()
        {
            if (!CanHireFloor2Defender || !_progression.TryHireFloor2Defender(_floor2DefenderCost))
            {
                return false;
            }

            SaveProgress();
            _refreshStatus = true;
            return true;
        }

        public bool TryAssignFloor2Defender()
        {
            if (!_canPlay || !_progression.TryAssignFloor2Defender())
            {
                return false;
            }

            BindPosts();
            SaveProgress();
            _refreshStatus = true;
            return true;
        }

        private void BindPosts()
        {
            _combat.ConfigurePosts(_progression.Shelter.GetSlot("front-1").DefenderId,
                _progression.Shelter.GetSlot(Floor2Id).DefenderId);
        }

        private void ApplyRoomVisuals()
        {
            foreach (RoomSlotView room in _rooms)
                room.Refresh(_progression.Shelter.GetSlot(room.SlotId));
        }

        private void SaveProgress()
        {
            try
            {
                _store.Save(_progression.CreateSnapshot());
                _refreshStatus |= _savePending || _loadMessage != null;
                _savePending = false;
                _loadMessage = null;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is InvalidOperationException)
            {
                if (!_savePending)
                {
                    Debug.LogWarning(exception.Message, this);
                    _refreshStatus = true;
                }
                _savePending = true;
                _nextSaveRetry = Time.unscaledTime + 2f;
            }
        }

        private void ReadRoomTap()
        {
            int touchCount = Input.touchCount;
            for (int i = 0; i < touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && TryClearRoomAt(touch.position))
                {
                    return;
                }
            }

            if (touchCount == 0 && Input.GetMouseButtonDown(0))
            {
                TryClearRoomAt(Input.mousePosition);
            }
        }

        private bool IsHudTap(Vector2 screenPosition)
        {
            return _hudArea.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
        }

        private void RefreshHudContent()
        {
            int health = _combat.Barricade.CurrentHealth;
            int balance = Balance;
            if (_refreshStatus || State != _displayedState || health != _displayedHealth
                || balance != _displayedBalance || CurrentPower != _displayedPower)
            {
                _statusContent.text = StatusText;
                _displayedState = State;
                _displayedHealth = health;
                _displayedBalance = balance;
                _displayedPower = CurrentPower;
                _refreshStatus = false;
            }

            if (State == WaveState.Active && _displayedRepairCost != _repairCost)
            {
                _displayedRepairCost = _repairCost;
                _repairContent.text = $"Emergency Repair ({_repairCost} power)";
            }
        }

        private void OnGUI()
        {
            if (_statusStyle == null)
            {
                _statusStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
                _statusStyle.padding = new RectOffset(12, 12, 8, 8);
                _statusStyle.normal.textColor = Color.white;
                _buttonStyle = new GUIStyle(GUI.skin.button);
            }

            RefreshHudContent();

            int fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 34f), 12, 48);
            _statusStyle.fontSize = fontSize;
            _buttonStyle.fontSize = fontSize;
            Vector2 size = _statusStyle.CalcSize(_statusContent);
            Rect safeArea = Screen.safeArea;
            const float margin = 10f;
            var statusRect = new Rect(safeArea.xMax - size.x - margin, Screen.height - safeArea.yMax + margin,
                size.x, size.y);
            _hudArea = statusRect;
            GUI.Box(statusRect, _statusContent, _statusStyle);

            if (_canPlay)
            {
                bool active = State == WaveState.Active;
                bool showBarbedWire = !active && !HasBarbedWire;
                bool showDefenderAction = !active && IsRoomCleared && !IsFloor2DefenderAssigned
                    && (!HasHiredFloor2Defender || _progression.IsSecondDefenderAvailable);
                if (showDefenderAction && _displayedHireCost != _floor2DefenderCost)
                {
                    _displayedHireCost = _floor2DefenderCost;
                    _hireContent.text = $"Hire defender ({_floor2DefenderCost} coins)";
                }
                GUIContent defenderAction = HasHiredFloor2Defender ? _assignContent : _hireContent;
                if (showBarbedWire && _displayedBarbedWireCost != _barbedWireCost)
                {
                    _displayedBarbedWireCost = _barbedWireCost;
                    _barbedWireContent.text = $"Barbed Wire ({_barbedWireCost} coins)";
                }

                string action = State switch
                {
                    WaveState.Victory => "Next Wave",
                    WaveState.Defeat => "Retry",
                    _ => "Start"
                };
                float width = active ? Mathf.Max(size.x, _buttonStyle.CalcSize(_repairContent).x) : size.x;
                if (showBarbedWire)
                {
                    width = Mathf.Max(width, _buttonStyle.CalcSize(_barbedWireContent).x);
                }
                if (showDefenderAction)
                {
                    width = Mathf.Max(width, _buttonStyle.CalcSize(defenderAction).x);
                }
                var button = new Rect(statusRect.xMax - width, statusRect.yMax + margin, width,
                    Mathf.Max(44f, fontSize * 2f));
                var wireButton = new Rect(button.xMin, button.yMax + margin, button.width, button.height);
                var defenderButton = showBarbedWire
                    ? new Rect(wireButton.xMin, wireButton.yMax + margin, wireButton.width, wireButton.height)
                    : wireButton;
                _hudArea = Rect.MinMaxRect(button.xMin, statusRect.yMin, statusRect.xMax,
                    showDefenderAction ? defenderButton.yMax : showBarbedWire ? wireButton.yMax : button.yMax);
                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && (!active || CanRepair);
                bool pressed = active ? GUI.Button(button, _repairContent, _buttonStyle)
                    : GUI.Button(button, action, _buttonStyle);
                GUI.enabled = wasEnabled;
                if (pressed && active)
                {
                    TryEmergencyRepair();
                }
                else if (pressed)
                {
                    TryStartWave();
                }

                if (showBarbedWire)
                {
                    GUI.enabled = wasEnabled && CanBuyBarbedWire;
                    bool bought = GUI.Button(wireButton, _barbedWireContent, _buttonStyle);
                    GUI.enabled = wasEnabled;
                    if (bought)
                    {
                        TryBuyBarbedWire();
                    }
                }

                if (showDefenderAction)
                {
                    GUI.enabled = wasEnabled && (HasHiredFloor2Defender || CanHireFloor2Defender);
                    bool pressedDefenderAction = GUI.Button(defenderButton, defenderAction, _buttonStyle);
                    GUI.enabled = wasEnabled;
                    if (pressedDefenderAction)
                    {
                        if (HasHiredFloor2Defender)
                        {
                            TryAssignFloor2Defender();
                        }
                        else
                        {
                            TryHireFloor2Defender();
                        }
                    }
                }
            }
        }
    }
}
