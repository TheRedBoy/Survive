using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class DayBannerTests
    {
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
