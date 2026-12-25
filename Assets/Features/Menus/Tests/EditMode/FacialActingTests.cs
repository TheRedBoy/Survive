using NUnit.Framework;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class FacialActingTests
    {
        private readonly FacialActing _acting = new FacialActing();

        [Test]
        public void NeutralUnknownAndMutedPosesLeaveTheFaceAtRest()
        {
            Assert.AreEqual(Vector4.zero, _acting.Evaluate(VoiceEmotion.Neutral, 1f, 1f));
            Assert.AreEqual(Vector4.zero, _acting.Evaluate((VoiceEmotion)999, 1f, 1f));
            Assert.AreEqual(Vector4.zero, _acting.Evaluate(VoiceEmotion.Angry, 0f, 1f));
        }

        [Test]
        public void PausesKeepExpressionAndEmphasisRespectsIntensity()
        {
            var quiet = _acting.Evaluate(VoiceEmotion.Alarmed, 1f, 0f);
            var peak = _acting.Evaluate(VoiceEmotion.Alarmed, 1f, 1f);
            Assert.That(quiet.w, Is.GreaterThan(0f).And.LessThan(peak.w));
            Assert.AreEqual(peak * .5f, _acting.Evaluate(VoiceEmotion.Alarmed, .5f, 1f));
            Assert.AreEqual(peak, _acting.Evaluate(VoiceEmotion.Alarmed, 2f, 2f));
        }

        [Test]
        public void BroadcastsHaveDistinctBrowAndEyeChanges()
        {
            Vector4 Pose(VoiceEmotion emotion) => _acting.Evaluate(emotion, 1f, 1f);
            var determined = Pose(VoiceEmotion.Determined);
            var angry = Pose(VoiceEmotion.Angry);
            Assert.Less(angry.x, determined.x);
            Assert.Greater(angry.y, determined.y);

            var confused = Pose(VoiceEmotion.Confused);
            var frustrated = Pose(VoiceEmotion.Frustrated);
            Assert.Greater(confused.z, frustrated.z);
            Assert.Less(frustrated.w, 0f);

            var alarmed = Pose(VoiceEmotion.Alarmed);
            var urgent = Pose(VoiceEmotion.Urgent);
            Assert.Greater(alarmed.w, urgent.w);
            Assert.Greater(urgent.y, alarmed.y);
        }
    }
}
