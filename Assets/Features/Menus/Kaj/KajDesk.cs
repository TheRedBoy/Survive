using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Shared.UI;
using Survive.Shelter;
using Survive.Waves;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    // Both live play and the isolated preview transact through the wave controller.
    public sealed partial class KajDesk : MonoBehaviour
    {
        [Serializable]
        public sealed class Control
        {
            public Button Button;
            public TMP_Text Label;
            public TMP_Text Detail;
            public KajDrag Drag;
        }

        [Header("Scene bindings")]
        public FirstWaveController Game;
        public KajFraming Framing;
        public Camera World;
        public KajTheme Theme;
        [Header("Layout")]
        public CanvasGroup Drawer;
        public GameObject Battle, Markers;
        public TMP_Text Title, Subtitle, Advice, Phase, Coins, Health, Power, Ghost;
        public RectTransform Selection;
        public TMP_Text[] RoomSigns;
        public TMP_Text GroundKey, UpperKey;
        public Control[] Tabs, Floors;
        public ScrollRect Options;
        public KajOption RowTemplate;
        private readonly List<Control> _rows = new List<Control>();
        public IReadOnlyList<Control> Rows => _rows;
        public Control Launch, Preview, Return, Repair, Spotlight;
        public Image HealthBar, PowerBar, RepairBar, SpotlightBar;
        public Rect RoomBounds(int index) => Game.RoomBounds(index);
        [Header("Shared surfaces")]
        public Image[] Dark, Panels, GoldLines;
        public TMP_Text[] Captions;

        private enum Page { Rooms, Team, Gate }
        private int _floor = 1;
        private Page _page;
        private string _hero, _moving;
        private bool _preview;
        private bool _saveFailed;
        private WaveState _state;
        private int _coins = -1, _health = -1, _power = -1;
        private int _repairSeconds = -1, _spotlightSeconds = -1;
        private ShelterRoomSlotState Slot => Game.Shelter.Slots[_floor];
        private string Id => Slot.Definition.Id;
        private bool Fighting => Game.State == WaveState.Active;

        private void Start()
        {
            if (!Game)
            {
                gameObject.SetActive(false);
                return;
            }

            RowTemplate.gameObject.SetActive(false);
            foreach (var item in Dark) item.color = Theme.Ink;
            foreach (var item in Panels) item.color = Theme.Panel;
            foreach (var item in GoldLines) item.color = Theme.Gold;
            foreach (var label in GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = Theme.Font;
                label.fontSizeMax *= Theme.TypeScale;
                label.color = Theme.Paper;
            }
            foreach (var label in Captions) label.color = Theme.Muted;
            Coins.color = HealthBar.color = Theme.Gold;
            Phase.color = PowerBar.color = Theme.Mint;
            RepairBar.color = Repair.Detail.color = Theme.Mint;
            SpotlightBar.color = Spotlight.Detail.color = Theme.Gold;
            Spotlight.Button.gameObject.SetActive(!Game.IsDesignPreview);
            if (!Game.IsDesignPreview) gameObject.AddComponent<NightCommands>();
            Launch.Button.image.color = Theme.Signal;
            Ghost.color = Theme.Gold;
            GroundKey.color = Framing.GroundColor;
            UpperKey.color = Framing.UpperColor;
            Ghost.gameObject.SetActive(false);
            for (int i = 0; i < Floors.Length; i++)
            {
                int index = i;
                Floors[i].Button.onClick.AddListener(() => SelectFloor(index));
            }
            for (int i = 0; i < Tabs.Length; i++)
            {
                var page = (Page)i;
                Tabs[i].Button.onClick.AddListener(() => Open(page));
            }
            Launch.Button.onClick.AddListener(() => { Game.TryStartWave(); Refresh(); });
            Preview.Button.onClick.AddListener(() => ShowPreview(true));
            Return.Button.onClick.AddListener(() => ShowPreview(false));
            Repair.Button.onClick.AddListener(() => { Game.TryEmergencyRepair(); Stats(); });
            Refresh();
        }

        private void Update()
        {
            if (!Game) return;
            if (_state != Game.State || _saveFailed != Game.SaveFailed) Refresh();
            if (Fighting) Stats();
            if (_preview && Input.GetKeyDown(KeyCode.Escape)) ShowPreview(false);
        }

        private void LateUpdate()
        {
            if (!Game || !Markers.activeSelf) return;
            for (int i = 0; i < Floors.Length; i++)
            {
                var rect = (RectTransform)Floors[i].Button.transform;
                Vector2 anchor = World.WorldToViewportPoint(new Vector3(RoomBounds(i).xMin, RoomBounds(i).center.y));
                if (rect.anchorMin != anchor) rect.anchorMin = rect.anchorMax = anchor;
                var sign = RoomSigns[i].rectTransform;
                Vector2 center = World.WorldToViewportPoint(RoomBounds(i).center);
                if (sign.anchorMin != center) sign.anchorMin = sign.anchorMax = center;
            }
            Vector2 min = World.WorldToViewportPoint(RoomBounds(_floor).min);
            Vector2 max = World.WorldToViewportPoint(RoomBounds(_floor).max);
            if (Selection.anchorMin != min) Selection.anchorMin = min;
            if (Selection.anchorMax != max) Selection.anchorMax = max;
        }

        private void Stats()
        {
            if (_coins != Game.Balance)
            {
                _coins = Game.Balance;
                Coins.text = Fa($"{_coins} سکه");
            }
            if (!Fighting) return;
            if (_health != Game.CurrentHealth)
            {
                _health = Game.CurrentHealth;
                Health.text = Fa($"سنگر   {_health} از {Game.MaxHealth}");
                HealthBar.fillAmount = (float)_health / Game.MaxHealth;
            }
            if (_power != Game.CurrentPower)
            {
                _power = Game.CurrentPower;
                Power.text = Fa($"برق   {_power} از {Game.MaxPower}");
                PowerBar.fillAmount = (float)_power / Game.MaxPower;
            }
            Repair.Button.interactable = Game.CanRepair;
            Spotlight.Button.interactable = Game.CanSpotlight;
            Cooldown(Repair, RepairBar, Game.RepairCost, Game.RepairRemaining, Game.RepairCooldown, ref _repairSeconds);
            Cooldown(Spotlight, SpotlightBar, Game.SpotlightCost, Game.SpotlightRemaining, Game.SpotlightCooldown, ref _spotlightSeconds);
        }

        private static void Cooldown(Control control, Image bar, int cost, float remaining, float duration, ref int last)
        {
            bar.fillAmount = duration > 0 ? 1f - remaining / duration : 1f;
            int seconds = Mathf.CeilToInt(remaining);
            if (last == seconds) return;
            last = seconds;
            control.Detail.text = Fa(seconds > 0 ? $"{cost} برق    /    {seconds} ثانیه" : $"{cost} برق");
        }

        private void SelectFloor(int floor)
        {
            _floor = floor;
            if (_page == Page.Gate) _page = Page.Rooms;
            Refresh();
        }

        private void Open(Page page)
        {
            _hero = null;
            _page = page;
            Refresh();
        }

        private void ShowPreview(bool show)
        {
            _preview = show;
            if (!show) EndMove();
            Refresh();
        }

        private void Refresh()
        {
            _state = Game.State;
            _saveFailed = Game.SaveFailed;
            bool wide = Fighting || _preview;
            Drawer.alpha = wide ? 0 : 1;
            Drawer.blocksRaycasts = Drawer.interactable = !wide;
            Battle.SetActive(Fighting);
            Markers.SetActive(!wide || _moving != null);
            Return.Button.gameObject.SetActive(_preview && _moving == null);
            GroundKey.gameObject.SetActive(_preview && Game.Shelter.Slots[0].DefenderId != null);
            UpperKey.gameObject.SetActive(_preview && Game.Shelter.Slots[1].DefenderId != null);
            Framing.Show(wide, _preview);
            string status = Fighting ? "دفاع" : _preview ? "برد تیر" : _state == WaveState.Victory ? "پیروزی" :
                _state == WaveState.Defeat ? "شکست" : "روز";
            Phase.text = Fa(_saveFailed ? "خطا در ذخیره" : $"{status}    /    موج {Game.CurrentWave}");
            Stats();
            if (!Game.CanPlay)
            {
                Drawer.interactable = false;
                Title.text = Fa("خطای بارگذاری");
                Subtitle.text = Fa("دسترسی به ذخیره ممکن نیست");
                Advice.text = Fa("ذخیره قبلی حفظ شده است");
                Launch.Label.text = Fa("بازی متوقف شد");
                return;
            }
            if (Fighting)
            {
                Repair.Label.text = Fa("تعمیر اضطراری");
                Spotlight.Label.text = Fa("نورافکن");
                return;
            }

            for (int i = 0; i < Floors.Length; i++)
            {
                Highlight(Floors[i], i == _floor);
                var room = Game.Shelter.Slots[i];
                bool named = room.Status == RoomStatus.Built && !room.Definition.IsFixed;
                RoomSigns[i].gameObject.SetActive(named);
                if (named) RoomSigns[i].text = Fa(RoomName(room.BlueprintId, true));
            }
            if (wide) return;
            for (int i = 0; i < Tabs.Length; i++) Highlight(Tabs[i], (int)_page == i);
            Options.StopMovement();
            Options.content.anchoredPosition = Vector2.zero;
            foreach (var row in Rows)
            {
                row.Drag.Hero = null;
                row.Button.gameObject.SetActive(false);
            }
            Launch.Button.interactable = Game.CanStartWave;
            Launch.Label.text = Fa(!Game.CanStartWave ? Theme.NeedsDefender :
                _state == WaveState.Defeat ? "تلاش دوباره" : $"شروع موج {Game.CurrentWave}");
            Subtitle.text = Fa($"طبقه {_floor + 1}    /    " + RoomName(Slot.BlueprintId, Slot.IsCleared));
            if (_page == Page.Rooms) Rooms();
            else if (_page == Page.Team) Team();
            else Gate();
        }

        private void Highlight(Control control, bool selected)
        {
            control.Button.image.color = selected ? Theme.Gold : Theme.Tile;
            control.Label.color = selected ? Theme.Ink : Theme.Paper;
        }

        private void Row(int index, string title, string detail, Action action, bool enabled = true)
        {
            while (_rows.Count <= index)
                _rows.Add(Instantiate(RowTemplate, Options.content).Control);
            var row = Rows[index];
            row.Button.gameObject.SetActive(true);
            row.Label.text = Fa(title);
            row.Detail.text = Fa(detail);
            row.Detail.color = enabled ? Theme.Gold : Theme.Muted;
            row.Button.image.color = Theme.Tile;
            row.Button.interactable = enabled;
            row.Button.onClick.RemoveAllListeners();
            row.Button.onClick.AddListener(() => action?.Invoke());
        }

        private void Buy(int index, string label, int price, Func<bool> purchase, bool available = true)
        {
            Row(index, label, $"{price} سکه", () =>
            {
                if (purchase()) Refresh();
            }, available && Game.Balance >= price);
        }

        private void Rooms()
        {
            var rule = Slot.Definition;
            if (!Slot.IsCleared)
            {
                bool locked = Game.CurrentWave < rule.UnlockWave;
                Title.text = Fa(locked ? "طبقه قفل است" : Theme.ClearTitle);
                Advice.text = Fa(locked ? "اول موج قبلی را پشت سر بگذار" :
                    rule.CombatPostReady ? Theme.ClearTip : "این طبقه هنوز جایگاه تیرانداز ندارد");
                if (locked) Row(0, "زمان دسترسی", $"موج {rule.UnlockWave}", null, false);
                else Buy(0, "پاکسازی آوار", rule.ClearCost, () => Game.TryClearSlot(Id));
                Row(1, "وضعیت بالکن", "مسدود", null, false);
                Row(2, "مدیریت نیروها", "فهرست", () => Open(Page.Team));
                return;
            }
            bool built = Slot.Status == RoomStatus.Built;
            Title.text = Fa(rule.IsFixed ? "مرکز فرماندهی" : built ? "تغییر کاربری" : "انتخاب نقشه");
            Advice.text = Fa(rule.IsFixed ? Theme.CommandTip :
                built ? Theme.RetrofitTip : Theme.BuildTip);
            int index = 0;
            if (!rule.IsFixed)
            {
                foreach (var plan in Game.Rules.Blueprints)
                {
                    if (!Game.IsBlueprintUnlocked(plan.Id) || Game.Shelter.Slots.Any(s => s.BlueprintId == plan.Id))
                        continue;
                    Buy(index++, plan.DisplayName, built ? plan.RetrofitCost : plan.BuildCost,
                        () => built ? Game.TryRetrofit(Id, plan.Id) : Game.TryBuild(Id, plan.Id));
                }
            }
            else Row(index++, "فرمانده", HeroName(Slot.SpecialistId), null, false);
            Row(index++, "بالکن", HeroName(Slot.DefenderId, Slot.CanAssignDefender ? "خالی" : "غیرفعال"),
                () => Open(Page.Team));
            if (built && !rule.IsFixed)
            {
                Row(index++, "داخل اتاق", HeroName(Slot.SpecialistId), () => Open(Page.Team));
                Row(index, "برچیدن اتاق", "بدون بازگشت سکه", () =>
                    Row(index, "تأیید برچیدن", "لمس دوباره", () => { Game.TryDismantle(Id); Refresh(); }));
            }
        }

        private void Team()
        {
            Title.text = Fa(_hero == null ? "انتخاب نیرو" : HeroName(_hero));
            Advice.text = Fa(_hero == null ? Theme.TeamTip : "طبقه را از روی ساختمان انتخاب کن");
            if (_hero != null)
            {
                bool defender = Slot.CanAssignDefender && Slot.DefenderId == null;
                bool specialist = !Slot.Definition.IsFixed && Slot.Status == RoomStatus.Built &&
                    Slot.SpecialistId == null;
                Row(0, "بالکن", defender ? "استقرار" : HeroName(Slot.DefenderId, "غیرفعال"), () => Assign(false), defender);
                Row(1, "داخل اتاق", specialist ? "استقرار" : HeroName(Slot.SpecialistId, "غیرفعال"), () => Assign(true), specialist);
                Row(2, "بازگشت", "نیروها", () => Open(Page.Team));
                return;
            }
            int i = 0;
            foreach (var hero in Game.Rules.Heroes)
            {
                string id = hero.Id;
                if (!Game.HasHero(id))
                    Buy(i, "استخدام " + hero.DisplayName, hero.HireCost, () => Game.TryHireHero(id));
                else
                {
                    bool movable = true;
                    string post = "آزاد";
                    for (int n = 0; n < Game.Shelter.Slots.Count; n++)
                    {
                        var room = Game.Shelter.Slots[n];
                        if (room.DefenderId == id) post = $"بالکن {n + 1}";
                        if (room.SpecialistId == id)
                        {
                            post = $"اتاق {n + 1}";
                            movable = !room.Definition.IsFixed;
                        }
                    }
                    Row(i, hero.DisplayName, post, () => { _hero = id; Refresh(); }, movable);
                    if (movable) Rows[i].Drag.Hero = id;
                }
                i++;
            }
        }

        private void Assign(bool specialist)
        {
            if (Game.TryAssignHero(Id, _hero, specialist)) Open(Page.Team);
            else Advice.text = Fa("این جایگاه در دسترس نیست");
        }

        private void Gate()
        {
            Subtitle.text = Fa("ورودی پایگاه");
            Title.text = Fa("تقویت سنگر");
            Advice.text = Fa(Theme.RepairTip);
            Row(0, "حداکثر مقاومت", $"{Game.MaxHealth}", null, false);
            if (Game.HasBarbedWire) Row(1, "سیم خاردار", "نصب شد", null, false);
            else Buy(1, $"سیم خاردار   +{Game.BarbedWireHealthBonus}", Game.BarbedWireCost, Game.TryBuyBarbedWire, Game.CanBuyBarbedWire);
        }

        private string RoomName(string id, bool cleared) => id == null
            ? (cleared ? "اتاق خالی" : "زیر آوار")
            : Game.Rules.Blueprints.First(plan => plan.Id == id).DisplayName;

        private string HeroName(string id, string empty = "خالی") => id == null
            ? empty : Game.Rules.Heroes.First(hero => hero.Id == id).DisplayName;

        public static string Fa(string text) => PersianTextShaper.Shape(string.Concat(text.Select(c =>
            c >= '0' && c <= '9' ? (char)('۰' + c - '0') : c)));
    }
}
