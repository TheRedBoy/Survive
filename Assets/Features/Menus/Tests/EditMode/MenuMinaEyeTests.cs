using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuMinaEyeTests
    {
        [Test]
        public void BothIrisesTrackRightAndTheLidsProgressivelyCoverThem()
        {
            const string root = "Assets/Features/Menus/";
            var source = AssetDatabase.LoadAssetAtPath<Material>(root + "Theme/Smoke.mat");
            var artwork = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Art/LastBroadcast.png");
            var material = new Material(source);
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                material.SetFloat("_LampTimeOverride", 0);
                Color32[] Render(float blink, float gaze)
                {
                    material.SetVector("_MinaFace", new Vector4(blink, gaze, 0, 0));
                    Graphics.Blit(artwork, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                int Index(int x, int y) => (target.height - 1 - y) * target.width + x;
                // The whites and catchlights have much more blue than the warm skin.
                int Blue(Color32[] pixels, int x, int y, int width, int height)
                {
                    int sum = 0;
                    for (int row = y; row < y + height; row++)
                    for (int column = x; column < x + width; column++)
                        sum += pixels[Index(column, row)].b;
                    return sum;
                }

                var open = Render(0, 0);
                var right = Render(0, 2);
                var half = Render(.5f, 0);
                var shut = Render(1, 0);

                // A rightward glance puts the dark outer iris over the sclera.
                Assert.Less(Blue(right, 1296, 386, 2, 6), Blue(open, 1296, 386, 2, 6) * .8f);
                Assert.Less(Blue(right, 1241, 395, 2, 5), Blue(open, 1241, 395, 2, 5) * .85f);

                void CheckBlink(int x, int y, int width, int height)
                {
                    int visible = Blue(open, x, y, width, height);
                    int partial = Blue(half, x, y, width, height);
                    int closed = Blue(shut, x, y, width, height);
                    Assert.Less(closed, visible * .3f);
                    Assert.That(partial, Is.InRange(closed + visible * .1f, visible * .85f));
                }

                CheckBlink(1283, 383, 25, 15);
                CheckBlink(1232, 392, 16, 13);
                foreach (int index in new[] { Index(1236, 382), Index(1261, 381), Index(1250, 399) })
                {
                    Assert.AreEqual(open[index], right[index]);
                    Assert.AreEqual(open[index], shut[index]);
                }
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
