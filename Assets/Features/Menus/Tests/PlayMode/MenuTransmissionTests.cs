#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuTransmissionTests
    {
        [UnityTest]
        public IEnumerator FirstBroadcastPlaysOnePressAndOneReleaseWithoutOverlappingSpeech()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            var art = mina.GetComponent<RawImage>().material;
            var playback = new List<string>();
            AudioClip previous = null;
            bool spoke = false;
            float deadline = Time.unscaledTime + 5f;
            while (true)
            {
                yield return null;
                Assert.Less(Time.unscaledTime, deadline, "First broadcast did not finish");
                var voice = mina.GetComponent<AudioSource>();
                var child = mina.transform.Find("Radio Signals");
                var signal = child ? child.GetComponent<AudioSource>() : null;
                bool speaking = voice && voice.isPlaying;
                bool signalling = signal && signal.isPlaying;
                Assert.IsFalse(speaking && signalling, "Radio signals must leave Mina's voice clear");

                var current = speaking ? voice.clip : signalling ? signal.clip : null;
                if (current && current != previous)
                {
                    playback.Add(speaking ? "Voice" : current.name);
                    if (speaking && !spoke)
                    {
                        deadline += current.length;
                        spoke = true;
                    }
                }
                previous = current;
                if (spoke && !current && art.GetVector("_MinaHands").w == 1f)
                    break;
            }

            CollectionAssert.AreEqual(new[] { "RadioPress", "Voice", "RadioRelease" }, playback);
        }
    }
}
#endif
