using UnityEngine;

namespace Survive.Waves
{
    internal sealed class ShelterHud
    {
        private const float Margin = 10f;
        private GUIStyle _statusStyle;
        private GUIStyle _buttonStyle;
        private readonly GUIContent _statusContent = new GUIContent();
        private readonly GUIContent _repairContent = new GUIContent();
        private readonly GUIContent _upgradeContent = new GUIContent();
        private readonly GUIContent _hireContent = new GUIContent();
        private readonly GUIContent _assignContent = new GUIContent("Assign to Floor 2");
        private int _displayedHireCost = int.MinValue;
        private int _displayedRepairCost = int.MinValue;
        private int _displayedBarricadeLevel = -1;
        private WaveState _displayedState;
        private int _displayedHealth = -1;
        private int _displayedBalance = -1;
        private int _displayedPower = -1;
        private bool _refreshStatus = true;
        private Rect _hudArea;

        public void Invalidate() => _refreshStatus = true;

        public bool Contains(Vector2 screenPosition)
        {
            return _hudArea.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
        }

        private void RefreshHudContent(FirstWaveController wave)
        {
            int health = wave.BarricadeHealth;
            int balance = wave.Balance;
            if (_refreshStatus || wave.State != _displayedState || health != _displayedHealth
                || balance != _displayedBalance || wave.CurrentPower != _displayedPower)
            {
                _statusContent.text = wave.StatusText;
                _displayedState = wave.State;
                _displayedHealth = health;
                _displayedBalance = balance;
                _displayedPower = wave.CurrentPower;
                _refreshStatus = false;
            }

            if (wave.State == WaveState.Active && _displayedRepairCost != wave.RepairCost)
            {
                _displayedRepairCost = wave.RepairCost;
                _repairContent.text = $"Emergency Repair ({wave.RepairCost} power)";
            }
        }

        public void Draw(FirstWaveController wave)
        {
            if (_statusStyle == null)
            {
                _statusStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
                _statusStyle.padding = new RectOffset(12, 12, 8, 8);
                _statusStyle.normal.textColor = Color.white;
                _buttonStyle = new GUIStyle(GUI.skin.button);
            }

            RefreshHudContent(wave);

            int fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 34f), 12, 48);
            _statusStyle.fontSize = fontSize;
            _buttonStyle.fontSize = fontSize;
            Vector2 size = _statusStyle.CalcSize(_statusContent);
            Rect safeArea = Screen.safeArea;
            var statusRect = new Rect(safeArea.xMax - size.x - Margin, Screen.height - safeArea.yMax + Margin,
                size.x, size.y);
            _hudArea = statusRect;
            GUI.Box(statusRect, _statusContent, _statusStyle);

            if (wave.CanPlay)
            {
                DrawActions(wave, statusRect);
            }
        }

        private void DrawActions(FirstWaveController wave, Rect statusRect)
        {
            bool active = wave.State == WaveState.Active;
            bool showDefenderAction = wave.ShowDefenderAction;
            if (showDefenderAction && _displayedHireCost != wave.Floor2DefenderCost)
            {
                _displayedHireCost = wave.Floor2DefenderCost;
                _hireContent.text = $"Hire defender ({wave.Floor2DefenderCost} coins)";
            }
            GUIContent defenderAction = wave.HasHiredFloor2Defender ? _assignContent : _hireContent;
            if (!active && _displayedBarricadeLevel != wave.BarricadeLevel)
            {
                _displayedBarricadeLevel = wave.BarricadeLevel;
                var next = wave.NextBarricadeTier;
                _upgradeContent.text = next == null
                    ? "Barricade at maximum level"
                    : $"Upgrade barricade ({next.Cost} coins)";
            }

            string action = wave.State switch
            {
                WaveState.Victory => "Next Wave",
                WaveState.Defeat => "Retry",
                _ => "Start"
            };
            float width = active ? Mathf.Max(statusRect.width, _buttonStyle.CalcSize(_repairContent).x) : statusRect.width;
            if (!active)
            {
                width = Mathf.Max(width, _buttonStyle.CalcSize(_upgradeContent).x);
            }
            if (showDefenderAction)
            {
                width = Mathf.Max(width, _buttonStyle.CalcSize(defenderAction).x);
            }
            var button = new Rect(statusRect.xMax - width, statusRect.yMax + Margin, width,
                Mathf.Max(44f, _buttonStyle.fontSize * 2f));
            var upgradeButton = new Rect(button.xMin, button.yMax + Margin, button.width, button.height);
            var defenderButton = active ? upgradeButton
                : new Rect(upgradeButton.xMin, upgradeButton.yMax + Margin, upgradeButton.width, upgradeButton.height);
            _hudArea = Rect.MinMaxRect(button.xMin, statusRect.yMin, statusRect.xMax,
                showDefenderAction ? defenderButton.yMax : active ? button.yMax : upgradeButton.yMax);

            if (active)
            {
                if (Button(button, _repairContent, wave.CanRepair))
                    wave.TryEmergencyRepair();
            }
            else if (!wave.CanStartWave)
            {
                if (GUI.Button(button, "Assign starting defender", _buttonStyle))
                    wave.TryRestoreStartingDefender();
            }
            else if (GUI.Button(button, action, _buttonStyle))
            {
                wave.TryStartWave();
            }

            if (!active && Button(upgradeButton, _upgradeContent, wave.CanUpgradeBarricade))
                wave.TryUpgradeBarricade();

            if (showDefenderAction && Button(defenderButton, defenderAction,
                wave.HasHiredFloor2Defender || wave.CanHireFloor2Defender))
            {
                if (wave.HasHiredFloor2Defender)
                    wave.TryAssignFloor2Defender();
                else
                    wave.TryHireFloor2Defender();
            }
        }

        private bool Button(Rect bounds, GUIContent content, bool enabled)
        {
            bool wasEnabled = GUI.enabled;
            try
            {
                GUI.enabled = wasEnabled && enabled;
                return GUI.Button(bounds, content, _buttonStyle);
            }
            finally
            {
                GUI.enabled = wasEnabled;
            }
        }
    }
}
