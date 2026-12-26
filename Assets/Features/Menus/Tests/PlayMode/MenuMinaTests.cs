#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
        private static AudioSource Voice => GameObject.Find("/MenuAudio/Voice").GetComponent<AudioSource>();

        [UnityTest]
        public IEnumerator MainMenuPlaysARecordingWithReceiverRaisedUntilOverride()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            float deadline = Time.unscaledTime + 5f;
            var voice = Voice;
            do
            {
                yield return null;
                Assert.Less(Time.unscaledTime, deadline, "Missing first broadcast");
            } while (!voice.isPlaying);

            Assert.IsTrue(AssetDatabase.Contains(voice.clip));
            Assert.AreEqual(0f, mina.GetComponent<RawImage>().material.GetVector("_MinaHands").w, .001f);
            Assert.IsTrue(mina.GetComponent<MenuBroadcast>().IsBroadcasting);
            mina.SetSpeaking(false);
            yield return null;
            Assert.AreSame(voice, Voice);
            Assert.IsFalse(mina.GetComponent<MenuBroadcast>().IsBroadcasting);
            Assert.IsFalse(Voice.isPlaying);
            Assert.IsNull(Voice.clip);
        }

        [UnityTest]
        public IEnumerator RadioCutoutPlaysAtFullVolumeWhileMinaChecksTheReceiverTwice()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            var art = mina.GetComponent<RawImage>().material;
            using var settings = new SerializedObject(mina.GetComponent<MenuBroadcast>());
            var config = (MenuAudioConfig)settings.FindProperty("_config").objectReferenceValue;
            using var audio = new SerializedObject(config);
            var lines = audio.FindProperty("_lines");
            var clip = (AudioClip)lines.GetArrayElementAtIndex(1).FindPropertyRelative("_takes")
                .GetArrayElementAtIndex(0).objectReferenceValue;
            mina.GetComponent<MenuBroadcast>().ConfigureLines(config.Lines[1]);
            float deadline = Time.unscaledTime + 5f;
            var voice = Voice;
            do
            {
                yield return null;
                Assert.Less(Time.unscaledTime, deadline);
            } while (!voice.isPlaying);

            int drops = 0, checks = 0;
            int lastSample = 0;
            bool spoke = false, paused = false, resumed = false, expressive = false;
            deadline = Time.unscaledTime + clip.length + 1f;
            while (voice.isPlaying)
            {
                Assert.Less(Time.unscaledTime, deadline);
                Assert.AreSame(clip, voice.clip);
                Assert.IsFalse(voice.mute);
                Assert.AreEqual(1f, voice.volume);
                int sample = voice.timeSamples;
                Assert.GreaterOrEqual(sample, lastSample);
                lastSample = sample;
                var face = art.GetVector("_MinaFace");
                var hand = art.GetVector("_MinaHands");
                var speech = art.GetVector("_MinaSpeech");
                Assert.AreEqual(1f, speech.w);
                if (speech.x > .4f) spoke = true;
                if (spoke && speech.x < .03f) paused = true;
                if (paused && speech.x > .4f) resumed = true;
                if (art.GetVector("_MinaExpression").z > .3f) expressive = true;
                if (face.w < -.95f && drops == checks)
                    drops++;
                if (face.w > .95f && checks < drops)
                {
                    Assert.Less(face.y, -1.5f);
                    Assert.Greater(face.z, 1.5f);
                    Assert.Greater(hand.w, .2f);
                    Assert.Less(hand.x, .2f);
                    checks++;
                }
                yield return null;
            }
            Assert.Greater(lastSample, clip.samples * .95f, "Playback ended early");
            Assert.IsTrue(resumed, "Mouth should close in a pause and resume with the recording");
            Assert.IsTrue(expressive, "Confusion should lift one eyebrow");
            Assert.AreEqual(2, drops);
            Assert.AreEqual(2, checks);
            Assert.AreEqual(1f, voice.volume);
            Assert.AreEqual(0f, art.GetVector("_MinaHands").w, .001f);
            Assert.AreEqual(0f, art.GetVector("_MinaFace").w);
            mina.enabled = false;
            Assert.AreEqual(Vector4.zero, art.GetVector("_MinaSpeech"));
            Assert.AreEqual(Vector4.zero, art.GetVector("_MinaExpression"));
        }

        [UnityTest]
        public IEnumerator EachCycleShufflesSelectedRecordingsWithoutRepeatingAcrossCycles()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            using var settings = new SerializedObject(mina.GetComponent<MenuBroadcast>());
            var config = (MenuAudioConfig)settings.FindProperty("_config").objectReferenceValue;
            using var audio = new SerializedObject(config);
            var lines = audio.FindProperty("_lines");
            var expected = new (string Take, VoiceEmotion Emotion, VoiceEmotion Accent, bool CheckRadio)[]
            {
                ("04-deny-door-lite", VoiceEmotion.Determined, VoiceEmotion.Angry, false),
                ("05-radio-cutout-raw", VoiceEmotion.Confused, VoiceEmotion.Frustrated, true),
                ("08-flank-warning-lite", VoiceEmotion.Alarmed, VoiceEmotion.Urgent, false),
                ("09-shelter-call-lite", VoiceEmotion.Calm, VoiceEmotion.Urgent, false),
                ("10-aban-school-lite", VoiceEmotion.Sad, VoiceEmotion.Scared, false),
                ("11-defense-call-lite", VoiceEmotion.Urgent, VoiceEmotion.Determined, false)
            };
            Assert.AreEqual(expected.Length, lines.arraySize);
            var clips = new AudioClip[expected.Length];
            for (int i = 0; i < lines.arraySize; i++)
            {
                var line = lines.GetArrayElementAtIndex(i);
                var takes = line.FindPropertyRelative("_takes");
                Assert.AreEqual(1, takes.arraySize);
                clips[i] = (AudioClip)takes.GetArrayElementAtIndex(0).objectReferenceValue;
                Assert.AreEqual($"Assets/Features/Menus/Voice/mina-menu-{expected[i].Take}.wav", AssetDatabase.GetAssetPath(clips[i]));
                Assert.AreEqual((int)expected[i].Emotion, line.FindPropertyRelative("_emotion").intValue);
                Assert.AreEqual((int)expected[i].Accent, line.FindPropertyRelative("_accent").intValue);
                var cues = line.FindPropertyRelative("_radioCues");
                Assert.AreEqual(expected[i].CheckRadio ? 2 : 0, cues.arraySize);
                if (expected[i].CheckRadio)
                {
                    Assert.AreEqual(.071f, cues.GetArrayElementAtIndex(0).floatValue);
                    Assert.AreEqual(.626f, cues.GetArrayElementAtIndex(1).floatValue);
                }
                var track = settings.FindProperty("_tracks").GetArrayElementAtIndex(i);
                Assert.AreEqual(clips[i], track.FindPropertyRelative("Clip").objectReferenceValue);
                var frames = track.FindPropertyRelative("Frames");
                bool animated = false;
                for (int j = 0; j < frames.arraySize && !animated; j++)
                {
                    var pose = frames.GetArrayElementAtIndex(j).vector4Value;
                    animated = pose.x > .1f && pose.w > .1f;
                }
                Assert.IsTrue(animated, $"Missing lip movement and emphasis for {clips[i].name}");
            }

            // Exercise many cycles deterministically without waiting for real-time playback.
            var next = typeof(MenuBroadcast).GetMethod("NextClip", BindingFlags.Instance | BindingFlags.NonPublic);
            var args = new object[] { new System.Random(42) };
            var openers = new HashSet<AudioClip>();
            AudioClip previous = null;
            for (int cycle = 0; cycle < 20; cycle++)
            {
                var played = new AudioClip[clips.Length];
                for (int i = 0; i < lines.arraySize; i++)
                {
                    var clip = (AudioClip)next.Invoke(mina.GetComponent<MenuBroadcast>(), args);
                    Assert.AreNotEqual(previous, clip);
                    played[i] = clip;
                    previous = clip;
                }
                openers.Add(played[0]);
                CollectionAssert.AreEquivalent(clips, played);
            }
            Assert.Greater(openers.Count, 2);
        }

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
                mina.GetComponent<MenuBroadcast>().ConfigureLines(null, new VoiceLine(null));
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
                using var settings = new SerializedObject(mina.GetComponent<MenuBroadcast>());
                using var motion = new SerializedObject(mina);
                float firstFlex = motion.FindProperty("_firstMapFlex").floatValue;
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
                    if (t < firstFlex || t > releasedAt) Assert.AreEqual(listening, hands);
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
                Assert.IsFalse(Voice.isPlaying);
                Assert.IsNull(Voice.clip);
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
                using var settings = new SerializedObject(mina.GetComponent<MenuBroadcast>());
                const float grip = .06f, raise = .18f, before = .12f, after = .16f, lower = .24f;
                settings.FindProperty("_firstBroadcast").floatValue = 0f;
                settings.FindProperty("_gripLead").floatValue = grip;
                settings.FindProperty("_raiseSeconds").floatValue = raise;
                settings.FindProperty("_preRoll").floatValue = before;
                settings.FindProperty("_postRoll").floatValue = after;
                settings.FindProperty("_lowerSeconds").floatValue = lower;
                settings.FindProperty("_broadcastGap").vector2Value = Vector2.zero;
                settings.ApplyModifiedPropertiesWithoutUndo();
                mina.GetComponent<MenuBroadcast>().ConfigureLines(new VoiceLine(shortLine));
                mina.enabled = true;
                float start = Time.unscaledTime;
                foreach (var clip in new[] { shortLine, longLine })
                {
                    var source = Voice;
                    do
                    {
                        yield return null;
                        Assert.Less(Time.unscaledTime - start, grip + raise + before + .3f, "Missing playback");
                    } while (source.clip != clip);

                    float played = Time.unscaledTime;
                    Assert.GreaterOrEqual(played - start, grip + raise + before - .001f);
                    Assert.AreEqual(1f, source.pitch);
                    Assert.IsFalse(source.loop);
                    mina.GetComponent<MenuBroadcast>().ConfigureLines(new VoiceLine(longLine));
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
                Assert.IsFalse(Voice.isPlaying);
                Assert.IsNull(Voice.clip);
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
            using var settings = new SerializedObject(mina.GetComponent<MenuBroadcast>());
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
