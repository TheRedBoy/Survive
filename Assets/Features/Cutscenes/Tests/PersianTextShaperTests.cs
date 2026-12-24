using NUnit.Framework;

namespace Survive.Cutscenes.Tests
{
    public sealed class PersianTextShaperTests
    {
        [TestCase("ببب", "\uFE90\uFE92\uFE91")]
        [TestCase("لا", "\uFEFB")]
        [TestCase("لآ", "\uFEF5")]
        [TestCase("لأ", "\uFEF7")]
        [TestCase("لإ", "\uFEF9")]
        [TestCase("بلا", "\uFEFC\uFE91")]
        [TestCase("می‌مونه", "\uFEEA\uFEE7\uFEEE\uFEE3\uFBFD\uFEE3")]
        [TestCase("نمی‌شه", "\uFEEA\uFEB7\uFBFD\uFEE4\uFEE7")]
        [TestCase("سریع‌تر", "\uFEAE\uFE97\uFECA\uFBFE\uFEAE\uFEB3")]
        [TestCase("ب ۱۲:۳۵؟\n۰۱۲۳۴۵۶۷۸۹", "؟۱۲:۳۵ \uFE8F\n۰۱۲۳۴۵۶۷۸۹")]
        public void Shape_ReturnsVisualGlyphs(string logical, string expected)
        {
            Assert.AreEqual(expected, PersianTextShaper.Shape(logical));
        }
    }
}
