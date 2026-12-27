#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    internal sealed class MenuAudioPreferencesBackup
    {
        private readonly Dictionary<string, int?> _previous = new Dictionary<string, int?>();

        public MenuAudioPreferencesBackup()
        {
            foreach (string name in new[] { "MasterVolume", "MusicVolume", "SFXVolume", "VoiceVolume", "AmbienceVolume", "Muted" })
            {
                string key = "Survive.Audio." + name;
                _previous[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
                PlayerPrefs.DeleteKey(key);
            }
        }

        public void Restore()
        {
            foreach (var pair in _previous)
            {
                if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                else PlayerPrefs.DeleteKey(pair.Key);
            }
            PlayerPrefs.Save();
        }
    }

    public sealed class MenuAudioSettingsTests
    {
        private MenuAudioPreferencesBackup _preferences;
        private MenuAudioSettings _settings;
        private AudioMixer _mixer;

        [SetUp]
        public void SetUp() => _preferences = new MenuAudioPreferencesBackup();

        [TearDown]
        public void TearDown()
        {
            if (_settings) _settings.Save();
            _preferences.Restore();
        }

        [UnityTest]
        public IEnumerator LiveMixAndMuteSurviveReloadAndResetToOriginalLevels()
        {
            yield return LoadMenu();
            AssertDefaults();
            _settings.SetVolume(AudioChannel.Music, 110);
            Assert.AreEqual(100, _settings.GetVolume(AudioChannel.Music));
            AssertDb("MusicVolume", 6.02f);
            _settings.SetVolume(AudioChannel.SFX, -5);
            Assert.AreEqual(0, _settings.GetVolume(AudioChannel.SFX));
            AssertDb("SFXVolume", -80f);
            _settings.SetVolume(AudioChannel.Voice, 25);
            AssertDb("VoiceVolume", -12.04f);
            _settings.SetVolume(AudioChannel.Ambience, 50);
            AssertDb("AmbienceVolume", -6.02f);
            _settings.Muted = true;
            _settings.SetVolume(AudioChannel.Master, 50);
            AssertDb("MasterVolume", -80f);
            _settings.Save();

            yield return LoadMenu();
            Assert.IsTrue(_settings.Muted);
            Assert.AreEqual(50, _settings.GetVolume(AudioChannel.Master));
            AssertDb("MasterVolume", -80f);
            AssertDb("MusicVolume", 6.02f);
            AssertDb("SFXVolume", -80f);
            AssertDb("VoiceVolume", -12.04f);
            AssertDb("AmbienceVolume", -6.02f);
            _settings.Muted = false;
            AssertDb("MasterVolume", -6.02f);
            _settings.Muted = true;
            _settings.ResetDefaults();
            AssertDefaults();
            _settings.enabled = false;
            Assert.AreEqual(50, PlayerPrefs.GetInt("Survive.Audio.MusicVolume"));
            Assert.AreEqual(0, PlayerPrefs.GetInt("Survive.Audio.Muted"));
        }

        private IEnumerator LoadMenu()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            _settings = Object.FindObjectOfType<MainMenuView>().GetComponent<MenuAudioSettings>();
            Assert.IsNotNull(_settings);
            _mixer = GameObject.Find("/MenuAudio/Music").GetComponent<AudioSource>().outputAudioMixerGroup.audioMixer;
        }

        private void AssertDefaults()
        {
            Assert.IsFalse(_settings.Muted);
            foreach (AudioChannel channel in System.Enum.GetValues(typeof(AudioChannel)))
            {
                Assert.AreEqual(channel == AudioChannel.Music ? 50 : 100, _settings.GetVolume(channel));
                AssertDb(channel + "Volume", 0f);
            }
        }

        private void AssertDb(string parameter, float expected)
        {
            Assert.IsTrue(_mixer.GetFloat(parameter, out float value), parameter);
            Assert.AreEqual(expected, value, .01f, parameter);
        }
    }
}
#endif
