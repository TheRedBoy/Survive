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
    public sealed class MenuPowerTests
    {
        [UnityTest]
        public IEnumerator PowerDipsAndRecoversWhilePausedWithRadioDisabled()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var radio = Object.FindObjectOfType<MenuRadio>();
            var power = radio.GetComponent<MenuPower>();
            Assert.IsNotNull(power);
            var art = radio.GetComponent<RawImage>();
            var backdrop = art.GetComponent<MenuBackdrop>();
            backdrop.enabled = false;
            var shared = art.material;
            backdrop.enabled = true;
            var runtime = art.material;
            Assert.IsTrue(runtime.HasProperty("_PowerDip"));
            Assert.AreNotSame(runtime, shared);

            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                radio.enabled = false;
                power.enabled = false;
                power.enabled = true;
                float start = Time.unscaledTime;
                float peak = 0f;
                while (Time.unscaledTime - start < 6.4f)
                {
                    float dip = runtime.GetFloat("_PowerDip");
                    if (Time.unscaledTime - start < 5f) Assert.AreEqual(0f, dip);
                    peak = Mathf.Max(peak, dip);
                    Assert.AreEqual(0f, shared.GetFloat("_PowerDip"));
                    yield return null;
                }
                Assert.That(peak, Is.InRange(.85f, 1f));
                Assert.AreEqual(0f, runtime.GetFloat("_PowerDip"));
                Assert.AreSame(runtime, art.material);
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
