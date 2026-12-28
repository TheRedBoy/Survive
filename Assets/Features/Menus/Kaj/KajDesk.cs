using System;
using System.Linq;
using Survive.Shared.UI;
using Survive.Shelter;
using Survive.Waves;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    // A view for the four-floor Kaj prototype. All transactions go through the wave controller.
    public sealed class KajDesk : MonoBehaviour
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
        public Control[] Tabs, Floors, Rows;
        public Control Launch, Preview, Return, Repair;
        public Image HealthBar, PowerBar;
        public float[] FloorHeights = { -2.37f, -.81f, .737f, 2.337f };
        public float MarkerX = -8.05f;
        public float RoomRight = -1.52f;
        public float HalfHeight = .7f;
        [Header("Shared surfaces")]
        public Image[] Dark, Panels, GoldLines;
        public TMP_Text[] Captions;

        private enum Page { Rooms, Team, Gate }
        private int _floor = 1;
        private Page _page;
        private string _hero, _moving;
        private bool _preview;
        private WaveState _state;
        private Canvas _canvas;
        private int _coins = -1, _health = -1, _power = -1;
        private ShelterRoomSlotState Slot => Game.Shelter.Slots[_floor];
        private string Id => Slot.Definition.Id;
        private bool Fighting => Game.State == WaveState.Active;

        private void Start()
        {
            if (!Game || !Game.IsDesignPreview)
            {
                gameObject.SetActive(false);
                return;
            }

            _canvas = GetComponent<Canvas>();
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
            if (_state != Game.State) Refresh();
            if (Fighting) Stats();
            if (_preview && Input.GetKeyDown(KeyCode.Escape)) ShowPreview(false);
        }

        private void LateUpdate()
        {
            if (!Markers.activeSelf) return;
            for (int i = 0; i < Floors.Length; i++)
            {
                var rect = (RectTransform)Floors[i].Button.transform;
                Vector2 anchor = World.WorldToViewportPoint(new Vector3(MarkerX, FloorHeights[i]));
                if (rect.anchorMin != anchor) rect.anchorMin = rect.anchorMax = anchor;
                var sign = RoomSigns[i].rectTransform;
                Vector2 center = World.WorldToViewportPoint(new Vector3(-4.15f, FloorHeights[i]));
                if (sign.anchorMin != center) sign.anchorMin = sign.anchorMax = center;
            }
            Vector2 min = World.WorldToViewportPoint(new Vector3(MarkerX, FloorHeights[_floor] - HalfHeight));
            Vector2 max = World.WorldToViewportPoint(new Vector3(RoomRight, FloorHeights[_floor] + HalfHeight));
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
            Phase.text = Fa($"{status}    /    موج {Game.CurrentWave}");
            Stats();
            if (Fighting)
            {
                Repair.Label.text = Fa($"تعمیر {Game.RepairAmount}    /    {Game.RepairCost} برق");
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
            foreach (var row in Rows)
            {
                row.Drag.Hero = null;
                row.Button.gameObject.SetActive(false);
            }
            Launch.Label.text = Fa(_state == WaveState.Defeat ? "تلاش دوباره" : $"شروع موج {Game.CurrentWave}");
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
                    if (Game.Shelter.Slots.Any(s => s.BlueprintId == plan.Id)) continue;
                    Buy(index++, RoomName(plan.Id, true), built ? plan.RetrofitCost : plan.BuildCost,
                        () => built ? Game.TryRetrofit(Id, plan.Id) : Game.TryBuild(Id, plan.Id));
                }
            }
            else Row(index++, "فرمانده", "مینا", null, false);
            Row(index++, "استقرار نیرو", HeroName(Slot.DefenderId), () => Open(Page.Team));
            if (built && !rule.IsFixed)
                Row(index, "برچیدن اتاق", "بدون بازگشت سکه", () =>
                    Row(index, "تأیید برچیدن", "لمس دوباره", () => { Game.TryDismantle(Id); Refresh(); }));
        }

        private void Team()
        {
            Title.text = Fa(_hero == null ? "انتخاب نیرو" : HeroName(_hero));
            Advice.text = Fa(_hero == null ? Theme.TeamTip : "طبقه را از روی ساختمان انتخاب کن");
            if (_hero != null)
            {
                bool defender = Slot.CanAssignDefender && Slot.DefenderId == null;
                bool specialist = !Slot.Definition.IsFixed && Slot.Status == RoomStatus.Built &&
                    Slot.SpecialistId == null && Game.Shelter.Slots.Any(s => s.DefenderId != null && s.DefenderId != _hero);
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
                    Buy(i, "استخدام " + HeroName(id), hero.HireCost, () => Game.TryHireHero(id));
                else
                {
                    string post = "آزاد";
                    for (int n = 0; n < Game.Shelter.Slots.Count; n++)
                    {
                        var room = Game.Shelter.Slots[n];
                        if (room.DefenderId == id) post = $"بالکن {n + 1}";
                        if (room.SpecialistId == id) post = $"اتاق {n + 1}";
                    }
                    Row(i, HeroName(id), post, () => { _hero = id; Refresh(); }, id != "mina");
                    if (id != "mina") Rows[i].Drag.Hero = id;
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

        public void BeginMove(string hero)
        {
            _moving = hero;
            Ghost.gameObject.SetActive(true);
            Ghost.text = Fa(HeroName(hero));
            ShowPreview(true);
        }

        public void Drag(Vector2 position)
        {
            if (_moving == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, position,
                _canvas.worldCamera, out var local);
            Ghost.rectTransform.anchoredPosition = local + Vector2.up * 48;
        }

        public void Drop(Vector2 position)
        {
            if (_moving == null) return;
            Vector2 point = World.ScreenToWorldPoint(position);
            int floor = Array.FindIndex(FloorHeights, y => Mathf.Abs(point.y - y) < HalfHeight);
            string hero = _moving;
            ShowPreview(false);
            if (floor < 0 || point.x < MarkerX - .7f || point.x > RoomRight + 1) return;
            _floor = floor;
            _hero = hero;
            Refresh();
            Assign(false);
        }

        private void EndMove()
        {
            _moving = null;
            Ghost.gameObject.SetActive(false);
        }

        private static string RoomName(string id, bool cleared) => id switch
        {
            "armory" => "اسلحه‌خانه", "workshop" => "کارگاه", "command" => "فرماندهی",
            _ => cleared ? "اتاق خالی" : "زیر آوار"
        };

        private static string HeroName(string id, string empty = "خالی") => id switch
        {
            "starter" => "مدافع اول", "defender-02" => "مدافع دوم", "mina" => "مینا", _ => empty
        };

        public static string Fa(string text) => PersianTextShaper.Shape(string.Concat(text.Select(c =>
            c >= '0' && c <= '9' ? (char)('۰' + c - '0') : c)));
    }
}
