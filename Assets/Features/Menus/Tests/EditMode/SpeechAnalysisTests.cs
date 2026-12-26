using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class SpeechAnalysisTests
    {
        private const int Rate = 24000;

        [Test]
        public void ReplacingATakeRebakesItsCurveAndKeepsTheActingDirection()
        {
            AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"Assets/Features/Menus/Voice/mina-menu-{name}.wav");
            var first = Load("04-deny-door-lite");
            var second = Load("08-flank-warning-lite");
            var holder = new GameObject("Speech bake");
            var config = ScriptableObject.CreateInstance<MenuAudioConfig>();
            try
            {
                var broadcast = holder.AddComponent<MenuBroadcast>();
                broadcast.Configure(config, null, null);
                using var settings = new SerializedObject(config);
                var lines = settings.FindProperty("_lines");
                lines.arraySize = 1;
                var entry = lines.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("_emotion").intValue = (int)VoiceEmotion.Determined;
                entry.FindPropertyRelative("_accent").intValue = (int)VoiceEmotion.Angry;
                entry.FindPropertyRelative("_intensity").floatValue = 1f;
                var takes = entry.FindPropertyRelative("_takes");
                takes.arraySize = 1;
                takes.GetArrayElementAtIndex(0).objectReferenceValue = first;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var acting = new FacialActing();
                var direction = config.Lines[0].Expression(acting, .7f);
                broadcast.BakeSpeech();
                using var scene = new SerializedObject(broadcast);
                var track = scene.FindProperty("_tracks").GetArrayElementAtIndex(0);
                Assert.AreEqual(first, track.FindPropertyRelative("Clip").objectReferenceValue);
                int oldLength = track.FindPropertyRelative("Frames").arraySize;

                takes.GetArrayElementAtIndex(0).objectReferenceValue = second;
                settings.ApplyModifiedPropertiesWithoutUndo();
                string before = JsonUtility.ToJson(config);
                broadcast.BakeSpeech();
                Assert.AreEqual(before, JsonUtility.ToJson(config), "Only the scene may receive generated curves");
                scene.Update();
                track = scene.FindProperty("_tracks").GetArrayElementAtIndex(0);
                Assert.AreEqual(second, track.FindPropertyRelative("Clip").objectReferenceValue);
                var frames = track.FindPropertyRelative("Frames");
                Assert.AreNotEqual(oldLength, frames.arraySize);
                Assert.Greater(frames.arraySize, 0);
                Assert.AreEqual(direction, config.Lines[0].Expression(acting, .7f));
                Assert.AreEqual(second, config.Lines[0].PickTake(new System.Random(1)));
                var endpoints = new[] { frames.GetArrayElementAtIndex(0).vector4Value,
                    frames.GetArrayElementAtIndex(frames.arraySize - 1).vector4Value };
                Assert.AreEqual(endpoints[0], VoiceLine.Sample(endpoints, 0f));
                Assert.AreEqual(endpoints[1], VoiceLine.Sample(endpoints, 1f));
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void RadioReactionsUseMostRecentCueRegardlessOfInspectorOrder()
        {
            Assert.IsFalse(new VoiceLine(null).TryGetRadioElapsed(.9f, out _));
            var line = new VoiceLine(null, radioCues: new[] { .75f, .1f, .4f });
            Assert.IsFalse(line.TryGetRadioElapsed(.09f, out _));
            Assert.IsTrue(line.TryGetRadioElapsed(.1f, out float first));
            Assert.AreEqual(0f, first);
            Assert.IsTrue(line.TryGetRadioElapsed(.45f, out float second));
            Assert.AreEqual(.05f, second, .00001f);
            Assert.IsTrue(line.TryGetRadioElapsed(.98f, out float third));
            Assert.AreEqual(.23f, third, .00001f);
        }

        [Test]
        public void NoiseBetweenWordsClosesMouthAndEmphasisChangesMoreSlowly()
        {
            var samples = new float[Rate];
            FillTone(samples, 0, Rate, 6000, .002f);
            FillTone(samples, Rate / 4, Rate / 2, 800, .5f);
            var poses = SpeechAnalysis.Analyze(samples, 1, Rate);
            Assert.That(poses.Length, Is.EqualTo(51));
            Assert.That(poses[0], Is.EqualTo(Vector4.zero));
            Assert.That(poses[50], Is.EqualTo(Vector4.zero));
            Assert.That(poses[18].x, Is.GreaterThan(.85f));
            Assert.That(poses[28].x, Is.Zero);
            Assert.That(poses[28].w, Is.GreaterThan(.05f));
        }

        [Test]
        public void RoundedVowelsOpenVowelsAndSibilantsProduceDifferentPoses()
        {
            var samples = new float[Rate];
            FillTone(samples, 0, Rate / 3, 300, .5f);
            FillTone(samples, Rate / 3, 2 * Rate / 3, 800, .5f);
            FillTone(samples, 2 * Rate / 3, Rate, 5500, .5f);
            var poses = SpeechAnalysis.Analyze(samples, 1, Rate);
            Assert.That(poses[8].y, Is.GreaterThan(.8f));
            Assert.That(poses[25].x, Is.GreaterThan(poses[8].x));
            Assert.That(poses[42].x, Is.LessThan(.25f));
            Assert.That(poses[42].z, Is.GreaterThan(.5f));
        }

        [Test]
        public void QuieterStereoWithInvertedChannelPreservesShapeAndTiming()
        {
            var mono = new float[Rate];
            var stereo = new float[Rate * 2];
            FillTone(mono, Rate / 4, Rate, 500, .8f);
            for (int i = 0; i < Rate; i++)
            {
                stereo[i * 2] = .05f * mono[i];
                stereo[i * 2 + 1] = -stereo[i * 2];
            }
            var expected = SpeechAnalysis.Analyze(mono, 1, Rate);
            var actual = SpeechAnalysis.Analyze(stereo, 2, Rate);
            Assert.That(actual.Length, Is.EqualTo(expected.Length));
            for (int i = 0; i < actual.Length; i++)
                Assert.That(Vector4.Distance(expected[i], actual[i]), Is.LessThan(.001f));
        }

        private static void FillTone(float[] samples, int start, int end, float hz, float gain)
        {
            for (int i = start; i < end; i++)
                samples[i] = gain * Mathf.Sin(2f * Mathf.PI * hz * i / Rate);
        }
    }
}
