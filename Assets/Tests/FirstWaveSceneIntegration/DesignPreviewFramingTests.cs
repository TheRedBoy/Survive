#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Survive.Shelter;
using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Tests.FirstWaveSceneIntegration
{
    public sealed class DesignPreviewFramingTests
    {
        private const string ScenePath = "Assets/Features/Shelter/Design/Scenes/KajDesign.unity";
        private Scene _scene;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private T Find<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>()).Single();

        [UnityTest]
        public IEnumerator DayFitsBesideDrawerAndWideViewShowsActualAssignedReach()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            yield return null;
            var framing = Find<KajFraming>();
            var camera = framing.GetComponent<Camera>();
            var combat = Find<FirstWaveCombat>();
            var wave = Find<FirstWaveController>();
            var baseCorner = wave.Shell.Bounds.min;
            var roofCorner = wave.Shell.Bounds.max;
            Assert.IsFalse(framing.IsWide);
            var left = camera.WorldToViewportPoint(baseCorner);
            var right = camera.WorldToViewportPoint(roofCorner);
            Assert.That((left.x + right.x) / 2f, Is.EqualTo(.28f).Within(.001f));
            Assert.That(left.x, Is.GreaterThan(0f));
            Assert.That(left.y, Is.GreaterThan(.039f));
            Assert.That(right.x, Is.LessThan(.56f));
            Assert.That(right.y, Is.LessThan(.881f));
            Assert.IsNotNull(wave.Shell.Backdrop);
            Assert.That(wave.Shell.Backdrop.NightBlend, Is.EqualTo(0f).Within(.001f));
            AssertBackdropCoversCamera(camera, wave.Shell.Backdrop);

            var day = camera.transform.position;
            framing.Show(true, true);
            Assert.That(camera.transform.position, Is.EqualTo(day));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsTrue(framing.IsWide);
            Assert.That(camera.WorldToViewportPoint(baseCorner).x, Is.EqualTo(0f).Within(.001f));
            AssertBackdropCoversCamera(camera, wave.Shell.Backdrop);
            var street = combat.Barricade.transform.position + 8.5f * Vector3.right;
            Assert.That(camera.WorldToViewportPoint(street).x, Is.LessThanOrEqualTo(1.001f));
            CheckReach(framing, combat, 0);

            Assert.IsTrue(wave.TryClearSlot("front-2"));
            Assert.IsTrue(wave.TryAssignHero("front-2", "starter", false));
            framing.Show(true, true);
            CheckReach(framing, combat, 1);
            framing.Show(true, false);
            Assert.IsFalse(framing.GetComponentsInChildren<LineRenderer>().Any(line => line.enabled));
            framing.Show(false, false);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(Vector3.Distance(camera.transform.position, day), Is.LessThan(.001f));
        }

        private static void AssertBackdropCoversCamera(Camera camera, ShelterBackdrop backdrop)
        {
            var bounds = backdrop.DayRenderer.bounds;
            var min = camera.WorldToViewportPoint(bounds.min);
            var max = camera.WorldToViewportPoint(bounds.max);
            Assert.That(min.x, Is.LessThanOrEqualTo(.001f), "Backdrop left edge gap");
            Assert.That(max.x, Is.GreaterThanOrEqualTo(.999f), "Backdrop right edge gap");
            Assert.That(min.y, Is.LessThanOrEqualTo(.001f), "Backdrop bottom edge gap");
            Assert.That(max.y, Is.GreaterThanOrEqualTo(.999f), "Backdrop top edge gap");
        }

        private static void CheckReach(KajFraming framing, FirstWaveCombat combat, int post)
        {
            var line = framing.GetComponentsInChildren<LineRenderer>().Single(item => item.enabled);
            var pivot = combat.Posts[post].ShotOrigin;
            var aim = combat.AttackSlots[0].position + (Vector3)combat.AimOffset;
            aim.x = line.GetPosition(1).x;
            Assert.That(Vector2.Distance(aim, pivot),
                Is.EqualTo(combat.Range).Within(.001f));
        }
    }
}
#endif
