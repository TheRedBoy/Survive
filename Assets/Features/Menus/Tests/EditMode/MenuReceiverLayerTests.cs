using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuReceiverLayerTests
    {
        [TestCase(0f)]
        [TestCase(1f)]
        public void LoweringReceiverLeavesCurlAndScarfInPlaceAndRevealsShadow(float flinch)
        {
            const string root = "Assets/Features/Menus/";
            var art = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Art/LastBroadcast.png");
            var material = new Material(AssetDatabase.LoadAssetAtPath<Material>(root + "Theme/Smoke.mat"));
            var target = RenderTexture.GetTemporary(1672, 941, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                material.SetVector("_Blast", new Vector4(0, 0, 0, flinch));
                Color32[] Render(float lowering)
                {
                    material.SetVector("_MinaHands", new Vector4(0, 0, 0, lowering));
                    Graphics.Blit(art, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                int Index(int x, int y) => (target.height - 1 - y) * target.width + x;
                var raised = Render(0);
                var midway = Render(.5f);
                var lowered = Render(1);

                void CheckStationary(RectInt area)
                {
                    foreach (var point in area.allPositionsWithin)
                    {
                        int i = Index(point.x, point.y);
                        if (!raised[i].Equals(midway[i]) || !raised[i].Equals(lowered[i]))
                            Assert.Fail($"Receiver movement changed the artwork at {point}.");
                    }
                }

                // The bright rim of the chin must not stretch across the exposed scarf.
                void CheckShadow(RectInt area)
                {
                    foreach (var point in area.allPositionsWithin)
                    {
                        var pixel = lowered[Index(point.x, point.y)];
                        if (pixel.r > 90)
                            Assert.Fail($"Bright streak below the chin at {point}: {pixel}.");
                    }
                }

                // Sample relative to the chin, which moves left 3 and down 9 at full duck.
                var offset = new Vector2Int(-3, 9) * (int)flinch;
                CheckShadow(new RectInt(new Vector2Int(1236, 460) + offset, new Vector2Int(10, 12)));
                CheckShadow(new RectInt(new Vector2Int(1246, 478) + offset, new Vector2Int(9, 14)));

                CheckStationary(new RectInt(1174, 431, 12, 28)); // Loose curl
                CheckStationary(new RectInt(1206, 426, 17, 19)); // Scarf above the grille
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
