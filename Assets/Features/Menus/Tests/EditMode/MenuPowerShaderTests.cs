using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuPowerShaderTests
    {
        [Test]
        public void PowerDipCoolsRoomAndDimsLampWhilePreservingWindowAndRadioPulse()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Features/Menus/Theme/Smoke.mat");
            Assert.AreEqual(0f, source.GetFloat("_PowerDip"));
            var material = new Material(source);
            material.SetFloat("_LampTimeOverride", 0f);
            material.SetFloat("_RadioPulse", 1f);
            var gray = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            gray.SetPixel(0, 0, Color.gray);
            gray.Apply();
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                Color32[] Render(float dip)
                {
                    material.SetFloat("_PowerDip", dip);
                    Graphics.Blit(gray, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                int Index(int x, int y) => (target.height - 1 - y) * target.width + x;
                var normal = Render(0);
                var dim = Render(1);
                foreach (int i in new[] { Index(680, 150), Index(1590, 270), Index(1330, 237),
                             Index(1470, 320), Index(1300, 420), Index(1100, 810) })
                {
                    Assert.Less(dim[i].r, normal[i].r * .35f);
                    Assert.Greater(dim[i].b, dim[i].g);
                    Assert.Greater(dim[i].g, dim[i].r);
                    Assert.AreEqual(normal[i].a, dim[i].a);
                }

                foreach (int i in new[] { Index(928, 412), Index(935, 455) })
                    Assert.Less(dim[i].r, normal[i].r * .05f);

                // Sample both sides of the hood, the moon, smoke, fire and radio lens.
                foreach (int i in new[] { Index(1170, 280), Index(1465, 270), Index(1067, 55),
                             Index(986, 165), Index(1020, 245), Index(1073, 585) })
                    Assert.AreEqual(normal[i], dim[i], $"Changed protected pixel at index {i}");

                material.SetVector("_BlastAftermath", new Vector4(1, 0, 0, 0));
                var blast = Render(0);
                material.SetVector("_BlastAftermath", new Vector4(.4f, 0, 0, 0));
                var overlap = Render(1);
                foreach (int i in new[] { Index(928, 412), Index(680, 150), Index(1067, 55), Index(1073, 585) })
                {
                    Assert.AreEqual(dim[i], blast[i], "Blast must use the room lighting mask");
                    Assert.AreEqual(dim[i], overlap[i], "Flicker interrupted a deeper outage");
                }

                material.SetVector("_BlastAftermath", Vector4.zero);
                material.SetFloat("_RadioPulse", 0f);
                var idle = Render(1);
                int lens = Index(1073, 585);
                Assert.Greater(dim[lens].r - idle[lens].r, 100);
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
