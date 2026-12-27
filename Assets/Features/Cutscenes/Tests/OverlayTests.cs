using NUnit.Framework;
using UnityEngine;

namespace Survive.Cutscenes
{
    public class OverlayTests
    {
        private Texture2D _texture;

        [TearDown]
        public void ReleaseTexture() => Object.DestroyImmediate(_texture);

        [TestCase(true, 556, 253)]
        [TestCase(false, 588, 4)]
        public void BubbleHasInkAtSpeakerAndClearPadding(bool mina, int width, int tipX)
        {
            _texture = ComicOverlayGraphicBuilder.Bubble(mina);
            Assert.AreEqual(width, _texture.width);
            Assert.AreEqual(248, _texture.height);
            Assert.AreEqual(new Color32(253, 252, 249, 255), Pixel(120, 50));
            Assert.AreEqual(new Color32(30, 27, 24, 255), Pixel(tipX, 104));
            Assert.AreEqual(0, Pixel(0, 0).a);
            Assert.AreEqual(0, Pixel(120, 109).a);
        }

        [TestCase(176, 112, -.45f, 1f, 15, 58, 112, 88, 46)]
        [TestCase(176, 100, -.32f, -1f, 15, 69, 0, 88, 59)]
        public void StarburstLeavesClearSpaceAroundSpeakerTipAndRoomForText(int width, int height,
            float dx, float dy, int points, int tipX, int tipY, int centerX, int centerY)
        {
            _texture = ComicOverlayGraphicBuilder.Starburst(width, height, new Vector2(dx, dy), points);
            Assert.AreEqual((width + 20) * 2, _texture.width);
            Assert.AreEqual((height + 20) * 2, _texture.height);
            Assert.AreEqual(new Color32(30, 27, 24, 255), Pixel(tipX, tipY));
            Assert.AreEqual(0, Pixel(centerX, tipY).a, "Only the speaker spike should reach the reserved edge.");
            Assert.AreEqual(0, Pixel(0, 0).a);
            Assert.AreEqual(0, Pixel(width, height).a);
            for (int x = centerX - 56; x <= centerX + 56; x += 8)
            for (int y = centerY - 24; y <= centerY + 24; y += 8)
                Assert.AreEqual(new Color32(253, 252, 249, 255), Pixel(x, y));
        }

        [Test]
        public void CaptionHasParchmentAndSaffronStripInsideBorder()
        {
            _texture = ComicOverlayGraphicBuilder.Caption();
            Assert.AreEqual(554, _texture.width);
            Assert.AreEqual(128, _texture.height);
            Assert.AreEqual(new Color32(251, 246, 234, 255), Pixel(120, 20));
            Assert.AreEqual(new Color32(230, 180, 52, 255), Pixel(253, 20));
            Assert.AreEqual(new Color32(28, 25, 22, 255), Pixel(257, 20));
            Assert.AreEqual(46, Pixel(120, 46).a);
        }

        private Color32 Pixel(int x, int y) =>
            _texture.GetPixel((x + 10) * 2, _texture.height - 1 - (y + 10) * 2);
    }
}
