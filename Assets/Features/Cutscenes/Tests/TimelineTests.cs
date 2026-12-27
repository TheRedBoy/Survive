using NUnit.Framework;
using UnityEngine;

namespace Survive.Cutscenes.Tests
{
    public sealed class TimelineTests
    {
        [TestCase(0, 802, 235, 1.24, 0, .34, .34)]
        [TestCase(.85, 804.5, 233.4375, 1.2571875, 0, .34, .34)]
        [TestCase(3.625, 853, 362.5, 1.415, .17, .17, .34)]
        [TestCase(6.985, 897, 505, 1.51, .34, 0, .34)]
        [TestCase(10.335, 681, 505, 1.51, .34, .17, .17)]
        [TestCase(13.70, 448.5, 504, 1.505, .34, .34, 0)]
        [TestCase(17.10, 556.5, 443, 1.265, .17, .17, 0)]
        [TestCase(17.80, 672, 378, 1, 0, 0, 0)]
        public void CameraAndLightingFollowTheSameShot(double time, double x, double y, double zoom,
            double street, double mina, double driver)
        {
            var timeline = ComicTimeline.OpeningPage1();
            var camera = timeline.CameraAt(time);
            Assert.That(camera.x, Is.EqualTo(x).Within(.0001));
            Assert.That(camera.y, Is.EqualTo(y).Within(.0001));
            Assert.That(camera.z, Is.EqualTo(zoom).Within(.00001));
            Assert.That(timeline.Dim(0, time), Is.EqualTo(street).Within(.00001));
            Assert.That(timeline.Dim(1, time), Is.EqualTo(mina).Within(.00001));
            Assert.That(timeline.Dim(2, time), Is.EqualTo(driver).Within(.00001));
        }

        [Test]
        public void PanUsesQuinticEasingAtQuarterTime()
        {
            var timeline = ComicTimeline.OpeningPage1();
            Assert.That(timeline.CameraAt(3.5125).x, Is.EqualTo(825.24609375).Within(.0001));
        }

        [TestCase(0, 672, 350, 1.10f, 0)]
        [TestCase(4.40, 672, 340, 1.15f, 0)]
        [TestCase(4.84, 997, 560, 2f, 1)]
        [TestCase(18.11, 1003, 561, 2.06f, 1)]
        [TestCase(18.59, 348, 560, 2.01f, 2)]
        [TestCase(22.80, 343, 562, 2.06f, 2)]
        public void Page2MovesFromTopToLowerRightThenLeft(double time, float x, float y, float zoom, int lit)
        {
            var timeline = ComicTimeline.OpeningPage2(24);
            Assert.That(timeline.CameraAt(time), Is.EqualTo(new Vector3(x, y, zoom)));
            for (int panel = 0; panel < 3; panel++)
                Assert.That(timeline.Dim(panel, time), Is.EqualTo(panel == lit ? 0f : .34f));
        }

        [TestCase(23.6)]
        [TestCase(25)]
        public void Page2PullsBackToTheFullPageAtTheEndOfTheTrack(double duration)
        {
            var timeline = ComicTimeline.OpeningPage2(duration);
            double halfway = (22.80 + duration) / 2;
            Assert.That(timeline.CameraAt(halfway).z, Is.EqualTo(1.53f).Within(.00001));
            Assert.That(timeline.Dim(0, halfway), Is.EqualTo(.17f).Within(.00001));
            Assert.That(timeline.CameraAt(duration), Is.EqualTo(new Vector3(672, 378, 1)));
            for (int panel = 0; panel < 3; panel++)
                Assert.That(timeline.Dim(panel, duration), Is.Zero);
        }

        [Test]
        public void Page2ShakePeaksOnImpactAndDampsOutEvenWhenSeeking()
        {
            const double impact = 2.42475;
            var timeline = ComicTimeline.OpeningPage2(24);
            Assert.That(ComicTimeline.OpeningPage1().ShakeAt(impact), Is.EqualTo(Vector2.zero));
            Assert.That(timeline.ShakeAt(2.2), Is.EqualTo(Vector2.zero));
            Assert.That(timeline.ShakeAt(2.3).magnitude, Is.InRange(.1f, 10.9f));
            var peak = timeline.ShakeAt(impact);
            Assert.That(peak.magnitude, Is.EqualTo(11).Within(.0001));
            Assert.That(peak.x, Is.Not.Zero);
            Assert.That(peak.y, Is.Not.Zero);
            Assert.That(timeline.ShakeAt(3.3).magnitude, Is.InRange(.001f, 1f));
            Assert.That(timeline.ShakeAt(3.55), Is.EqualTo(Vector2.zero));
            Assert.That(timeline.ShakeAt(impact), Is.EqualTo(peak));
        }

        [Test]
        public void SpeechEntersIn140MillisecondsAndFadesAtTheSpecifiedCue()
        {
            var speech = OverlayTiming.Speech(5, 8, .2);
            Assert.That(speech.Alpha(5), Is.Zero);
            Assert.That(speech.Alpha(5.07), Is.EqualTo(.5f));
            Assert.That(speech.Alpha(5.14), Is.EqualTo(1));
            Assert.That(speech.Alpha(8), Is.EqualTo(1));
            Assert.That(speech.Alpha(8.1), Is.EqualTo(.5f));
            Assert.That(speech.Alpha(8.2), Is.Zero);
            Assert.That(speech.Alpha(24), Is.Zero);
        }

        [Test]
        public void CaptionSettlesDuringFade()
        {
            var caption = OverlayTiming.OpeningPage1(0);
            Assert.That(caption.OffsetY(.18), Is.EqualTo(-4));
            Assert.That(caption.Alpha(.5), Is.EqualTo(.5f));
            Assert.That(caption.OffsetY(.5), Is.EqualTo(-2));
            Assert.That(caption.OffsetY(.82), Is.Zero);
            Assert.That(caption.Scale(.5), Is.EqualTo(1));
        }

        [TestCase(1, 3.65)]
        [TestCase(2, 10.41)]
        public void BubblePopsWithSubtleOvershoot(int panel, double start)
        {
            var timing = OverlayTiming.OpeningPage1(panel);
            Assert.That(timing.Alpha(start), Is.Zero);
            Assert.That(timing.Scale(start), Is.EqualTo(.84f));
            Assert.That(timing.Alpha(start + .1), Is.EqualTo(.5f));
            Assert.That(timing.Scale(start + .14), Is.EqualTo(1.004248).Within(.00001));
            Assert.That(timing.Scale(start + .2), Is.EqualTo(1));
            Assert.That(timing.Alpha(start + .2), Is.EqualTo(1));
            Assert.That(timing.Alpha(18.2), Is.EqualTo(1));
        }

        [Test]
        public void MinaFadesOutForDriverAndReturnsWithoutAnotherPop()
        {
            var mina = OverlayTiming.OpeningPage1(1);
            Assert.That(mina.Alpha(10.12), Is.EqualTo(1));
            Assert.That(mina.Alpha(10.27), Is.EqualTo(.5f));
            Assert.That(mina.Alpha(10.42), Is.Zero);
            Assert.That(mina.Alpha(12), Is.Zero);
            Assert.That(mina.Alpha(16.85), Is.Zero);
            Assert.That(mina.Alpha(17.025), Is.EqualTo(.5f));
            Assert.That(mina.Scale(17.025), Is.EqualTo(1));
            Assert.That(mina.Alpha(17.20), Is.EqualTo(1));
        }
    }
}
