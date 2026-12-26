using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuBlastShaderTests
    {
        [Test]
        public void BlastMovesRoomBrassAndSpeakingMinaAtDifferentOffsets()
        {
            const string root = "Assets/Features/Menus/";
            var source = AssetDatabase.LoadAssetAtPath<Material>(root + "Theme/Smoke.mat");
            var art = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Art/LastBroadcast.png");
            Assert.AreEqual(Vector4.zero, source.GetVector("_Blast"));
            Assert.AreEqual(TextureWrapMode.Clamp, art.wrapMode);
            var material = new Material(source);
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                material.SetVector("_MinaSpeech", new Vector4(.7f, .8f, 0, 1));
                Color32[] Render()
                {
                    Graphics.Blit(art, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                var rest = Render();
                material.SetVector("_Blast", new Vector4(3, -2, 2, 1));
                var hit = Render();
                int Index(int x, int y) => (target.height - 1 - y) * target.width + x;
                float Error(int x, int y, int dx, int dy)
                {
                    int sum = 0;
                    for (int row = y - 4; row <= y + 4; row++)
                    for (int col = x - 7; col <= x + 7; col++)
                        sum += Mathf.Abs(rest[Index(col, row)].r - hit[Index(col + dx, row + dy)].r);
                    return sum / 135f;
                }

                Assert.Less(Error(1073, 585, -3, 2), 1, "Radio lens");
                Assert.Less(Error(1532, 735, -3, 2), 1, "Planted watch");
                Assert.Less(Error(867, 795, -1, 1), 1, "Brass");
                Assert.Less(Error(1173, 380, -3, 2), 1, "Bright forelock edge");
                Assert.Less(Error(1200, 300, -3, 2), 1, "Bright hood edge");
                Assert.Less(Error(1325, 208, -3, 2), 1, "Window mullion above hood");
                Assert.Less(Error(1279, 471, -6, 11), 1, "Speaking lips");
                Assert.Less(Error(1219, 476, -6, 5), 1, "Receiver");
                Assert.Less(Error(1530, 423, -3, 7), 1, "Shoulder");
                Assert.Greater(Error(1296, 389, -6, 11), 5, "Blink after compensating for head motion");
                // The wall above the cabinet follows only the camera, unlike Mina's shoulder.
                Assert.AreEqual(rest[Index(1671, 120)], hit[Index(1671, 122)], "Right border");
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
