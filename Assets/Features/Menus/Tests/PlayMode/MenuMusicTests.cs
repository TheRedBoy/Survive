#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    public sealed class MenuMusicTests
    {
        [UnityTest]
        public IEnumerator MusicStartsAutomaticallyAndLoopsAtHalfVolume()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var music = GameObject.Find("/MenuAudio/Music").GetComponent<AudioSource>();
            var config = AssetDatabase.LoadAssetAtPath<MenuAudioConfig>("Assets/Features/Menus/Audio/MenuAudioConfig.asset");
            Assert.AreSame(config.Music, music.clip);
            Assert.AreEqual("Music", music.outputAudioMixerGroup.name);
            Assert.AreEqual(.5f, music.volume);
            Assert.IsTrue(music.loop);

            float deadline = Time.realtimeSinceStartup + 5f;
            while (!music.isPlaying || music.timeSamples == 0)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Menu music did not start");
                yield return null;
            }

            int halfway = music.clip.samples / 2;
            music.timeSamples = music.clip.samples - music.clip.frequency;
            Assert.Greater(music.timeSamples, halfway, "Failed to seek near the end of the music");
            deadline = Time.realtimeSinceStartup + 5f;
            while (music.timeSamples >= halfway || music.timeSamples == 0)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Menu music did not loop");
                yield return null;
            }
            Assert.IsTrue(music.isPlaying);
            Assert.AreEqual(.5f, music.volume);
        }
    }
}
#endif
