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
            public PanelPlate Plate;
            public RawImage Emblem, Coin;
        }

        [Header("Scene bindings")]
        public FirstWaveController Game;
        public KajFraming Framing;
        public Camera World;
        public KajTheme Theme;
        [Header("Status strip")]
        public PanelPlate WalletPlate, WavePlate, StationPlate;
        public RawImage WalletIcon, WaveIcon, StationIcon, Skyline;
        [Header("Layout")]
        public CanvasGroup Drawer;
        public RawImage Banner;
        public PanelPlate RadioFrame;
        public TMP_Text Sender;
        public GameObject Battle, Markers;
        public TMP_Text Title, Subtitle, Advice, Phase, Coins, Health, Power, Ghost;
        public RectTransform Selection;
        public RectTransform[] RoomTargets;
        public TMP_Text[] RoomSigns;
        public TMP_Text GroundKey, UpperKey;
        public Control[] Tabs, Floors;
        public ScrollRect Options;
        public KajOption RowTemplate;
        private readonly List<Control> _rows = new List<Control>();
        public IReadOnlyList<Control> Rows => _rows;
        public Control Launch, Preview, Return, Repair, Spotlight;
        public Image HealthBar, PowerBar, RepairBar, SpotlightBar;
        [Header("Shared surfaces")]
        public Image[] Dark, Panels, GoldLines;
        public TMP_Text[] Captions;

        private enum Page { Rooms, Team, Gate, Balcony }
        private int _floor;
        private Page _page;
        private string _hero, _moving;
        private bool _preview;
        private bool _saveFailed;
        private WaveState _state;
        private WaveAnnouncement _announcement;
        private int _shownWave, _shownBreak;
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
            Subtitle.color = Theme.Gold;
            Sender.color = Theme.Mint;
            RadioFrame.Style(Theme.Panel, Theme.Ink, Theme.Rim, Theme.Corner, Theme.Border);
            Banner.texture = Theme.Banners;
            Banner.uvRect = Theme.ClearanceArt;
            Finish(Preview, DayIcon.Watch);
            Coins.color = HealthBar.color = Theme.Gold;
            Phase.color = PowerBar.color = Theme.Mint;
            WalletPlate.Style(Color.Lerp(Theme.Panel, Theme.Brass, .32f), Theme.Ink, Theme.Brass, Theme.Corner, Theme.Border);
            WavePlate.Style(Theme.Tile, Theme.Ink, Theme.Rim, Theme.Corner, Theme.Border);
            StationPlate.Style(Theme.Steel, Theme.Ink, Theme.Rim, Theme.Corner, Theme.Border);
            Theme.SetIcon(WalletIcon, DayIcon.Coins);
            Theme.SetIcon(WaveIcon, DayIcon.Watch);
            Theme.SetIcon(StationIcon, DayIcon.Shelter);
            Skyline.texture = Theme.Banners;
            Skyline.uvRect = Theme.SkylineArt;
            BindAction(Repair, RepairBar, Theme.NightActions, Theme.RepairArt, Theme.Mint);
            BindAction(Spotlight, SpotlightBar, Theme.ProjectorIcon, Theme.SpotlightArt, Theme.UvAccent);
            Spotlight.Button.gameObject.SetActive(!Game.IsDesignPreview);
            if (!Game.IsDesignPreview) gameObject.AddComponent<NightCommands>();
            _announcement = new WaveAnnouncement(Battle.transform, Theme, Phase);
            Launch.Button.image.color = Theme.Signal;
            Ghost.color = Theme.Gold;
            GroundKey.color = Framing.GroundColor;
            UpperKey.color = Framing.UpperColor;
            Ghost.gameObject.SetActive(false);
            BindRoomMarkers();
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
            else if (Fighting) Stats();
            if (_preview && Input.GetKeyDown(KeyCode.Escape)) ShowPreview(false);
        }

        private void Stats()
        {
            _announcement.Update(Fighting && Game.BreakSeconds == 0 ? Game.WaveInNight : 0);
            if (_coins != Game.Balance)
            {
                _coins = Game.Balance;
                Coins.text = Fa($"{_coins} سکه");
            }
            if (!Fighting) return;
            if (_shownWave != Game.WaveInNight || _shownBreak != Game.BreakSeconds)
            {
                _shownWave = Game.WaveInNight;
                _shownBreak = Game.BreakSeconds;
                Phase.text = Fa(_saveFailed ? "خطا در ذخیره" : _shownBreak > 0
                    ? $"موج بعدی در {_shownBreak}"
                    : $"شب {Game.CurrentNight}  /  موج {_shownWave} از {Game.WavesTonight}");
            }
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
            SetReady(Repair, Game.CanRepair, Theme.Mint);
            SetReady(Spotlight, Game.CanSpotlight, Theme.UvAccent);
            Cooldown(Repair, RepairBar, Game.RepairCost, Game.RepairRemaining, Game.RepairCooldown, ref _repairSeconds);
            Cooldown(Spotlight, SpotlightBar, Game.SpotlightCost, Game.SpotlightRemaining, Game.SpotlightCooldown, ref _spotlightSeconds);
        }

        private void BindAction(Control control, Image bar, Texture2D texture, Rect art, Color accent)
        {
            control.Emblem.texture = texture;
            control.Emblem.uvRect = art;
            bar.color = accent;
            StyleAction(control, control.Button.interactable, accent);
        }

        private void SetReady(Control control, bool ready, Color accent)
        {
            if (control.Button.interactable == ready) return;
            control.Button.interactable = ready;
            StyleAction(control, ready, accent);
        }

        private void StyleAction(Control control, bool ready, Color accent)
        {
            Color rim = ready ? accent : Theme.Rim;
            control.Plate.Style(ready ? Color.Lerp(Theme.Tile, accent, .22f) : Theme.Tile,
                Theme.Ink, rim, Theme.Corner, Theme.Border);
            control.Emblem.color = ready ? Color.white : Theme.Muted;
            control.Label.color = ready ? Theme.Paper : Theme.Muted;
            control.Detail.color = ready ? accent : Theme.Muted;
        }

        internal void ShowSpotlightAim(bool aiming)
        {
            if (aiming)
            {
                Spotlight.Plate.Style(Theme.UvAccent, Color.Lerp(Theme.UvAccent, Theme.UvBeam, .55f),
                    Theme.Paper, Theme.Corner, Theme.Border);
                Spotlight.Label.color = Spotlight.Detail.color = Theme.Ink;
            }
            else StyleAction(Spotlight, Spotlight.Button.interactable, Theme.UvAccent);
        }

        private static void Cooldown(Control control, Image bar, int cost, float remaining, float duration, ref int last)
        {
            bar.fillAmount = duration > 0 ? 1f - remaining / duration : 1f;
            int seconds = Mathf.CeilToInt(remaining);
            if (last == seconds) return;
            last = seconds;
            control.Detail.text = Fa(seconds > 0 ? $"{cost} برق  /  {seconds} ثانیه" : $"{cost} برق");
        }

        private void SelectFloor(int floor)
        {
            if (!Game.CanPlay || Fighting || _preview) return;
            _floor = floor;
            if (_hero == null) _page = Page.Rooms;
            Refresh();
        }

        private void SelectBalcony(int floor)
        {
            if (!Game.CanPlay || Fighting || _preview) return;
            _floor = floor;
            Open(Page.Balcony);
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
            Skyline.enabled = !Fighting;
            Markers.SetActive(Game.CanPlay && (!wide || _moving != null));
            Return.Button.gameObject.SetActive(_preview && _moving == null);
            var posts = Game.Combat.Posts;
            GroundKey.gameObject.SetActive(_preview && posts.Count > 0 && posts[0].Occupied);
            UpperKey.gameObject.SetActive(_preview && posts.Skip(1).Any(post => post.Occupied));
            Framing.Show(wide, _preview);
            Framing.SetNight(Fighting);
            string status = Fighting ? "دفاع" : _preview ? "برد تیر" : _state == WaveState.Victory ? "پیروزی" :
                _state == WaveState.Defeat ? "شکست" : "روز";
            _shownWave = 0;
            Phase.text = Fa(_saveFailed ? "خطا در ذخیره" : $"{status}  /  شب {Game.CurrentNight}");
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
                Spotlight.Label.text = Fa(Theme.ProjectorLabel);
                return;
            }

            for (int i = 0; i < Floors.Length; i++)
            {
                Highlight(Floors[i], i == _floor);
                _outlines[i].gameObject.SetActive(i != _floor || _page == Page.Balcony);
                var room = Game.Shelter.Slots[i];
                bool named = room.Status == RoomStatus.Built && !room.Definition.IsFixed;
                RoomSigns[i].gameObject.SetActive(named);
                if (named) RoomSigns[i].text = Fa(RoomName(room.BlueprintId, true));
            }
            if (wide) return;
            var tab = _page == Page.Balcony ? Page.Team : _page;
            for (int i = 0; i < Tabs.Length; i++) Finish(Tabs[i], Theme.TabIcons[i], (int)tab == i);
            Banner.texture = _page == Page.Team ? Theme.TeamBanner : Theme.Banners;
            Banner.uvRect = _page switch
            {
                Page.Team => Theme.TeamArt,
                Page.Rooms => Slot.IsCleared ? Theme.ConstructionArt : Theme.ClearanceArt,
                _ => Theme.DefenseArt
            };
            Options.StopMovement();
            Options.content.anchoredPosition = Vector2.zero;
            foreach (var row in Rows)
            {
                row.Drag.Hero = null;
                row.Button.gameObject.SetActive(false);
            }
            Launch.Button.interactable = Game.CanStartWave;
            Launch.Label.text = Fa(!Game.CanStartWave ? Theme.NeedsDefender :
                _state == WaveState.Defeat ? "تلاش دوباره" : $"شروع شب {Game.CurrentNight}");
            Subtitle.text = Fa($"طبقه {FloorNumber(_floor)}    /    " + RoomName(Slot.BlueprintId, Slot.IsCleared));
            if (_page == Page.Rooms) Rooms();
            else if (_page == Page.Balcony) Balcony();
            else if (_page == Page.Team) Team();
            else Gate();
        }

        private void Highlight(Control control, bool selected)
        {
            control.Button.image.color = selected ? Theme.Gold : Theme.Tile;
            control.Label.color = selected ? Theme.Ink : Theme.Paper;
        }

        private void Finish(Control control, DayIcon icon, bool primary = false)
        {
            bool enabled = control.Button.interactable;
            control.Button.targetGraphic = control.Plate;
            control.Plate.Style(primary ? Theme.Gold : enabled ? Theme.Steel : Theme.Panel,
                primary ? Theme.Brass : enabled ? Theme.Panel : Theme.Ink,
                primary ? Theme.Paper : enabled ? Theme.Rim : Theme.Tile, Theme.Corner, Theme.Border);
            control.Label.color = primary ? Theme.Ink : enabled ? Theme.Paper : Theme.Muted;
            Theme.SetIcon(control.Emblem, icon);
            control.Emblem.color = enabled ? Color.white : Theme.Muted;
        }

        private void Row(int index, string title, string detail, Action action, bool enabled = true,
            DayIcon icon = DayIcon.None, bool purchase = false, bool primary = false)
        {
            while (_rows.Count <= index)
                _rows.Add(Instantiate(RowTemplate, Options.content).Control);
            var row = Rows[index];
            row.Button.gameObject.SetActive(true);
            row.Label.text = Fa(title);
            row.Detail.text = Fa(detail);
            row.Detail.color = primary ? Theme.Ink : enabled ? Theme.Gold : Theme.Muted;
            row.Button.interactable = enabled;
            row.Emblem.rectTransform.sizeDelta = Vector2.one * Theme.ActionIconSize;
            Finish(row, icon, primary);
            Theme.SetIcon(row.Coin, purchase ? DayIcon.Coins : DayIcon.None);
            row.Button.onClick.RemoveAllListeners();
            row.Button.onClick.AddListener(() => action?.Invoke());
        }

        private void Buy(int index, string label, int price, Func<bool> purchase, bool available = true,
            DayIcon icon = DayIcon.Team, bool primary = false)
        {
            bool affordable = available && Game.Balance >= price;
            Row(index, label, $"{price} سکه", () =>
            {
                if (purchase()) Refresh();
            }, affordable, icon, purchase: true, primary: affordable && primary);
        }

        private void Rooms()
        {
            var rule = Slot.Definition;
            if (!Slot.IsCleared)
            {
                bool locked = Game.CurrentNight < rule.UnlockWave;
                Title.text = Fa(locked ? "طبقه قفل است" : Theme.ClearTitle);
                Advice.text = Fa(locked ? "اول شب قبلی را پشت سر بگذار" :
                    Slot.ClearingOpensBalcony ? Theme.ClearTip : Theme.ClearRoomTip);
                Buy(0, Theme.ClearAction, rule.ClearCost, () => Game.TryClearSlot(rule.Id), !locked, DayIcon.Clear, primary: true);
                if (locked) Row(1, "زمان دسترسی", $"شب {rule.UnlockWave}", null, false, DayIcon.Lock);
                else Row(1, "وضعیت بالکن", "مسدود", null, false, DayIcon.Lock);
                Row(2, "مدیریت نیروها", "فهرست", () => Open(Page.Team), icon: DayIcon.Team);
                return;
            }
            bool built = Slot.Status == RoomStatus.Built;
            Title.text = Fa(rule.IsFixed ? "مرکز فرماندهی" : built ? "تغییر کاربری" : Theme.BuildTitle);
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
                        () => built ? Game.TryRetrofit(rule.Id, plan.Id) : Game.TryBuild(rule.Id, plan.Id),
                        icon: Theme.IconFor(plan.Id));
                }
                if (!built && index == 0) Row(index++, Theme.NoBuildOptions, "", null, false);
            }
            else
            {
                Row(index, "فرمانده", HeroName(Slot.SpecialistId), null, false);
                Theme.SetPortrait(Rows[index++].Emblem, Slot.SpecialistId);
            }
            if (rule.HasBalcony)
                Row(index++, "بالکن", HeroName(Slot.DefenderId, Slot.CanAssignDefender ? "خالی" : "غیرفعال"),
                    () => SelectBalcony(_floor), icon: DayIcon.Watch);
            if (built && !rule.IsFixed)
            {
                Row(index++, "داخل اتاق", HeroName(Slot.SpecialistId), () => Open(Page.Team), icon: DayIcon.Team);
                Row(index, "برچیدن اتاق", "بدون بازگشت سکه", () =>
                    Row(index, "تأیید برچیدن", "لمس دوباره", () => { Game.TryDismantle(Id); Refresh(); },
                        icon: DayIcon.Clear), icon: DayIcon.Clear);
            }
        }

        private int FloorNumber(int index)
        {
            int number = Game.Shelter.Slots[index].Definition.FloorNumber;
            return number > 0 ? number : index + 1;
        }

        private void Balcony()
        {
            Subtitle.text = Fa($"بالکن    /    طبقه {FloorNumber(_floor)}");
            var blocker = Slot.BlockingRoom;
            if (blocker != null)
            {
                Title.text = Fa(Theme.BlockedBalcony);
                Advice.text = Fa(Theme.ClearBalconyTip);
                int index = Array.FindIndex(_views, view => view.SlotId == blocker.Definition.Id);
                Row(0, Theme.ViewBlockedRoom, "زیر آوار", () => SelectFloor(index), icon: DayIcon.Clear, primary: true);
                Row(1, "هزینه پاکسازی", $"{blocker.Definition.ClearCost} سکه", null, false, DayIcon.Coins);
                if (Game.CurrentNight < blocker.Definition.UnlockWave)
                    Row(2, "زمان دسترسی", $"شب {blocker.Definition.UnlockWave}", null, false, DayIcon.Lock);
                else Row(2, "مدیریت نیروها", "فهرست", () => Open(Page.Team), icon: DayIcon.Team);
                return;
            }

            Title.text = Fa(Slot.DefenderId == null ? Theme.PlaceDefender : Theme.ReplaceDefender);
            Row(0, Theme.CurrentDefender, HeroName(Slot.DefenderId), null, false, DayIcon.Watch);
            if (Slot.DefenderId != null) Theme.SetPortrait(Rows[0].Emblem, Slot.DefenderId);
            int next = 1;
            string post = Id;
            foreach (var hero in Game.Rules.Heroes)
            {
                if (!Game.CanPlaceDefender(post, hero.Id)) continue;
                string source = HeroPost(hero.Id, out _);
                Row(next, hero.DisplayName, source, () =>
                {
                    Game.TryPlaceDefender(post, hero.Id);
                    Refresh();
                });
                Theme.SetPortrait(Rows[next++].Emblem, hero.Id);
            }
            Advice.text = Fa(!Slot.CanAssignDefender ? Theme.PostUnavailable :
                next == 1 ? Theme.RecruitTip : Theme.BalconyTip);
            Row(next, "مدیریت نیروها", "فهرست", () => Open(Page.Team), icon: DayIcon.Team);
        }

        private string HeroPost(string id, out bool movable)
        {
            movable = true;
            for (int n = 0; n < Game.Shelter.Slots.Count; n++)
            {
                var room = Game.Shelter.Slots[n];
                if (room.DefenderId == id) return $"بالکن {FloorNumber(n)}";
                if (room.SpecialistId != id) continue;
                movable = !room.Definition.IsFixed;
                return $"اتاق {FloorNumber(n)}";
            }
            return "آزاد";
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
                Row(0, "بالکن", defender ? "استقرار" : HeroName(Slot.DefenderId, "غیرفعال"), () => Assign(false), defender, DayIcon.Watch);
                Row(1, "داخل اتاق", specialist ? "استقرار" : HeroName(Slot.SpecialistId, "غیرفعال"), () => Assign(true), specialist, DayIcon.Shelter);
                Row(2, "بازگشت", "نیروها", () => Open(Page.Team), icon: DayIcon.Team);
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
                    string post = HeroPost(id, out bool movable);
                    Row(i, hero.DisplayName, post, () => { _hero = id; Refresh(); }, movable);
                    if (movable) Rows[i].Drag.Hero = id;
                }
                Theme.SetPortrait(Rows[i].Emblem, id);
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
            Subtitle.text = Fa($"ورودی پایگاه    /    سطح {Game.BarricadeLevel}");
            Title.text = Fa("تقویت سنگر");
            Advice.text = Fa(Theme.RepairTip);
            Row(0, "حداکثر مقاومت", $"{Game.MaxHealth}", null, false, DayIcon.Gate);
            var next = Game.NextBarricadeTier;
            if (next == null)
            {
                Row(1, "ارتقای سنگر", "بالاترین سطح", null, false, DayIcon.Tools);
                return;
            }

            string upgrade = Game.HasBarbedWire ? "ارتقای سنگر" : "سیم خاردار";
            Buy(1, $"{upgrade}   +{next.HealthBonus - Game.BarricadeHealthBonus}", next.Cost,
                Game.TryUpgradeBarricade, Game.CanUpgradeBarricade, DayIcon.Tools);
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
