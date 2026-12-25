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
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                Color32[] Render(float time)
                {
                    material.SetFloat("_LampTimeOverride", time);
                    Graphics.Blit(gray, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                var first = Render(0);
                var second = Render(.8f);
                int Index(int x, int y) => (target.height - 1 - y) * target.width + x;

                int rim = Index(928, 412);
                Assert.That((int)first[rim].r, Is.InRange(100, 110));
                Assert.That(second[rim].r - first[rim].r, Is.InRange(24, 38));
                Assert.AreEqual(first[Index(780, 410)], second[Index(780, 410)]);
                Assert.AreEqual(first[Index(928, 543)], second[Index(928, 543)]);

                // On gray, red minus blue isolates warm motes from the flicker.
                // Require visible coverage in both directions as they move.
                int Warmth(Color32 pixel) => pixel.r - pixel.b;
                int arriving = 0, departing = 0;
                for (int y = 425; y < 510; y++)
                for (int x = 840; x < 1070; x++)
                {
                    int index = Index(x, y);
                    int change = Warmth(second[index]) - Warmth(first[index]);
                    if (change > 24) arriving++;
                    if (change < -24) departing++;
                }
                Assert.Greater(arriving, 65);
                Assert.Greater(departing, 65);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(gray);
                Object.DestroyImmediate(material);
            }
        }
    }
}
