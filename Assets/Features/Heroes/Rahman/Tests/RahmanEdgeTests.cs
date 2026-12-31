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
        public void BodySlicesHaveSoftEdgesWithoutWhiteMatteAndAnOpaqueVestLining()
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
                for (int y = -40; y <= 40; y += 4)
                {
                    for (int x = -32; x <= 32; x += 4)
                    {
                        Color32 lining = pixels[((int)shoulder.y + y) * atlas.width + (int)shoulder.x + x];
                        if (lining.a != 255 || lining.r > 80 || lining.g > 80 || lining.b > 80)
                            Assert.Fail($"Exposed vest opening at shoulder offset ({x}, {y}).");
                    }
                }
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
