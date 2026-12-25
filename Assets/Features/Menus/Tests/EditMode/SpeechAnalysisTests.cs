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
            var line = new VoiceLine(first, VoiceEmotion.Determined, VoiceEmotion.Angry);
            line.Bake();
            var oldFrames = line.FramesFor(first);
            Assert.AreSame(oldFrames, line.FramesFor(first));
            var acting = new FacialActing();
            var direction = line.Expression(acting, .7f);
            var holder = new GameObject("Speech bake", typeof(RectTransform));
            try
            {
                var mina = holder.AddComponent<MenuMina>();
                mina.ConfigureLines(line);
                using var settings = new SerializedObject(mina);
                settings.FindProperty("_lines").GetArrayElementAtIndex(0).FindPropertyRelative("_takes")
                    .GetArrayElementAtIndex(0).objectReferenceValue = second;
                settings.ApplyModifiedPropertiesWithoutUndo();
                mina.BakeSpeech();
                settings.Update();
                var entry = settings.FindProperty("_lines").GetArrayElementAtIndex(0);
                var track = entry.FindPropertyRelative("_tracks").GetArrayElementAtIndex(0);
                Assert.AreEqual(second, track.FindPropertyRelative("Clip").objectReferenceValue);
                Assert.AreNotEqual(oldFrames.Length, track.FindPropertyRelative("Frames").arraySize);
                var copy = JsonUtility.FromJson<VoiceLine>(JsonUtility.ToJson(line));
                Assert.AreEqual(direction, copy.Expression(acting, .7f));
                Assert.AreEqual(second, copy.PickTake(new System.Random(1)));
                var frames = copy.FramesFor(second);
                Assert.AreSame(frames, copy.FramesFor(second));
                Assert.AreEqual(frames[0], VoiceLine.Sample(frames, 0f));
                Assert.AreEqual(frames[frames.Length - 1], VoiceLine.Sample(frames, 1f));
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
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
