using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuLampTests
    {
        [Test]
        public void LampFlickersGentlyAndDustMovesWithinTheLight()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Features/Menus/Theme/Smoke.mat");
            Assert.Less(source.GetFloat("_LampTimeOverride"), 0f);
            var material = new Material(source);
            var gray = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            gray.SetPixel(0, 0, Color.gray);
            gray.Apply();
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var crop = new Texture2D(400, 180, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                Color32[] Render(float time)
                {
                    material.SetFloat("_LampTimeOverride", time);
                    Graphics.Blit(gray, target, material);
                    RenderTexture.active = target;
                    crop.ReadPixels(new Rect(750, 941 - 545, crop.width, crop.height), 0, 0, false);
                    return crop.GetPixels32();
                }

                var first = Render(0);
                var second = Render(.8f);
                int Difference(int x, int y)
                {
                    int index = (544 - y) * crop.width + x - 750;
                    return second[index].r - first[index].r;
                }

                Assert.That(Difference(928, 412), Is.InRange(3, 20));
                Assert.AreEqual(0, Difference(780, 410));
                Assert.AreEqual(0, Difference(928, 543));

                // A gentle brightness change alone cannot create both large
                // positive and negative differences in the same interval.
                int arriving = 0, departing = 0;
                for (int y = 425; y < 510; y++)
                for (int x = 840; x < 1070; x++)
                {
                    int change = Difference(x, y);
                    if (change > 22) arriving++;
                    if (change < -15) departing++;
                }
                Assert.Greater(arriving, 4);
                Assert.Greater(departing, 4);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(crop);
                Object.DestroyImmediate(gray);
                Object.DestroyImmediate(material);
            }
        }
    }
}
