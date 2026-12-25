using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuMinaSpeechTests
    {
        [Test]
        public void SpeechClosesOverTeethAndExpressionsPreserveBlinkAndSilhouette()
        {
            const string root = "Assets/Features/Menus/";
            var artwork = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Art/LastBroadcast.png");
            var material = new Material(AssetDatabase.LoadAssetAtPath<Material>(root + "Theme/Smoke.mat"));
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                material.SetFloat("_LampTimeOverride", 0);
                Color32[] Render(Vector4 speech, Vector4 expression = default, float blink = 0)
                {
                    material.SetVector("_MinaSpeech", speech);
                    material.SetVector("_MinaExpression", expression);
                    material.SetVector("_MinaFace", new Vector4(blink, 0, 0, 0));
                    Graphics.Blit(artwork, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                int Blue(Color32[] pixels, int x, int y, int width, int height)
                {
                    int sum = 0;
                    for (int row = y; row < y + height; row++)
                    for (int col = x; col < x + width; col++)
                        sum += pixels[(940 - row) * 1672 + col].b;
                    return sum;
                }

                var closed = Render(new Vector4(0, 0, 0, 1));
                var barelyOpen = Render(new Vector4(.08f, 0, 0, 1));
                var open = Render(new Vector4(1, 0, 0, 1));
                var rounded = Render(new Vector4(.75f, .8f, 0, 1));
                var speaking = Render(new Vector4(.6f, 0, .4f, 1));
                var parting = Render(new Vector4(.25f, .2f, 0, 1));
                var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Art/MinaExpressions.png");
                Assert.AreEqual(sheet, material.GetTexture("_MinaExpressions"));
                Assert.AreEqual(960, sheet.width);
                Assert.AreEqual(540, sheet.height);

                // Compare the entire contact zone, including the chin and the painted
                // highlights. The artist's parting pose intentionally has a bright glint.
                var reference = RenderTexture.GetTemporary(960, 540, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                try
                {
                    Graphics.Blit(sheet, reference);
                    RenderTexture.active = reference;
                    frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0, false);
                    var samples = frame.GetPixels32();
                    var poses = new[] { closed, parting, speaking, rounded, open };
                    for (int i = 0; i < poses.Length; i++)
                    {
                        int worst = 0;
                        for (int y = 459; y <= 488; y++)
                        for (int x = 1261; x <= 1298; x++)
                        {
                            if (x < 1259 + .52f * (y - 461)) continue;
                            var expected = samples[(539 - (y - 330)) * 1672 + (i + 1) * 160 + x - 1200];
                            var actual = poses[i][(940 - y) * 1672 + x];
                            worst = Mathf.Max(worst, Mathf.Abs(actual.r - expected.r));
                            worst = Mathf.Max(worst, Mathf.Abs(actual.g - expected.g));
                            worst = Mathf.Max(worst, Mathf.Abs(actual.b - expected.b));
                        }
                        Assert.LessOrEqual(worst, 3, $"Artwork mismatch in mouth column {i + 1}");
                    }
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(reference);
                }
                foreach (var pose in new[] { closed, barelyOpen, parting })
                {
                    int row = (940 - 482) * 1672;
                    int skin = Mathf.Min(pose[row + 1269].r, pose[row + 1275].r);
                    for (int x = 1270; x <= 1274; x++)
                        Assert.Greater(pose[row + x].r, skin * .45f, $"Chin notch at {x},482");
                }
                int Teeth(Color32[] pixels) => Blue(pixels, 1272, 465, 10, 3);
                Assert.Greater(Teeth(open), 0);
                Assert.Less(Teeth(closed), Teeth(open) * .35f);
                Assert.Less(Teeth(barelyOpen), Teeth(open) * .35f);
                Assert.Less(Blue(open, 1275, 470, 7, 4), Blue(closed, 1275, 470, 7, 4));

                var alarm = new Vector4(1, 0, .3f, 1);
                var wide = Render(Vector4.one, alarm);
                var shut = Render(Vector4.one, alarm, 1);
                var tense = Render(Vector4.one, new Vector4(-.5f, 1, 0, -1));
                int Eye(Color32[] pixels) => Blue(pixels, 1283, 378, 26, 23);
                Assert.Greater(Eye(wide), Eye(tense));
                Assert.Less(Eye(shut), Eye(wide) * .5f);
                Assert.Less(Blue(wide, 1270, 367, 9, 5), Blue(tense, 1270, 367, 9, 5));

                var original = Render(Vector4.zero);
                var disabled = Render(new Vector4(1, 1, 1, 0), alarm);
                Assert.AreEqual(Blue(original, 1216, 335, 120, 166), Blue(disabled, 1216, 335, 120, 166));
                Assert.AreEqual(Blue(original, 1210, 451, 44, 44), Blue(wide, 1210, 451, 44, 44));
                Assert.AreEqual(Blue(original, 1260, 484, 8, 15), Blue(wide, 1260, 484, 8, 15));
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
