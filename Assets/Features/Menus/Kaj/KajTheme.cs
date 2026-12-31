using TMPro;
using Survive.Shelter;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    public enum DayIcon { Shelter, Team, Gate, Tools, Ammo, Clear, Coins, Watch, Lock, None }

    [CreateAssetMenu(menuName = "Survive/Kaj theme")]
    public sealed class KajTheme : ScriptableObject
    {
        public TMP_FontAsset Font;
        public Color Ink = new Color32(16, 25, 30, 255);
        public Color Panel = new Color32(27, 40, 45, 255);
        public Color Tile = new Color32(44, 60, 64, 255);
        public Color Paper = new Color32(255, 242, 211, 255);
        public Color Muted = new Color32(182, 198, 191, 255);
        public Color Gold = new Color32(255, 190, 83, 255);
        public Color Mint = new Color32(123, 222, 187, 255);
        public Color Signal = new Color32(193, 61, 37, 255);
        [Range(.8f, 1.2f)] public float TypeScale = 1;

        public string NeedsDefender = "مدافع مستقر کن";

        [Header("Management artwork • normalized UVs from bottom left")]
        public Texture2D Banners, Icons;
        public Rect ClearanceArt, DefenseArt, ConstructionArt;
        public Texture2D TeamBanner;
        public Rect TeamArt = new Rect(0, 0, 1, 1);
        public Rect SkylineArt;
        [Header("Night action illustrations")]
        public Texture2D NightActions;
        public Texture2D ProjectorIcon;
        public string ProjectorLabel = "نور فرابنفش";
        public Color UvAccent = new Color32(210, 178, 255, 255);
        public Color UvBeam = new Color32(144, 78, 255, 255);
        [Range(.1f, 1f)] public float UvPreviewOpacity = .48f;
        public Rect RepairArt, SpotlightArt;
        [Header("Management icons")]
        public Rect[] IconRegions;
        public DayIcon[] TabIcons;
        [System.Serializable]
        public struct BlueprintArt
        {
            public RoomBlueprintDefinition Blueprint;
            public DayIcon Icon;
        }
        public BlueprintArt[] BlueprintIcons;
        [System.Serializable]
        public struct Portrait
        {
            public HeroDefinition Hero;
            public Rect Region;
        }
        public Texture2D Roster;
        public Portrait[] Portraits;
        [Range(24, 64)] public float PortraitSize = 54;
        [Range(24, 64)] public float ActionIconSize = 60;
        [Header("Button finishes")]
        public Color Steel = new Color32(57, 78, 84, 255);
        public Color Rim = new Color32(100, 128, 128, 255);
        public Color Brass = new Color32(201, 123, 39, 255);
        [Min(0)] public float Corner = 9;
        [Min(0)] public float Border = 1.5f;

        public DayIcon IconFor(string id)
        {
            foreach (var art in BlueprintIcons)
                if (art.Blueprint && art.Blueprint.Id == id) return art.Icon;
            return DayIcon.Tools;
        }

        public void SetIcon(RawImage image, DayIcon icon)
        {
            image.enabled = icon != DayIcon.None;
            if (!image.enabled) return;
            image.texture = Icons;
            image.uvRect = IconRegions[(int)icon];
        }

        public void SetPortrait(RawImage image, string heroId)
        {
            foreach (var portrait in Portraits)
            {
                if (!portrait.Hero || portrait.Hero.Id != heroId) continue;
                image.rectTransform.sizeDelta = Vector2.one * PortraitSize;
                image.texture = Roster;
                image.uvRect = portrait.Region;
                image.color = Color.white;
                image.enabled = true;
                return;
            }
            SetIcon(image, DayIcon.Team);
        }

        [Header("Day room targets")]
        public Color RoomOutline = new Color32(255, 242, 211, 160);
        public Color SelectedRoomFill = new Color32(255, 190, 83, 24);
        public string ClearAction = "پاکسازی آوار";
        public string ClearRoomTip = "با پاکسازی، اتاق برای ساخت آماده می‌شود";
        public string BuildTitle = "انتخاب نقشه";
        public string NoBuildOptions = "نقشه‌ای برای ساخت در دسترس نیست";

        [Header("Day balconies")]
        public Color BalconyOutline = new Color32(123, 222, 187, 200);
        public string BlockedBalcony = "راه بالکن بسته است";
        public string ViewBlockedRoom = "مشاهده اتاق";
        public string PostUnavailable = "جایگاه تیرانداز هنوز آماده نیست";
        public string ClearBalconyTip = "اول راه بالکن را با پاکسازی اتاق‌های این طبقه باز کن";
        public string PlaceDefender = "استقرار مدافع";
        public string ReplaceDefender = "تعویض مدافع";
        public string CurrentDefender = "مدافع فعلی";
        public string BalconyTip = "برای استقرار یا جابه‌جایی، نیرو را انتخاب کن";
        public string RecruitTip = "برای انتخاب مدافع دیگر، نیروی تازه استخدام کن";

        [Header("Mina / Persian copy")]
        public string ClearTitle = "راه را باز کن";
        public string ClearTip = "با پاکسازی، بالکن برای دفاع آماده می‌شود";
        public string BuildTip = "ساخت اتاق و استخدام دو خرید جدا هستند";
        public string RetrofitTip = "با تغییر کاربری، جایگاه بالکن حفظ می‌شود";
        public string CommandTip = "من اینجا می‌مانم و دفاع را هماهنگ می‌کنم";
        public string TeamTip = "نیرو را انتخاب کن یا روی طبقه بکش";
        public string RepairTip = "برای تعمیر سنگر در نبرد از برق استفاده کن";
    }
}
