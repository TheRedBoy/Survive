using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    public sealed class AudioSettingsView : MonoBehaviour
    {
        [SerializeField] private MenuAudioSettings _settings;
        [SerializeField] private Slider[] _sliders;
        [SerializeField] private TMP_Text[] _values;
        [SerializeField] private Toggle _mute;
        [SerializeField] private Button _reset;
        [SerializeField] private GameObject _confirmation;
        [SerializeField] private Button _confirm;
        [SerializeField] private Button _cancel;
        [SerializeField] private CanvasGroup _controls;

#if UNITY_EDITOR
        public void Configure(MenuAudioSettings settings, Slider[] sliders, TMP_Text[] values,
            Toggle mute, Button reset, GameObject confirmation, Button confirm, Button cancel,
            CanvasGroup controls)
        {
            _settings = settings;
            _sliders = sliders;
            _values = values;
            _mute = mute;
            _reset = reset;
            _confirmation = confirmation;
            _confirm = confirm;
            _cancel = cancel;
            _controls = controls;
        }
#endif

        private void Awake()
        {
            for (int i = 0; i < _sliders.Length; i++)
            {
                var channel = (AudioChannel)i;
                _sliders[i].onValueChanged.AddListener(value => ChangeVolume(channel, value));
            }
            _mute.onValueChanged.AddListener(muted => _settings.Muted = muted);
            _reset.onClick.AddListener(() => SetConfirmation(true));
            _cancel.onClick.AddListener(() => SetConfirmation(false));
            _confirm.onClick.AddListener(ConfirmReset);
        }

        private void OnEnable()
        {
            SetConfirmation(false);
            Refresh();
        }

        private void OnDisable()
        {
            if (_settings != null) _settings.Save();
        }

        private void ChangeVolume(AudioChannel channel, float value)
        {
            int percent = Mathf.RoundToInt(value);
            _settings.SetVolume(channel, percent);
            _values[(int)channel].SetText("{0}%", percent);
        }

        private void Refresh()
        {
            for (int i = 0; i < _sliders.Length; i++)
            {
                int percent = _settings.GetVolume((AudioChannel)i);
                _sliders[i].SetValueWithoutNotify(percent);
                _values[i].SetText("{0}%", percent);
            }
            _mute.SetIsOnWithoutNotify(_settings.Muted);
        }

        private void SetConfirmation(bool visible)
        {
            _controls.interactable = !visible;
            _controls.blocksRaycasts = !visible;
            _confirmation.SetActive(visible);
        }

        public bool DismissConfirmation()
        {
            if (!_confirmation.activeSelf) return false;
            SetConfirmation(false);
            return true;
        }

        private void ConfirmReset()
        {
            if (!DismissConfirmation()) return;
            _settings.ResetDefaults();
            Refresh();
        }
    }
}
