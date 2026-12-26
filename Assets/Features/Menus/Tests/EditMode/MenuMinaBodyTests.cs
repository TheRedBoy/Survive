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

                // Match small painted landmarks to subpixel accuracy. The grille
                // travels farther sideways than the plug as the wrist turns.
                void Landmark(Color32[] pixels, string part, int x, int y, float dx, float dy)
                {
                    float error = 0, stationaryError = 0;
                    for (int row = y - 5; row <= y + 5; row++)
                    for (int col = x - 5; col <= x + 5; col++)
                    {
                        int value = pixels[Index(col, row)].r;
                        int u = Mathf.FloorToInt(col - dx), v = Mathf.FloorToInt(row - dy);
                        float Horizontal(int j) => Mathf.Lerp(rest[Index(u, j)].r, rest[Index(u + 1, j)].r, col - dx - u);
                        float expected = Mathf.Lerp(Horizontal(v), Horizontal(v + 1), row - dy - v);
                        error += Mathf.Abs(value - expected);
                        stationaryError += Mathf.Abs(value - rest[Index(col, row)].r);
                    }
                    Assert.Less(error, stationaryError * .5f, part);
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

                material.SetVector("_MinaHair", new Vector4(3, -1, -2, 1));
                var sway = Render(Vector4.zero);
                Landmark(sway, "Loose curl tip", 1182, 447, 3, -1);
                Landmark(sway, "Temple lock", 1390, 441, -2, 1);
                Check(sway, "Hair roots", new RectInt(1210, 265, 85, 35), 0, 0);
                Check(sway, "Eyes and lips", new RectInt(1225, 376, 99, 114), 0, 0);
                Check(sway, "Headscarf", new RectInt(1422, 356, 49, 100), 0, 0);
                Check(sway, "Mic", new RectInt(1194, 455, 44, 32), 0, 0);
                material.SetVector("_MinaHair", Vector4.zero);

                material.SetVector("_MinaHands", new Vector4(1, 1, 1, 0));
                var flex = Render(Vector4.zero);
                Check(flex, "Mic squeeze", new RectInt(1240, 490, 14, 14), 0, 2);
                Check(flex, "Receiver stays rigid", new RectInt(1190, 455, 50, 23), 0, 0);
                Check(flex, "Index fingertip", new RectInt(1344, 805, 8, 8), 3, -2);
                Check(flex, "Middle fingertip", new RectInt(1372, 822, 8, 8), 2, -3);
                Check(flex, "Watch and wrist", new RectInt(1490, 710, 80, 60), 0, 0);
                Check(flex, "Map route", new RectInt(1200, 764, 125, 70), 0, 0);

                material.SetVector("_MinaHands", new Vector4(0, 0, 0, .5f));
                var midway = Render(Vector4.zero);
                Landmark(midway, "Moving grille", 1204, 488, -10.9f, 13.5f);

                material.SetVector("_MinaHands", new Vector4(0, 0, 0, 1));
                var listen = Render(Vector4.zero);
                Landmark(listen, "Lowered grille", 1197, 500, -18.9f, 27.6f);
                Landmark(listen, "Lowered fingers", 1221, 559, -11.3f, 25f);
                Landmark(listen, "Cord plug", 1245, 617, -3.9f, 22.5f);
                Check(listen, "Mouth", new RectInt(1269, 452, 39, 33), 0, 0);
                Check(listen, "Loose curl", new RectInt(1170, 423, 14, 43), 0, 0);
                Check(listen, "Elbow and cable base", new RectInt(1110, 710, 155, 32), 0, 0);
                Check(listen, "Watch and map hand", new RectInt(1335, 712, 230, 143), 0, 0);

                material.SetVector("_MinaHands", Vector4.one);
                var combined = Render(Vector4.one);
                Landmark(combined, "Lowered squeeze", 1234, 522, -13.8f, 24.1f);
                Landmark(combined, "Lowered receiver with breath", 1199, 499, -17f, 26.4f);
                Check(combined, "Map index while listening", new RectInt(1344, 805, 8, 8), 3, -2);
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
