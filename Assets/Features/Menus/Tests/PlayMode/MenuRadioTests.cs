#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuRadioTests
    {
        [UnityTest]
        public IEnumerator RadioPulsesWhilePausedAndRestoresSharedArtworkWhenDisabled()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var radio = Object.FindObjectOfType<MenuRadio>();
            Assert.IsNotNull(radio);
            var art = radio.GetComponent<RawImage>();
            var audio = radio.GetComponent<AudioSource>();
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                radio.enabled = false;
                var shared = art.material;
                Assert.IsTrue(shared.HasProperty("_RadioPulse"));
                radio.enabled = true;
                Assert.AreNotSame(shared, art.material);
                Assert.AreEqual(0f, art.material.GetFloat("_RadioPulse"));
                Assert.IsFalse(audio.playOnAwake);
                Assert.AreEqual(0f, audio.spatialBlend);
                Assert.That(audio.clip.length, Is.InRange(.1f, .25f));
                var samples = new float[audio.clip.samples];
                Assert.IsTrue(audio.clip.GetData(samples, 0));
                float peak = 0f;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert.That(peak, Is.InRange(.02f, .15f));

                float start = Time.unscaledTime;
                while (Time.unscaledTime - start < 4f && art.material.GetFloat("_RadioPulse") == 0f)
                    yield return null;

                Assert.That(Time.unscaledTime - start, Is.GreaterThanOrEqualTo(1.9f));
                Assert.AreEqual(1f, art.material.GetFloat("_RadioPulse"));
                Assert.AreEqual(0f, shared.GetFloat("_RadioPulse"));
                yield return new WaitForSecondsRealtime(.5f);
                Assert.AreEqual(0f, art.material.GetFloat("_RadioPulse"));
                radio.enabled = false;
                Assert.AreSame(shared, art.material);
                Assert.IsNull(audio.clip);
            }
            finally
            {
                Time.timeScale = previousScale;
                radio.enabled = true;
            }
        }
    }
}
#endif
