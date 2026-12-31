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
    }
}
