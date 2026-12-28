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
