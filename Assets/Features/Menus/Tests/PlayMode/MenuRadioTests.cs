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
        public IEnumerator RadioRepeatsSilentlyWhilePausedAndBackdropOwnsTheRuntimeMaterial()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var radio = Object.FindObjectOfType<MenuRadio>();
            Assert.IsNotNull(radio);
            var art = radio.GetComponent<RawImage>();
            var backdrop = art.GetComponent<MenuBackdrop>();
            Assert.IsNull(radio.GetComponent<AudioSource>());
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                radio.enabled = false;
                backdrop.enabled = false;
                var shared = art.material;
                Assert.IsTrue(shared.HasProperty("_RadioPulse"));
                backdrop.enabled = true;
                radio.enabled = true;
                var runtime = art.material;
                Assert.AreNotSame(shared, runtime);
                Assert.AreEqual(0f, art.material.GetFloat("_RadioPulse"));
                float start = Time.unscaledTime;
                for (int pulse = 0; pulse < 2; pulse++)
                {
                    float minDelay = pulse == 0 ? .6f : 1f;
                    float maxDelay = pulse == 0 ? .6f : 3f;
                    while (Time.unscaledTime - start < maxDelay + .3f && art.material.GetFloat("_RadioPulse") == 0f)
                        yield return null;

                    Assert.That(Time.unscaledTime - start, Is.InRange(minDelay - .01f, maxDelay + .3f));
                    Assert.AreEqual(1f, art.material.GetFloat("_RadioPulse"));
                    Assert.AreEqual(0f, shared.GetFloat("_RadioPulse"));
                    if (pulse == 1) break;
                    start = Time.unscaledTime;
                    yield return new WaitForSecondsRealtime(.5f);
                    Assert.AreEqual(0f, art.material.GetFloat("_RadioPulse"));
                }
                radio.enabled = false;
                Assert.AreSame(runtime, art.material);
                Assert.AreEqual(0f, runtime.GetFloat("_RadioPulse"));
                backdrop.enabled = false;
                Assert.AreSame(shared, art.material);
                yield return null;
                Assert.IsTrue(runtime == null, "Backdrop should release the runtime material");
            }
            finally
            {
                Time.timeScale = previousScale;
                backdrop.enabled = true;
                radio.enabled = true;
            }
        }
    }
}
#endif
