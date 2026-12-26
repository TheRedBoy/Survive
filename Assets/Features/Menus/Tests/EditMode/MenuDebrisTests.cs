using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuDebrisTests
    {
        [Test]
        public void DebrisFallsAndClearsWithoutCoveringFaceOrControls()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Features/Menus/Theme/Smoke.mat");
            var art = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Features/Menus/Art/LastBroadcast.png");
            var material = new Material(source);
            material.SetFloat("_LampTimeOverride", 0);
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                Color32[] Render(float progress)
                {
                    material.SetVector("_BlastAftermath", new Vector4(0, progress, .37f, 0));
                    Graphics.Blit(art, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                var idle = Render(0);
                int Count(Color32[] pixels, RectInt area)
                {
                    int count = 0;
                    for (int y = area.yMin; y < area.yMax; y++)
                    for (int x = area.xMin; x < area.xMax; x++)
                    {
                        int i = (940 - y) * 1672 + x;
                        if (Mathf.Abs(pixels[i].r - idle[i].r) > 10) count++;
                    }
                    return count;
                }

                var early = Render(.23f);
                var falling = Render(.55f);
                var desk = new RectInt(700, 340, 460, 420);
                Assert.Greater(Count(early, new RectInt(700, 0, 460, 200)), 20);
                Assert.Zero(Count(early, desk));
                Assert.Greater(Count(falling, desk), 20);
                Assert.Zero(Count(falling, new RectInt(1200, 300, 180, 230)));
                Assert.Zero(Count(falling, new RectInt(0, 0, 650, 941)));
                Assert.Zero(Count(Render(1), new RectInt(0, 0, 1672, 941)));
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(material);
            }
        }
    }
}
