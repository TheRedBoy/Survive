using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Shelter.Tests
{
    public sealed class ShelterBackdropTests
    {
        private const string DayPath = "Assets/Features/Shelter/Kaj/Art/tehran_kaj_bg_day_v3_final.png";
        private const string NightPath = "Assets/Features/Shelter/Kaj/Art/tehran_kaj_bg_night_v3_final.png";
        private const string ShellPath = "Assets/Features/Shelter/Kaj/KajShell.prefab";
        private const string MenuPath = "Assets/Features/Menus/Scenes/MainMenu.unity";

        [TestCase(DayPath)]
        [TestCase(NightPath)]
        public void BackdropSpritesImportWithExpectedPivotAndStayOutOfMainMenu(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
            Assert.That(importer.mipmapEnabled, Is.False, path);
            Assert.That(importer.isReadable, Is.False, path);
            Assert.That(importer.spritePixelsToUnits, Is.EqualTo(75f).Within(0.01f), path);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.That(sprite, Is.Not.Null, path);
            Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(1344f, 756f)), path);
            Assert.That(sprite.pivot.x, Is.EqualTo(0f).Within(0.01f), path);
            Assert.That(sprite.pivot.y, Is.EqualTo(110f).Within(0.01f), path);

            var menuDeps = AssetDatabase.GetDependencies(MenuPath, true);
            Assert.That(menuDeps, Does.Not.Contain(path));
        }

        [Test]
        public void KajShellWiresDayAndNightBackdropRenderers()
        {
            var shell = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath).GetComponent<ShelterShellView>();
            Assert.That(shell.Backdrop, Is.Not.Null);
            Assert.That(shell.Backdrop.DayRenderer, Is.Not.Null);
            Assert.That(shell.Backdrop.NightRenderer, Is.Not.Null);
            Assert.That(shell.Backdrop.DayRenderer.sortingOrder, Is.EqualTo(-10));
            Assert.That(shell.Backdrop.NightRenderer.sortingOrder, Is.EqualTo(-9));
            Assert.That(AssetDatabase.GetAssetPath(shell.Backdrop.DayRenderer.sprite), Is.EqualTo(DayPath));
            Assert.That(AssetDatabase.GetAssetPath(shell.Backdrop.NightRenderer.sprite), Is.EqualTo(NightPath));
        }

        [TestCase(16f / 9f)]
        [TestCase(20f / 9f)]
        public void BackdropCrossfadesAndCoversFullCameraViewport(float aspect)
        {
            var host = new GameObject("BackdropHost");
            var cameraGo = new GameObject("TestCam");
            try
            {
                var dayGo = new GameObject("Day");
                dayGo.transform.SetParent(host.transform, false);
                var day = dayGo.AddComponent<SpriteRenderer>();
                day.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DayPath);

                var nightGo = new GameObject("Night");
                nightGo.transform.SetParent(host.transform, false);
                var night = nightGo.AddComponent<SpriteRenderer>();
                night.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(NightPath);

                var backdrop = host.AddComponent<ShelterBackdrop>();
                backdrop.Configure(day, night);
                backdrop.SetNight(false, immediate: true);
                Assert.That(backdrop.NightBlend, Is.EqualTo(0f));
                Assert.That(night.color.a, Is.EqualTo(0f).Within(0.001f));

                backdrop.SetNight(true, immediate: true);
                Assert.That(backdrop.NightBlend, Is.EqualTo(1f));
                Assert.That(night.color.a, Is.EqualTo(1f).Within(0.001f));

                backdrop.SetNight(false, immediate: true);
                Assert.That(backdrop.NightBlend, Is.EqualTo(0f));

                var cam = cameraGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.aspect = aspect;
                cam.transform.position = new Vector3(-1f, 0.5f, -10f);

                backdrop.FitToCamera(cam, -8.5f);
                Assert.That(host.transform.position.y, Is.EqualTo(-3.55f).Within(0.001f));

                var bounds = day.bounds;
                var min = cam.WorldToViewportPoint(bounds.min);
                var max = cam.WorldToViewportPoint(bounds.max);
                Assert.That(min.x, Is.LessThanOrEqualTo(0.001f));
                Assert.That(max.x, Is.GreaterThanOrEqualTo(0.999f));
                Assert.That(min.y, Is.LessThanOrEqualTo(0.001f));
                Assert.That(max.y, Is.GreaterThanOrEqualTo(0.999f));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(cameraGo);
            }
        }
    }
}
