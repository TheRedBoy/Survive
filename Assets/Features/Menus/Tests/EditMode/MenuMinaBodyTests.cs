using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuMinaBodyTests
    {
        [Test]
        public void BreathAndGripMovePaintedFeaturesAroundPlantedArms()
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
                material.SetFloat("_FlameStrength", 0);
                material.SetFloat("_Density", 0);
                Color32[] Render(Vector4 pose)
                {
                    material.SetVector("_MinaPose", pose);
                    Graphics.Blit(artwork, target, material);
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame.GetPixels32();
                }

                var rest = Render(Vector4.zero);
                var inhale = Render(new Vector4(1, 0, 0, 0));
                var peak = Render(Vector4.one);

                // Compare patches to the original painting at the expected translation.
                // A changing color alone would also pass for a light flicker.
                int Index(int x, int y) => (target.height - 1 - y) * target.width + x;
                void Check(Color32[] pose, string part, RectInt patch, int dx, int dy)
                {
                    int error = 0, stationaryError = 0;
                    for (int y = patch.yMin; y < patch.yMax; y++)
                    for (int x = patch.xMin; x < patch.xMax; x++)
                    {
                        int value = pose[Index(x, y)].r;
                        error += Mathf.Abs(value - rest[Index(x - dx, y - dy)].r);
                        stationaryError += Mathf.Abs(value - rest[Index(x, y)].r);
                    }

                    if (dx == 0 && dy == 0)
                        Assert.AreEqual(0, error, part);
                    else
                        Assert.Less(error, stationaryError * .1f, part);
                }

                var face = new RectInt(1224, 366, 110, 63);
                Check(inhale, "Shoulder", new RectInt(1490, 426, 130, 77), 0, -5);
                Check(inhale, "Head lags shoulder", face, 0, 0);
                Check(inhale, "Scarf", new RectInt(1380, 526, 28, 11), 0, -1);
                Check(peak, "Face", face, -1, -2);
                Check(peak, "Receiver", new RectInt(1190, 455, 50, 29), 2, -1);
                Check(peak, "Fingers", new RectInt(1191, 510, 72, 53), 2, -1);
                Check(peak, "Window", new RectInt(1110, 280, 58, 130), 0, 0);
                Check(peak, "Distant fire", new RectInt(1458, 226, 36, 50), 0, 0);
                Check(peak, "Radio", new RectInt(860, 552, 240, 145), 0, 0);
                Check(peak, "Elbow and desk", new RectInt(1120, 710, 210, 45), 0, 0);
                Check(peak, "Watch and map hand", new RectInt(1335, 712, 230, 143), 0, 0);

                material.SetVector("_MinaHands", new Vector4(1, 1, 1, 0));
                var flex = Render(Vector4.zero);
                Check(flex, "Mic squeeze", new RectInt(1240, 490, 14, 14), 0, 2);
                Check(flex, "Receiver stays rigid", new RectInt(1190, 455, 50, 23), 0, 0);
                Check(flex, "Index fingertip", new RectInt(1344, 805, 8, 8), 3, -2);
                Check(flex, "Middle fingertip", new RectInt(1372, 822, 8, 8), 2, -3);
                Check(flex, "Watch and wrist", new RectInt(1490, 710, 80, 60), 0, 0);
                Check(flex, "Map route", new RectInt(1200, 764, 125, 70), 0, 0);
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
