using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class DayBannerTests
    {
        [Test]
        public void TeamBannerHasDistinctArtworkAndValidCrop()
        {
            var theme = AssetDatabase.LoadAssetAtPath<KajTheme>("Assets/Features/Menus/Kaj/KajTheme.asset");
            Assert.IsNotNull(theme.TeamBanner);
            Assert.AreNotSame(theme.Banners, theme.TeamBanner);
            var crop = theme.TeamArt;
            Assert.That(crop.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(crop.yMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(crop.xMax, Is.LessThanOrEqualTo(1f));
            Assert.That(crop.yMax, Is.LessThanOrEqualTo(1f));
            Assert.That(crop.width * theme.TeamBanner.width, Is.GreaterThanOrEqualTo(420f));
            Assert.That(crop.height * theme.TeamBanner.height, Is.GreaterThanOrEqualTo(80f));
        }

        [Test]
        public void ImportedDayBannersPreserveAtlasDimensions()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Features/Menus/Kaj/DayBanners.png");
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.width, Is.EqualTo(1536));
            Assert.That(atlas.height, Is.EqualTo(1024));
        }
    }
}
