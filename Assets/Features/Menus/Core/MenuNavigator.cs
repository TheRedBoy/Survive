using Survive.Persistence;
using Survive.Shelter;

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
        Exit,
        SaveRecovery
    }

    public sealed class MenuNavigator
    {
        public bool CanContinue { get; }
        public ProgressLoadStatus LoadStatus { get; }
        public MenuScreenId Current { get; private set; } = MenuScreenId.Home;

        public MenuNavigator(ProgressLoadStatus status, ProgressSnapshot snapshot, CampaignValidator validator)
        {
            LoadStatus = status == ProgressLoadStatus.Loaded && !validator.IsValid(snapshot)
                ? ProgressLoadStatus.Corrupt : status;
            CanContinue = LoadStatus == ProgressLoadStatus.Loaded && validator.HasProgress(snapshot);
            if (LoadStatus == ProgressLoadStatus.Corrupt || LoadStatus == ProgressLoadStatus.UnsupportedVersion)
                Current = MenuScreenId.SaveRecovery;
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
