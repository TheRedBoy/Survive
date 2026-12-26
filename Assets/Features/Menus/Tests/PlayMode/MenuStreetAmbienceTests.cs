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
    public sealed class MenuStreetAmbienceTests
    {
        [UnityTest]
        public IEnumerator InspectorCutoffsUpdateBothFiltersDuringPlayback()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var ambience = Object.FindObjectOfType<MenuStreetAmbience>();
            var blast = Object.FindObjectOfType<MenuExplosion>();
            blast.Trigger();
            SetCutoff(ambience, 900f);
            SetCutoff(blast, 1250f);
            yield return null;
            Assert.AreEqual(900f, ambience.GetComponentInChildren<AudioLowPassFilter>().cutoffFrequency, 1f);
            Assert.AreEqual(1250f, blast.transform.Find("Explosion").GetComponent<AudioLowPassFilter>().cutoffFrequency, 1f);
        }

        private static void SetCutoff(Component target, float hz)
        {
            using var settings = new SerializedObject(target);
            settings.FindProperty("_cutoffHz").floatValue = hz;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [UnityTest]
        public IEnumerator StreetBattleLoopsAndDucksDuringMinasBroadcast()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var ambience = Object.FindObjectOfType<MenuStreetAmbience>();
            var mina = Object.FindObjectOfType<MenuMina>();
            var street = ambience.GetComponentInChildren<AudioSource>();
            Assert.AreEqual("Assets/Features/Menus/Audio/StreetBattle.mp3", AssetDatabase.GetAssetPath(street.clip));
            Assert.IsTrue(street.loop);
            Assert.AreEqual(0f, street.spatialBlend);
            Assert.That(street.GetComponent<AudioLowPassFilter>().cutoffFrequency, Is.InRange(1000f, 3000f));
            Assert.IsNull(street.GetComponent<AudioListener>());
            Assert.IsNull(ambience.GetComponent<AudioLowPassFilter>());
            Assert.IsNull(mina.GetComponent<AudioLowPassFilter>());

            float normal = 0f;
            float deadline = Time.unscaledTime + 5f;
            AudioSource voice;
            do
            {
                yield return null;
                Assert.Less(Time.unscaledTime, deadline, "Missing first broadcast");
                Assert.IsTrue(street.isPlaying);
                normal = Mathf.Max(normal, street.volume);
                voice = mina.GetComponent<AudioSource>();
            } while (!voice || !voice.isPlaying);

            float quietest = normal;
            deadline = Time.unscaledTime + voice.clip.length + 1f;
            while (voice.isPlaying)
            {
                Assert.Less(Time.unscaledTime, deadline);
                Assert.IsTrue(street.isPlaying);
                Assert.AreEqual(1f, voice.volume);
                quietest = Mathf.Min(quietest, street.volume);
                yield return null;
            }
            Assert.Greater(quietest, normal * .3f);
            Assert.Less(quietest, normal);
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsTrue(street.isPlaying);
            Assert.AreEqual(normal, street.volume, .001f);
            street.timeSamples = street.clip.samples - street.clip.frequency / 4;
            deadline = Time.unscaledTime + 1f;
            while (street.timeSamples > street.clip.samples / 2)
            {
                Assert.Less(Time.unscaledTime, deadline, "Street audio did not loop");
                yield return null;
            }
            yield return null;
            Assert.Less(street.volume, normal * .5f, "Opening burst should fade in on every loop");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(normal, street.volume, .001f);
            ambience.enabled = false;
            Assert.IsFalse(street.isPlaying);
        }
    }
}
#endif
