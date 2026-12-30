using System;
using System.IO;
using Survive.Persistence;
using Survive.Shared.UI;
using Survive.Shelter;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Survive.Menus
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private MenuTheme _theme;
        [SerializeField] private ShelterDefinition _definition;
        [SerializeField] private GameObject _home;
        [SerializeField] private ScreenBinding[] _actions;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private Button _back;
        [SerializeField] private TMP_Text _version;

        private MenuNavigator _navigator;
        private CampaignValidator _validator;
        private ProgressStore _store;
        private bool _startingNewGame;

        [Serializable]
        public sealed class ScreenBinding
        {
            [SerializeField] private MenuScreenId _screen;
            [SerializeField] private Button _button;
            [Tooltip("Leave empty to use the shared placeholder. Wire a custom panel's return button to MainMenuView.Back.")]
            [SerializeField] private GameObject _panel;

            public MenuScreenId Screen => _screen;
            public Button Button => _button;
            public GameObject Panel => _panel;

            public ScreenBinding(MenuScreenId screen, Button button, GameObject panel = null)
            {
                _screen = screen;
                _button = button;
                _panel = panel;
            }
        }

#if UNITY_EDITOR
        public void Configure(MenuTheme theme, ShelterDefinition definition, GameObject home, ScreenBinding[] actions,
            GameObject panel, TMP_Text heading, Button back, TMP_Text version)
        {
            _theme = theme;
            _definition = definition;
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
            foreach (var action in _actions)
            {
                action.Button.onClick.AddListener(() => Open(action));
                action.Button.GetComponentInChildren<TMP_Text>(true).color = _theme.Ink;
            }
            _back.onClick.AddListener(Back);
            _validator = new CampaignValidator(_definition.CreateRules());
            Refresh(new ProgressStore());
        }

        public void Refresh(ProgressStore store)
        {
            _store = store;
            try
            {
                var status = store.Load(out var snapshot);
                _navigator = new MenuNavigator(status, snapshot, _validator);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning(ex.Message, this);
                _navigator = new MenuNavigator(ProgressLoadStatus.Corrupt, null, _validator);
            }

            var primary = _navigator.CanContinue ? MenuScreenId.Continue : MenuScreenId.NewGame;
            foreach (var action in _actions)
            {
                if (action.Screen == MenuScreenId.Continue)
                    action.Button.gameObject.SetActive(_navigator.CanContinue);
                action.Button.image.color = action.Screen == primary ? _theme.Primary : _theme.Normal;
            }
            ShowHome();
            if (_navigator.Current == MenuScreenId.SaveRecovery)
            {
                _heading.text = PersianTextShaper.Shape(_navigator.LoadStatus == ProgressLoadStatus.Corrupt
                    ? "ذخیره خوانده نشد" : "نسخه ذخیره ناسازگار است");
                _home.SetActive(false);
                _panel.SetActive(true);
            }
        }

        private void Open(ScreenBinding action)
        {
            if (_navigator.Current != MenuScreenId.Home) return;
            var screen = action.Screen;
            if (screen == MenuScreenId.Continue)
                Refresh(_store);
            if (!_navigator.Open(screen)) return;
            if (screen == MenuScreenId.NewGame && TryStartNewGame(false)) return;
            if (screen == MenuScreenId.Continue)
            {
                SceneManager.LoadSceneAsync("ShelterDefense", LoadSceneMode.Single);
                return;
            }

            if (action.Panel == null)
                _heading.text = action.Button.GetComponentInChildren<TMP_Text>().text;
            _home.SetActive(false);
            (action.Panel != null ? action.Panel : _panel).SetActive(true);
        }

        public void ConfirmNewGame()
        {
            if (_navigator.Current != MenuScreenId.NewGame || _startingNewGame || _panel.activeSelf) return;
            TryStartNewGame(true);
        }

        // Return false only when the player must approve replacing the current save.
        private bool TryStartNewGame(bool confirmed)
        {
            try
            {
                if (!NewGameIntro.IsAvailable)
                    throw new InvalidOperationException("Missing opening or shelter scene in Build Settings.");

                var start = _definition.CreateRules().CreateStartingSnapshot(0);
                if (!_store.TryStartNewGame(start, _validator.IsValid, _validator.HasProgress, confirmed))
                    return false;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is InvalidOperationException)
            {
                Debug.LogWarning(ex.Message, this);
                ShowHome();
                _home.SetActive(false);
                _heading.text = PersianTextShaper.Shape("شروع بازی ممکن نشد");
                _panel.SetActive(true);
                return true;
            }

            _startingNewGame = true;
            NewGameIntro.Play();
            return true;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        public void Back()
        {
            if (_startingNewGame) return;
            if (_navigator.Current == MenuScreenId.Home)
            {
                foreach (var action in _actions)
                {
                    if (action.Screen != MenuScreenId.Exit) continue;
                    Open(action);
                    break;
                }
                return;
            }

            if (_navigator.Current == MenuScreenId.Settings &&
                GetComponentInChildren<AudioSettingsView>() is AudioSettingsView audio &&
                audio.DismissConfirmation()) return;
            if (_navigator.Current != MenuScreenId.Continue && _navigator.Back()) ShowHome();
        }

        public void ConfirmExit()
        {
            if (_navigator?.Current != MenuScreenId.Exit) return;
            if (TryGetComponent<MenuAudioSettings>(out var settings)) settings.Save();
#if UNITY_EDITOR
            if (Application.isBatchMode)
            {
                Debug.Log("Exit requested.", this);
                return;
            }

            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        private void ShowHome()
        {
            foreach (var action in _actions)
                if (action.Panel != null) action.Panel.SetActive(false);
            _panel.SetActive(false);
            _home.SetActive(true);
        }
    }
}
