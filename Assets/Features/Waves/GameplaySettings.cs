using UnityEngine;

namespace Survive.Waves
{
    public static class GameplaySettings
    {
        public const string ZombiePassThroughKey = "Survive.Gameplay.ZombiePassThrough";

        public static bool ZombiePassThrough
        {
            get => PlayerPrefs.GetInt(ZombiePassThroughKey, 1) != 0;
            set
            {
                if (ZombiePassThrough == value) return;
                PlayerPrefs.SetInt(ZombiePassThroughKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
