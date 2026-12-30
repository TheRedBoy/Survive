using TMPro;
using UnityEngine;

namespace Survive.Menus
{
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
