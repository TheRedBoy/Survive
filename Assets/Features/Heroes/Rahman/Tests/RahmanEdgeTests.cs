using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Tests.Rahman
{
    public sealed class RahmanEdgeTests
    {
        private const string AtlasPath = "Assets/Features/Heroes/Rahman/Art/RahmanLayers.png";

        [Test]
        public void FiringExpressionChangesOnlyBrowEyesAndMouthWithoutShiftingHead()
        {
            const string firingPath = "Assets/Features/Heroes/Rahman/Art/RahmanFiring.png";
            var head = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().Single(s => s.name == "Head");
            var firing = AssetDatabase.LoadAssetAtPath<Sprite>(firingPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(firingPath);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.isReadable, Is.False);
            Assert.That(firing.pixelsPerUnit, Is.EqualTo(900f));
            Assert.That(firing.rect.size, Is.EqualTo(head.rect.size));
            Assert.That(Vector2.Distance(firing.pivot, head.pivot), Is.LessThan(.01f));

            var atlas = new Texture2D(2, 2);
            var expression = new Texture2D(2, 2);
            try
            {
                string root = Directory.GetParent(Application.dataPath).FullName;
                Assert.That(atlas.LoadImage(File.ReadAllBytes(Path.Combine(root, AtlasPath))), Is.True);
                Assert.That(expression.LoadImage(File.ReadAllBytes(Path.Combine(root, firingPath))), Is.True);
                var original = atlas.GetPixels32();
                var changed = expression.GetPixels32();
                int brow = 0;
                int mouth = 0;
                for (int y = 0; y < expression.height; y++)
                {
                    for (int x = 0; x < expression.width; x++)
                    {
                        var before = original[((int)head.rect.y + y) * atlas.width + (int)head.rect.x + x];
                        var after = changed[y * expression.width + x];
                        if (before.a != after.a)
                            Assert.Fail($"Head silhouette changed at ({x}, {y}).");
                        if (before.Equals(after))
                            continue;

                        if (x >= 102 && x <= 143 && y >= 96 && y <= 135)
                        {
                            if (y >= 116)
                                brow++;
                        }
                        else if (x >= 108 && x <= 136 && y >= 58 && y <= 82)
                            mouth++;
                        else
                            Assert.Fail($"Unexpected change outside facial features at ({x}, {y}).");
                    }
                }
                Assert.That(brow, Is.GreaterThan(100));
                Assert.That(mouth, Is.GreaterThan(100));
            }
            finally
            {
                Object.DestroyImmediate(atlas);
                Object.DestroyImmediate(expression);
            }
        }

        [Test]
        public void BodySlicesHaveSoftEdgesWithoutWhiteMatteAndAnOpaqueTexturedVestLining()
        {
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, AtlasPath);
                Assert.That(atlas.LoadImage(File.ReadAllBytes(path)), Is.True);
                var pixels = atlas.GetPixels32();
                var sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().ToArray();
                Assert.That(sprites.Length, Is.EqualTo(15));
                CheckGripSilhouettes(atlas, sprites);
                foreach (var sprite in sprites)
                {
                    Rect rect = sprite.rect;
                    int softEdges = 0;
                    for (int y = (int)rect.yMin; y < rect.yMax; y++)
                    {
                        for (int x = (int)rect.xMin; x < rect.xMax; x++)
                        {
                            Color32 pixel = pixels[y * atlas.width + x];
                            if (pixel.a == 0 || pixel.a == 255)
                                continue;

                            if (pixel.r > 190 && pixel.g > 190 && pixel.b > 190)
                                Assert.Fail($"White matte on {sprite.name} at ({x}, {y}).");
                            if (pixel.a > 32 && pixel.a < 224)
                                softEdges++;
                        }
                    }
                    Assert.That(softEdges, Is.GreaterThan(50), sprite.name);
                }

                // Check the lining around the shoulder even where the sleeve normally hides it.
                var torso = sprites.Single(sprite => sprite.name == "Torso");
                Vector2 shoulder = torso.rect.position + torso.pivot + new Vector2(-19, 225);
                int darkest = 255;
                int lightest = 0;
                for (int y = -40; y <= 40; y += 4)
                {
                    for (int x = -32; x <= 32; x += 4)
                    {
                        Color32 lining = pixels[((int)shoulder.y + y) * atlas.width + (int)shoulder.x + x];
                        if (lining.a != 255 || lining.r > 128 || lining.g > 128 || lining.b > 128)
                            Assert.Fail($"Exposed vest opening at shoulder offset ({x}, {y}).");

                        // The raised arm reveals fabric folds in the lower left of the opening.
                        if (x <= -12 && y <= -8)
                        {
                            darkest = Mathf.Min(darkest, lining.g);
                            lightest = Mathf.Max(lightest, lining.g);
                        }
                    }
                }
                Assert.That(lightest - darkest, Is.GreaterThan(20), "Flat fill beneath the raised sleeve.");
            }
            finally
            {
                Object.DestroyImmediate(atlas);
            }
        }

        private static void CheckGripSilhouettes(Texture2D atlas, Sprite[] sprites)
        {
            float Alpha(string name, int x, int y)
            {
                var sprite = sprites.Single(s => s.name == name);
                var origin = Vector2Int.RoundToInt(sprite.rect.position + sprite.pivot);
                return atlas.GetPixel(origin.x + x, origin.y + y).a;
            }

            // The index finger reaches across the trigger guard with daylight underneath.
            Assert.That(Alpha("TriggerHand", 83, 24), Is.EqualTo(1f));
            Assert.That(Alpha("TriggerHand", 83, 10), Is.Zero);

            // Fingers curl up around the slide and stop short of the old open palm.
            Assert.That(Alpha("SupportHand", 32, 36), Is.EqualTo(1f));
            Assert.That(Alpha("SupportHand", 68, 28), Is.EqualTo(1f));
            Assert.That(Alpha("SupportHand", 84, 38), Is.Zero);

            // Both wrists blend into solid skin at the rig's forearm endpoints.
            Assert.That(Alpha("TriggerHand", 0, 0), Is.InRange(.4f, .95f));
            Assert.That(Alpha("SupportHand", 0, 0), Is.InRange(.4f, .95f));
            Assert.That(Alpha("NearForearm", 40, -132), Is.EqualTo(1f));
            Assert.That(Alpha("FarForearm", 85, -156), Is.EqualTo(1f));

            // Cover the new elbow joint without a second sleeve bulge below it.
            Assert.That(Alpha("NearUpperArm", -13, -119), Is.EqualTo(1f));
            Assert.That(Alpha("NearUpperArm", -13, -160), Is.Zero);
        }
    }
}
