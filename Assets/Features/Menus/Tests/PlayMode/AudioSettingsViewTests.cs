#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class AudioSettingsViewTests
    {
        private MenuAudioPreferencesBackup _preferences;
        private MainMenuView _menu;
        private MenuAudioSettings _settings;
        private AudioSettingsView _panel;

        [UnitySetUp]
        public IEnumerator OpenSettings()
        {
            _preferences = new MenuAudioPreferencesBackup();
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            _menu = Object.FindObjectOfType<MainMenuView>();
            _settings = Object.FindObjectOfType<MenuAudioSettings>();
            _panel = _menu.GetComponentInChildren<AudioSettingsView>(true);
            Assert.IsFalse(_panel.isActiveAndEnabled);
            Click("SettingsButton");
            Assert.IsTrue(_panel.isActiveAndEnabled);
        }

        [TearDown]
        public void RestorePreferences()
        {
            try
            {
                if (_panel != null) _panel.gameObject.SetActive(false);
                if (_settings != null) _settings.Save();
            }
            finally
            {
                _preferences.Restore();
            }
        }

        [Test]
        public void SettingsExcludePassThroughAndKeepMuteUsable()
        {
            var toggles = _panel.GetComponentsInChildren<Toggle>(true);
            Assert.IsFalse(toggles.Any(toggle => toggle.name == "ZombiePassThroughToggle"));
            var mute = toggles.Single(toggle => toggle.name == "MuteToggle");
            Assert.IsTrue(mute.isActiveAndEnabled && mute.IsInteractable());
            bool expected = !_settings.Muted;
            mute.isOn = expected;
            Assert.AreEqual(expected, _settings.Muted);
        }

        [Test]
        public void SlidersUpdateTheirChannelsAndReopenReflectsCurrentSettings()
        {
            foreach (AudioChannel channel in System.Enum.GetValues(typeof(AudioChannel)))
            {
                var slider = VolumeSlider(channel);
                Assert.IsTrue(slider.wholeNumbers);
                Assert.AreEqual(0, slider.minValue);
                Assert.AreEqual(100, slider.maxValue);
                int percent = 12 + (int)channel;
                slider.value = percent;
                Assert.AreEqual(percent, _settings.GetVolume(channel));
                AssertPercentage(slider, percent);
            }

            var mute = _panel.GetComponentInChildren<Toggle>();
            mute.isOn = true;
            Assert.IsTrue(_settings.Muted);
            Click("SettingsBackButton");
            Assert.IsFalse(_panel.isActiveAndEnabled);
            Assert.AreEqual(12, PlayerPrefs.GetInt("Survive.Audio.MasterVolume"));
            _settings.SetVolume(AudioChannel.Master, 74);
            Click("SettingsButton");
            AssertPercentage(VolumeSlider(AudioChannel.Master), 74);
            Assert.IsTrue(mute.isOn);
        }

        [Test]
        public void CancelAndBackPreserveChangesAndOnlyConfirmResets()
        {
            var music = VolumeSlider(AudioChannel.Music);
            var mute = _panel.GetComponentInChildren<Toggle>();
            music.value = 0;
            mute.isOn = true;

            Click("ResetButton");
            Assert.IsFalse(music.IsInteractable());
            Assert.IsFalse(mute.IsInteractable());
            Click("CancelButton");
            Assert.IsTrue(music.IsInteractable());
            Assert.AreEqual(0, _settings.GetVolume(AudioChannel.Music));
            Click("ResetButton");
            _menu.Back();
            Assert.IsTrue(_panel.isActiveAndEnabled);
            Assert.IsTrue(music.IsInteractable());
            Assert.IsTrue(_settings.Muted);
            AssertPercentage(music, 0);

            Click("ResetButton");
            Click("ConfirmButton");
            Assert.IsTrue(music.IsInteractable());
            Assert.IsFalse(mute.isOn);
            Assert.IsFalse(_settings.Muted);
            Assert.AreEqual(50, _settings.GetVolume(AudioChannel.Music));
            AssertPercentage(music, 50);
            _menu.Back();
            Assert.IsFalse(_panel.isActiveAndEnabled);
        }

        private void Click(string name)
        {
            var button = _menu.GetComponentsInChildren<Button>().Single(b => b.name == name);
            Assert.IsTrue(button.IsInteractable(), name);
            button.onClick.Invoke();
        }

        private Slider VolumeSlider(AudioChannel channel) =>
            _panel.GetComponentsInChildren<Slider>().Single(s => s.name == channel + "Slider");

        private static void AssertPercentage(Slider slider, int percent)
        {
            Assert.AreEqual(percent, slider.value);
            var label = slider.transform.parent.Find("Value").GetComponent<TMP_Text>();
            Assert.AreEqual(percent + "%", label.text);
        }
    }
}
#endif
