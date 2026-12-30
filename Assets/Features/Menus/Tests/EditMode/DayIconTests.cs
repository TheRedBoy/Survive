using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class DayIconTests
    {
        private const string AtlasPath = "Assets/Features/Menus/Kaj/DayIcons.png";

        [Test]
        public void ImportedDayRosterHasFourSquarePortraitsOfAtLeast256Pixels()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Features/Menus/Kaj/DayRoster.png");
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.width, Is.EqualTo(atlas.height));
            Assert.That(atlas.width, Is.GreaterThanOrEqualTo(512));
            Assert.That(atlas.width % 2, Is.Zero);
        }

        [Test]
        public void ImportedDayIconsPreserveDimensionsAndAlpha()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.width, Is.EqualTo(1024));
            Assert.That(atlas.height, Is.EqualTo(1024));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput));
        }

        [Test]
        public void EachDayIconHasOpaqueArtworkAndTransparentPadding()
        {
            // Decode the source so the runtime atlas can stay non-readable.
            var source = new Texture2D(2, 2);
            try
            {
                Assert.That(source.LoadImage(File.ReadAllBytes(AtlasPath)), Is.True);
                var pixels = source.GetPixels32();
                for (int row = 0; row < 3; row++)
                for (int column = 0; column < 3; column++)
                {
                    int opaque = 0;
                    int left = column * source.width / 3;
                    int right = (column + 1) * source.width / 3;
                    int bottom = row * source.height / 3;
                    int top = (row + 1) * source.height / 3;
                    for (int y = bottom; y < top; y++)
                    for (int x = left; x < right; x++)
                    {
                        byte alpha = pixels[y * source.width + x].a;
                        if (alpha > 0 && (x == left || x == right - 1 || y == bottom || y == top - 1))
                            Assert.Fail($"Day icon touches cell edge at ({x}, {y}).");
                        if (alpha >= 240)
                            opaque++;
                    }

                    Assert.That(opaque, Is.GreaterThan(10000), $"Cell ({column}, {row}) lacks artwork.");
                }
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }
    }
}
