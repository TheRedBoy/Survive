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
