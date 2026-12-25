#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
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
        public IEnumerator IdleAndBroadcastGestureRunWhilePausedWithRadioDisabled()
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
                bool lifting = false, speaking = false, lowering = false;
                var listening = new Vector4(0f, 0f, 0f, 1f);
                Assert.AreEqual(listening, runtime.GetVector("_MinaHands"));
                float previousLowering = 1f;
                using var settings = new SerializedObject(mina);
                float Seconds(string field) => settings.FindProperty(field).floatValue;
                float liftedAt = Seconds("_firstBroadcast") + Seconds("_gripLead") + Seconds("_raiseSeconds");
                float lowerAt = liftedAt + Seconds("_preRoll") + Seconds("_firstSilentSeconds") + Seconds("_postRoll");
                float releasedAt = lowerAt + Seconds("_lowerSeconds") + Seconds("_gripLead");
                while (Time.unscaledTime - start < releasedAt + .3f)
                {
                    yield return null;
                    float t = Time.unscaledTime - start;
                    var pose = runtime.GetVector("_MinaPose");
                    var face = runtime.GetVector("_MinaFace");
                    var hands = runtime.GetVector("_MinaHands");
                    Assert.AreEqual(Vector4.zero, shared.GetVector("_MinaPose"));
                    Assert.AreEqual(Vector4.zero, shared.GetVector("_MinaFace"));
                    Assert.AreEqual(Vector4.zero, shared.GetVector("_MinaHands"));
                    if (t < Seconds("_firstMapFlex") || t > releasedAt) Assert.AreEqual(listening, hands);
                    if (hands.y > .8f && hands.z < .4f) indexLed = true;
                    if (indexLed && hands.z > .9f) middleFlexed = true;
                    if (t > 2.65f) Assert.AreEqual(0f, hands.y + hands.z);
                    Assert.AreEqual(1f - pose.z, hands.w, .001f);
                    Assert.LessOrEqual(Mathf.Abs(hands.w - previousLowering), 3f * Time.unscaledDeltaTime + .001f);
                    previousLowering = hands.w;
                    if (t < liftedAt && hands.x > .9f && pose.z < .1f) squeezeLed = true;
                    if (t < liftedAt && hands.w > .1f && hands.w < .9f) lifting = true;
                    if (t > liftedAt && t < lowerAt)
                    {
                        Assert.AreEqual(0f, hands.w, .001f);
                        Assert.AreEqual(1f, hands.x);
                        speaking = true;
                    }
                    if (t > lowerAt && hands.w > .1f && hands.w < .9f) lowering = true;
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
                Assert.IsTrue(lifting && speaking && lowering, "Expected lift, sustained speech and return");
                Assert.AreEqual(listening, runtime.GetVector("_MinaHands"));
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

        [UnityTest]
        public IEnumerator ReceiverTracksEachClipsLengthAndBothMargins()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            var runtime = mina.GetComponent<RawImage>().material;
            mina.enabled = false;
            var shortLine = AudioClip.Create("Short line", 2400, 1, 12000, false);
            var longLine = AudioClip.Create("Long line", 9600, 1, 12000, false);
            try
            {
                using var settings = new SerializedObject(mina);
                const float grip = .06f, raise = .18f, before = .12f, after = .16f, lower = .24f;
                settings.FindProperty("_firstBroadcast").floatValue = 0f;
                settings.FindProperty("_gripLead").floatValue = grip;
                settings.FindProperty("_raiseSeconds").floatValue = raise;
                settings.FindProperty("_preRoll").floatValue = before;
                settings.FindProperty("_postRoll").floatValue = after;
                settings.FindProperty("_lowerSeconds").floatValue = lower;
                settings.FindProperty("_broadcastGap").vector2Value = Vector2.zero;
                settings.FindProperty("_speakingClip").objectReferenceValue = shortLine;
                settings.ApplyModifiedPropertiesWithoutUndo();
                mina.enabled = true;
                float start = Time.unscaledTime;
                foreach (var clip in new[] { shortLine, longLine })
                {
                    AudioSource source;
                    do
                    {
                        yield return null;
                        source = mina.GetComponent<AudioSource>();
                        Assert.Less(Time.unscaledTime - start, grip + raise + before + .3f, "Missing playback");
                    } while (!source || source.clip != clip);

                    float played = Time.unscaledTime;
                    Assert.GreaterOrEqual(played - start, grip + raise + before - .001f);
                    Assert.AreEqual(1f, source.pitch);
                    Assert.IsFalse(source.loop);
                    // Refresh the serialized enabled flag after activating Mina above.
                    settings.Update();
                    settings.FindProperty("_speakingClip").objectReferenceValue = longLine;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    Assert.IsTrue(mina.enabled);
                    float lowerAt = played + clip.length + after;
                    do
                    {
                        Assert.AreSame(clip, source.clip);
                        float expected = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - lowerAt) / lower);
                        Assert.AreEqual(expected, runtime.GetVector("_MinaHands").w, .005f);
                        yield return null;
                    } while (Time.unscaledTime < lowerAt + lower + grip);
                    start = Time.unscaledTime;
                }
                mina.enabled = false;
                yield return null;
                Assert.IsNull(mina.GetComponent<AudioSource>());
            }
            finally
            {
                mina.enabled = false;
                Object.Destroy(shortLine);
                Object.Destroy(longLine);
            }
        }

        [UnityTest]
        public IEnumerator SpeakingOverrideReversesInFlightAndSuppressesAutomaticBroadcast()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            var runtime = mina.GetComponent<RawImage>().material;
            mina.enabled = false;
            mina.enabled = true;
            mina.SetSpeaking(true);
            yield return new WaitForSecondsRealtime(.8f);
            Assert.AreEqual(0f, runtime.GetVector("_MinaHands").w, .001f);

            mina.SetSpeaking(false);
            using var settings = new SerializedObject(mina);
            yield return new WaitForSecondsRealtime(settings.FindProperty("_lowerSeconds").floatValue * .5f);
            float halfway = runtime.GetVector("_MinaHands").w;
            Assert.That(halfway, Is.InRange(.1f, .9f));
            mina.SetSpeaking(true);
            yield return null;
            float reversed = runtime.GetVector("_MinaHands").w;
            Assert.Less(reversed, halfway);
            Assert.LessOrEqual(halfway - reversed, 3f * Time.unscaledDeltaTime + .001f);
            yield return new WaitForSecondsRealtime(.5f);
            Assert.AreEqual(0f, runtime.GetVector("_MinaHands").w, .001f);

            mina.SetSpeaking(false);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(1f, runtime.GetVector("_MinaHands").w, "Manual listening should override the first broadcast");
        }
    }
}
#endif
