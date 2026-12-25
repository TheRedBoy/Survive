using System;
using System.IO;
using Survive.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Survive.Menus
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private MenuTheme _theme;
        [SerializeField] private GameObject _home;
        [SerializeField] private Button[] _actions;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _heading;
        [SerializeField] private Button _back;
        [SerializeField] private Text _version;

        private MenuNavigator _navigator;
        private ProgressStore _store;
        private static readonly MenuScreenId[] Screens =
        {
            MenuScreenId.Continue, MenuScreenId.NewGame, MenuScreenId.Endless,
            MenuScreenId.Store, MenuScreenId.Settings, MenuScreenId.Credits
        };

#if UNITY_EDITOR
        public void Configure(MenuTheme theme, GameObject home, Button[] actions,
            GameObject panel, Text heading, Button back, Text version)
        {
            _theme = theme;
            _home = home;
            _actions = actions;
            _panel = panel;
            _heading = heading;
            _back = back;
            _version = version;
        }
#endif

        private void Awake()
        {
            _version.text = "v" + Application.version;
            for (int i = 0; i < Screens.Length; i++)
            {
                int index = i;
                _actions[i].onClick.AddListener(() => Open(index));
                _actions[i].GetComponentInChildren<Text>(true).color = _theme.Ink;
            }
            _back.onClick.AddListener(Back);
            Refresh(new ProgressStore());
        }

        public void Refresh(ProgressStore store)
        {
            _store = store;
            try
            {
                var status = store.Load(out var snapshot);
                _navigator = new MenuNavigator(status, snapshot);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning(ex.Message, this);
                _navigator = new MenuNavigator(ProgressLoadStatus.Corrupt, null);
            }

            _actions[0].gameObject.SetActive(_navigator.CanContinue);
            int primary = _navigator.CanContinue ? 0 : 1;
            for (int i = 0; i < _actions.Length; i++)
                _actions[i].image.color = i == primary ? _theme.Primary : _theme.Normal;
            ShowHome();
        }

        private void Open(int index)
        {
            if (_navigator.Current != MenuScreenId.Home) return;
            var screen = Screens[index];
            if (screen == MenuScreenId.Continue)
                Refresh(_store);
            if (!_navigator.Open(screen)) return;
            if (screen == MenuScreenId.Continue)
            {
                SceneManager.LoadSceneAsync("ShelterDefense", LoadSceneMode.Single);
                return;
            }

            _heading.text = _actions[index].GetComponentInChildren<Text>().text;
            _home.SetActive(false);
            _panel.SetActive(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        private void Back()
        {
            if (_navigator.Current != MenuScreenId.Continue && _navigator.Back()) ShowHome();
        }

        private void ShowHome()
        {
            _panel.SetActive(false);
            _home.SetActive(true);
        }
    }
}
