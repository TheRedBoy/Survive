using UnityEngine;

namespace Survive.Waves
{
    public static class GameplaySettings
    {
        public const string ZombiePassThroughKey = "Survive.Gameplay.ZombiePassThrough";

        public const string HealthBarsKey = "Survive.Gameplay.ShowHealthBars";
        public const string DamageNumbersKey = "Survive.Gameplay.ShowDamageNumbers";

        public static bool ZombiePassThrough
        {
            get => IsEnabled(ZombiePassThroughKey);
            set => SetEnabled(ZombiePassThroughKey, value);
        }

        public static bool ShowHealthBars
        {
            get => IsEnabled(HealthBarsKey);
            set => SetEnabled(HealthBarsKey, value);
        }

        public static bool ShowDamageNumbers
        {
            get => IsEnabled(DamageNumbersKey);
            set => SetEnabled(DamageNumbersKey, value);
        }

        private static bool IsEnabled(string key) => PlayerPrefs.GetInt(key, 1) != 0;

        private static void SetEnabled(string key, bool value)
        {
            if (IsEnabled(key) == value) return;
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
