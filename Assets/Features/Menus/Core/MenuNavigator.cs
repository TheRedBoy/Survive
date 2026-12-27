using Survive.Persistence;

namespace Survive.Menus
{
    public enum MenuScreenId
    {
        Home,
        Continue,
        NewGame,
        Endless,
        Store,
        Settings,
        Credits,
        Exit
    }

    public sealed class MenuNavigator
    {
        public bool CanContinue { get; }
        public MenuScreenId Current { get; private set; } = MenuScreenId.Home;

        public MenuNavigator(ProgressLoadStatus status, ProgressSnapshot snapshot)
        {
            // ShelterDefense starts at wave 1 with zero supplies and no purchases.
            CanContinue = status == ProgressLoadStatus.Loaded && snapshot != null &&
                (snapshot.CurrentWave > 1 || snapshot.WalletBalance > 0 ||
                 snapshot.ClearedRoomIds.Count > 0 || snapshot.HasBarbedWire ||
                 snapshot.HasHiredFloor2Defender || snapshot.IsFloor2DefenderAssigned);
        }

        public bool Open(MenuScreenId screen)
        {
            if (Current != MenuScreenId.Home || screen <= MenuScreenId.Home || screen > MenuScreenId.Exit)
                return false;
            if (screen == MenuScreenId.Continue && !CanContinue)
                return false;

            Current = screen;
            return true;
        }

        public bool Back()
        {
            if (Current == MenuScreenId.Home)
                return false;

            Current = MenuScreenId.Home;
            return true;
        }
    }
}
