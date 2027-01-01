#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuVisualTests
    {
        private const int Height = 720;

        [UnityTest]
        public IEnumerator AudioControlsFitLandscapeScreens()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var camera = Camera.main;
            var view = Object.FindObjectOfType<MainMenuView>();
            view.GetComponentsInChildren<Button>().Single(b => b.name == "SettingsButton").onClick.Invoke();
            var panel = view.GetComponentInChildren<AudioSettingsView>();
            var output = Directory.CreateDirectory(Path.Combine(Application.dataPath, "../Logs/MenuReview"));
            foreach (var canvas in Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
            }
            foreach (int width in new[] { 960, 1280, 1600 })
            {
                var target = RenderTexture.GetTemporary(width, Height, 24);
                try
                {
                    camera.targetTexture = target;
                    yield return null;
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    Capture(camera, target, Path.Combine(output.FullName, $"audio-{width}.png"));
                    foreach (var control in panel.GetComponentsInChildren<Selectable>())
                    {
                        var bounds = ScreenBounds(control, camera, width);
                        Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(0), control.name);
                        Assert.That(bounds.xMax, Is.LessThanOrEqualTo(width), control.name);
                        Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(0), control.name);
                        Assert.That(bounds.yMax, Is.LessThanOrEqualTo(Height), control.name);
                    }
                    foreach (var text in panel.GetComponentsInChildren<TMPro.TMP_Text>())
                        Assert.IsFalse(text.isTextOverflowing, text.text);
                    if (width == 1280)
                    {
                        panel.GetComponentsInChildren<Button>().Single(b => b.name == "ResetButton").onClick.Invoke();
                        yield return null;
                        Capture(camera, target, Path.Combine(output.FullName, "audio-reset.png"));
                        view.Back();
                        Assert.IsTrue(panel.isActiveAndEnabled);
                    }
                    panel.transform.Find("Controls/Tabs/Tab2").GetComponent<Button>().onClick.Invoke();
                    yield return null;
                    Capture(camera, target, Path.Combine(output.FullName, $"game-{width}.png"));
                    var toggles = panel.GetComponentsInChildren<Toggle>();
                    CollectionAssert.AreEquivalent(new[] { "HealthBarsToggle", "DamageNumbersToggle" },
                        toggles.Select(toggle => toggle.name));
                    foreach (var toggle in toggles)
                    {
                        var row = ScreenBounds(toggle, camera, width);
                        Assert.That(row.xMin, Is.GreaterThanOrEqualTo(0));
                        Assert.That(row.xMax, Is.LessThanOrEqualTo(width));
                        Assert.That(row.yMin, Is.GreaterThanOrEqualTo(0));
                        Assert.That(row.yMax, Is.LessThanOrEqualTo(Height));
                    }
                    Assert.IsFalse(ScreenBounds(toggles[0], camera, width)
                        .Overlaps(ScreenBounds(toggles[1], camera, width)));
                    foreach (var text in panel.GetComponentsInChildren<TMPro.TMP_Text>())
                        Assert.IsFalse(text.isTextOverflowing, text.text);
                    panel.transform.Find("Controls/Tabs/Tab0").GetComponent<Button>().onClick.Invoke();
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
        }

        [UnityTest]
        public IEnumerator HomeShowsArtworkAndPrimaryActionAcrossAspectRatios()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            // Hold normal power during the skyline comparison, even on a slow runner.
            Object.FindObjectOfType<MenuPower>().enabled = false;
            var camera = Camera.main;
            var view = Object.FindObjectOfType<MainMenuView>();
            var art = Object.FindObjectOfType<MenuBackdrop>().GetComponent<RawImage>();
            var stack = view.GetComponentInChildren<VerticalLayoutGroup>();
            var overlays = Object.FindObjectsOfType<Canvas>()
                .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            var store = new ProgressStore(directory);
            var output = Directory.CreateDirectory(Path.Combine(Application.dataPath, "../Logs/MenuReview"));
            var originalTarget = camera.targetTexture;
            try
            {
                foreach (var canvas in overlays)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                }

                foreach (var state in new[] { "fresh", "returning" })
                {
                    if (state == "returning") store.Save(new ProgressSnapshot(0, 2, new string[0]));
                    view.Refresh(store);
                    var buttons = stack.GetComponentsInChildren<Button>();
                    Assert.AreEqual(state == "fresh" ? "NewGameButton" : "ContinueButton", buttons[0].name);
                    foreach (int width in new[] { 1280, 1544, 1600, 960 })
                    {
                        var target = RenderTexture.GetTemporary(width, Height, 24);
                        try
                        {
                            camera.targetTexture = target;
                            yield return null;
                            yield return null;
                            Canvas.ForceUpdateCanvases();
                            string path = Path.Combine(output.FullName, $"{state}-{width}.png");
                            var pixels = Capture(camera, target, path);
                            CheckFraming(art, camera, width);
                            var bounds = buttons.Select(b => ScreenBounds(b, camera, width)).ToArray();
                            CheckPixels(pixels, width, bounds[0], path);
                            if (width == 1280 && state == "returning")
                            {
                                buttons.Last().onClick.Invoke();
                                yield return null;
                                var dialog = view.transform.Find("ExitPanel");
                                Assert.IsTrue(dialog.gameObject.activeInHierarchy);
                                foreach (var button in dialog.GetComponentsInChildren<Button>())
                                    ScreenBounds(button, camera, width);
                                Capture(camera, target, Path.Combine(output.FullName, "exit.png"));
                                view.Back();
                                buttons.Single(b => b.name == "NewGameButton").onClick.Invoke();
                                yield return null;
                                var warning = view.transform.Find("NewGamePanel/Question").GetComponent<TMPro.TMP_Text>();
                                Assert.IsTrue(warning.isActiveAndEnabled);
                                Assert.IsFalse(warning.isTextOverflowing);
                                Capture(camera, target, Path.Combine(output.FullName, "new-game.png"));
                                view.Back();
                            }
                            if (width == 1280 && state == "fresh")
                            {
                                var frames = new Color32[4][];
                                frames[0] = pixels;
                                for (int i = 1; i < frames.Length; i++)
                                {
                                    yield return new WaitForSecondsRealtime(.8f);
                                    frames[i] = Capture(camera, target, Path.Combine(output.FullName, $"fresh-{width}-{i}.png"));
                                }
                                CheckSkylineAndPaper(frames, width, art, camera);
                                art.material.SetFloat("_PowerDip", 1f);
                                var dimmed = Capture(camera, target, Path.Combine(output.FullName, "power-dip.png"));
                                art.material.SetFloat("_PowerDip", 0f);
                                CheckPowerDip(frames[3], dimmed, width, bounds[0]);
                            }
                        }
                        finally
                        {
                            camera.targetTexture = originalTarget;
                            RenderTexture.ReleaseTemporary(target);
                        }
                    }
                }
            }
            finally
            {
                foreach (var canvas in overlays)
                {
                    canvas.worldCamera = null;
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                if (File.Exists(store.SavePath)) File.Delete(store.SavePath);
                if (Directory.Exists(directory)) Directory.Delete(directory);
            }
        }

        private static void CheckFraming(RawImage art, Camera camera, int width)
        {
            var screen = ScreenBounds(art, camera, width);
            var fade = ScreenBounds(art.transform.parent.Find("Left Fade"), camera, width);
            var paper = ScreenBounds(art.transform.parent.Find("Painted Paper"), camera, width);
            var uv = art.uvRect;
            float sourceWidth = art.texture.width - 566;
            float expectedWidth = Mathf.Min(width * .675f, Height * sourceWidth / art.texture.height);
            Assert.AreEqual(0, uv.yMin);
            Assert.AreEqual(1, uv.yMax);
            Assert.AreEqual(0, screen.yMin, .5f);
            Assert.AreEqual(Height, screen.yMax, .5f);
            Assert.AreEqual(width, screen.xMax, .5f);
            Assert.AreEqual(expectedWidth, screen.width, .5f);
            Assert.AreEqual(screen.width / screen.height, uv.width * art.texture.width / art.texture.height, .001f);
            Assert.AreEqual(566 + (sourceWidth - uv.width * art.texture.width) * .53f, uv.xMin * art.texture.width, .5f);
            Assert.AreEqual(screen.xMin, fade.xMin, .5f);
            Assert.AreEqual(width * .125f, fade.width, .5f);
            Assert.AreEqual(screen.xMin + width * .095f, paper.xMax, .5f);
        }

        private static void CheckPowerDip(Color32[] normal, Color32[] dimmed, int width, Rect primary)
        {
            for (int y = (int)primary.yMin; y < primary.yMax; y += 3)
            for (int x = (int)primary.xMin; x < primary.xMax; x += 3)
            {
                int index = y * width + x;
                if (!normal[index].Equals(dimmed[index]))
                    Assert.Fail($"Power dip affected the primary button at {x},{y}");
            }

            // The desk and Mina occupy the lower right of this 16:9 capture.
            int before = 0, after = 0;
            for (int y = Height / 8; y < Height / 3; y += 4)
            for (int x = width / 2; x < width * 9 / 10; x += 4)
            {
                int index = y * width + x;
                before += normal[index].r;
                after += dimmed[index].r;
            }
            Assert.Less(after, before * .9f, "Room did not visibly dim");
        }

        private static void CheckSkylineAndPaper(Color32[][] frames, int width, RawImage art, Camera camera)
        {
            var screen = ScreenBounds(art, camera, width);
            // Atlas coordinates start at the top left. ReadPixels starts at the bottom left.
            Vector2 ToScreen(float x, float y)
            {
                var uv = new Vector2(x / art.texture.width, 1f - y / art.texture.height);
                return Rect.NormalizedToPoint(screen, Rect.PointToNormalized(art.uvRect, uv));
            }

            Rect Region(int left, int top, int right, int bottom)
            {
                var min = ToScreen(left, bottom);
                var max = ToScreen(right, top);
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            var skyline = Region(916, 74, 1187, 332);
            var distantFire = Region(1438, 208, 1496, 278);
            var lamp = Region(758, 368, 1142, 542);
            var radio = Region(1044, 556, 1102, 614);
            var mina = Region(1110, 198, 1672, 710);
            var mapFingers = Region(1325, 755, 1518, 850);
            var shoulder = Region(1470, 385, 1630, 510);
            int shoulderMotion = 0;
            var plume = Region(930, 100, 1050, 208);
            var upperPlume = Region(935, 100, 1010, 157);
            var outerEdge = Region(1005, 145, 1040, 185);
            var secondPlume = Region(1090, 165, 1155, 216);
            var flames = Region(970, 220, 1052, 277);
            var secondFire = Region(1124, 216, 1170, 257);
            int upperChanges = 0, edgeChanges = 0, secondPlumeChanges = 0;
            int textureMin = 255, textureMax = 0;
            for (int i = 1; i < frames.Length; i++)
            {
                int smoke = 0, fire = 0, secondary = 0;
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    Color32 a = frames[i - 1][index], b = frames[i][index];
                    if (i == 1 && x >= 20 && x < 90 && y > 30 && y < 680)
                    {
                        textureMin = Mathf.Min(textureMin, a.b);
                        textureMax = Mathf.Max(textureMax, a.b);
                    }
                    int change = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                    if (change <= 3) continue;
                    var point = new Vector2(x + .5f, y + .5f);
                    if (!skyline.Contains(point) && !distantFire.Contains(point) &&
                        !lamp.Contains(point) && !radio.Contains(point) && !mina.Contains(point) &&
                        !mapFingers.Contains(point))
                        Assert.Fail($"Unexpected movement outside animated regions at {x},{y} in frame {i}");
                    if (change >= 20 && shoulder.Contains(point)) shoulderMotion++;
                    if (change >= 12 && plume.Contains(point)) smoke++;
                    // Count strong changes across all intervals so a passing gap in the smoke is allowed.
                    if (change >= 48)
                    {
                        if (upperPlume.Contains(point)) upperChanges++;
                        if (outerEdge.Contains(point)) edgeChanges++;
                        if (secondPlume.Contains(point)) secondPlumeChanges++;
                    }
                    if (change >= 24 && flames.Contains(point)) fire++;
                    if (change >= 24 && secondFire.Contains(point)) secondary++;
                }
                Assert.Greater(smoke, 100, $"Smoke should visibly drift in frame {i}");
                Assert.Greater(fire, 50, $"Main flames should flicker in frame {i}");
                Assert.Greater(secondary, 15, $"Secondary flames should flicker in frame {i}");
            }
            Assert.Greater(shoulderMotion, 150, "Mina's shoulder should rise with her breath");
            Assert.Greater(upperChanges, 150, "Smoke should drift above the main fire");
            Assert.Greater(edgeChanges, 25, "The outer silhouette of the main plume should shift");
            Assert.Greater(secondPlumeChanges, 100, "Smoke should drift above the secondary fire");
            // Follow the plume's lean. Detached puffs leave sky in one or more bands.
            for (int top = 182; top < 222; top += 5)
            {
                int center = Mathf.RoundToInt(1145f - .43f * (248f - (top + 2.5f)));
                var band = Region(center - 15, top, center + 15, top + 5);
                for (int i = 0; i < frames.Length; i++)
                {
                    int darkPixels = 0;
                    for (int y = Mathf.CeilToInt(band.yMin - .5f); y + .5f < band.yMax; y++)
                    for (int x = Mathf.CeilToInt(band.xMin - .5f); x + .5f < band.xMax; x++)
                    {
                        if (frames[i][y * width + x].b < 70) darkPixels++;
                    }
                    Assert.GreaterOrEqual(darkPixels, 3, $"Secondary smoke gap at atlas y={top} in frame {i}");
                }
            }
            Assert.Greater(textureMax - textureMin, 4, "Painted menu background is flat");
        }

        private static Color32[] Capture(Camera camera, RenderTexture target, string path)
        {
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, Height, TextureFormat.RGB24, false);
            try
            {
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, Height), 0, 0, false);
                File.WriteAllBytes(path, image.EncodeToPNG());
                return image.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(image);
            }
        }

        private static Rect ScreenBounds(Component element, Camera camera, int width)
        {
            var corners = new Vector3[4];
            ((RectTransform)element.transform).GetWorldCorners(corners);
            var min = camera.WorldToScreenPoint(corners[0]);
            var max = camera.WorldToScreenPoint(corners[2]);
            if (element is Button)
                Assert.IsTrue(min.x >= 0 && min.y >= 0 && max.x <= width && max.y <= Height,
                    $"{element.name} outside {width}x{Height} at {min} to {max}");
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void CheckPixels(Color32[] pixels, int width, Rect primary, string path)
        {
            int red = 0;
            for (int y = (int)primary.yMin; y < primary.yMax; y++)
            for (int x = (int)primary.xMin; x < primary.xMax; x++)
            {
                var p = pixels[y * width + x];
                if (p.r > 80 && p.r > 2 * p.g && p.r > 2 * p.b) red++;
            }
            Assert.Greater(red, primary.width * primary.height * .1f, $"Missing red highlight in {path}");

            // Sample the artwork away from the left menu and bottom-right branding.
            int darkest = 255, lightest = 0;
            for (int y = Height / 4; y < Height * 9 / 10; y += 4)
            for (int x = width / 2; x < width * 9 / 10; x += 4)
            {
                var p = pixels[y * width + x];
                int brightness = (p.r + p.g + p.b) / 3;
                darkest = Mathf.Min(darkest, brightness);
                lightest = Mathf.Max(lightest, brightness);
            }
            Assert.Greater(lightest - darkest, 30, $"Blank artwork in {path}");
        }
    }
}
#endif

