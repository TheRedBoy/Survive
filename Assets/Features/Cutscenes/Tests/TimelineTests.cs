using NUnit.Framework;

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
