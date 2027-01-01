using Survive.Waves;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    public sealed class GameplaySettingsView : MonoBehaviour
    {
        [SerializeField] private Button _audioTab;
        [SerializeField] private Button _gameTab;
        [SerializeField] private GameObject _audio;
        [SerializeField] private GameObject _game;
        [SerializeField] private Toggle _passThrough;
        [SerializeField] private Color _highlight;

#if UNITY_EDITOR
        public void Configure(Button audioTab, Button gameTab, GameObject audio, GameObject game,
            Toggle passThrough, Color highlight)
        {
            _audioTab = audioTab;
            _gameTab = gameTab;
            _audio = audio;
            _game = game;
            _passThrough = passThrough;
            _highlight = highlight;
        }
#endif

        private void Awake()
        {
            _audioTab.onClick.AddListener(() => ShowGame(false));
            _gameTab.onClick.AddListener(() => ShowGame(true));
            _passThrough.onValueChanged.AddListener(value => GameplaySettings.ZombiePassThrough = value);
        }

        private void OnEnable() => ShowGame(false);

        private void ShowGame(bool selected)
        {
            if (selected) _passThrough.SetIsOnWithoutNotify(GameplaySettings.ZombiePassThrough);
            _audio.SetActive(!selected);
            _game.SetActive(selected);
            _audioTab.image.color = selected ? Color.clear : _highlight;
            _gameTab.image.color = selected ? _highlight : Color.clear;
        }
    }
}
