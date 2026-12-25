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
    public sealed class MenuMinaTests
    {
        [UnityTest]
        public IEnumerator IdleBreathBlinkGlanceAndGripRunWhilePausedWithRadioDisabled()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var radio = Object.FindObjectOfType<MenuRadio>();
            var mina = radio.GetComponent<MenuMina>();
            Assert.IsNotNull(mina);
            var art = radio.GetComponent<RawImage>();
            var backdrop = art.GetComponent<MenuBackdrop>();
            backdrop.enabled = false;
            var shared = art.material;
            backdrop.enabled = true;
            var runtime = art.material;
            Assert.AreNotSame(shared, runtime);
            Assert.IsTrue(runtime.HasProperty("_MinaPose"));
            Assert.IsTrue(runtime.HasProperty("_MinaFace"));
            Assert.IsTrue(runtime.HasProperty("_MinaHands"));

            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                radio.enabled = false;
                mina.enabled = false;
                mina.enabled = true;
                float start = Time.unscaledTime;
                Vector4 peak = Vector4.zero;
                float lag = 0f;
                bool closed = false, reopened = false, glanced = false, returned = false;
                bool indexLed = false, middleFlexed = false, squeezeLed = false;
                while (Time.unscaledTime - start < 7.3f)
                {
                    yield return null;
                    float t = Time.unscaledTime - start;
                    var pose = runtime.GetVector("_MinaPose");
                    var face = runtime.GetVector("_MinaFace");
                    var hands = runtime.GetVector("_MinaHands");
                    Assert.AreEqual(Vector4.zero, shared.GetVector("_MinaPose"));
                    Assert.AreEqual(Vector4.zero, shared.GetVector("_MinaFace"));
                    Assert.AreEqual(Vector4.zero, shared.GetVector("_MinaHands"));
                    if (t < 1.15f) Assert.AreEqual(Vector4.zero, hands);
                    if (hands.y > .8f && hands.z < .4f) indexLed = true;
                    if (indexLed && hands.z > .9f) middleFlexed = true;
                    if (t > 2.65f && t < 5.5f) Assert.AreEqual(Vector4.zero, hands);
                    if (t < 6.3f && hands.x > .9f && pose.z < .4f) squeezeLed = true;
                    peak = Vector4.Max(peak, pose);
                    lag = Mathf.Max(lag, pose.x - pose.y);
                    if (t < 1.79f) Assert.AreEqual(0f, face.x);
                    if (t < 2f && face.x == 1f) closed = true;
                    if (closed && t < 2.2f && face.x == 0f) reopened = true;
                    if (face.y > 1.5f && face.z < 0f && pose.w > .8f) glanced = true;
                    if (glanced && face.y == 0f && face.z == 0f && pose.w == 0f) returned = true;
                }

                Assert.Greater(peak.x, .9f);
                Assert.Greater(peak.y, .9f);
                Assert.Greater(lag, .1f);
                Assert.IsTrue(reopened, "Expected a full blink followed by open eyes");
                Assert.IsTrue(returned, "Expected the gaze and head to return after looking away");
                Assert.Greater(peak.z, .9f, "Missing microphone adjustment");
                Assert.IsTrue(middleFlexed, "Expected the middle finger to follow the index finger on the map");
                Assert.IsTrue(squeezeLed, "Expected the fingers to tighten before the microphone rises");
                Assert.AreEqual(Vector4.zero, runtime.GetVector("_MinaHands"), "Both hands should relax");
                runtime.SetVector("_MinaHands", new Vector4(1f, 1f, 1f, 0f));
                mina.enabled = false;
                Assert.AreSame(runtime, art.material);
                Assert.AreEqual(Vector4.zero, runtime.GetVector("_MinaPose"));
                Assert.AreEqual(Vector4.zero, runtime.GetVector("_MinaFace"));
                Assert.AreEqual(Vector4.zero, runtime.GetVector("_MinaHands"));
            }
            finally
            {
                Time.timeScale = previousScale;
                radio.enabled = true;
                mina.enabled = true;
            }
        }
    }
}
#endif
