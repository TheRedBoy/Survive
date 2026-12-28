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
            var baseCorner = new Vector3(-8.78f, -3.51f);
            var roofCorner = new Vector3(-1.18f, 4.76f);
            Assert.IsFalse(framing.IsWide);
            var left = camera.WorldToViewportPoint(baseCorner);
            var right = camera.WorldToViewportPoint(roofCorner);
            Assert.That((left.x + right.x) / 2f, Is.EqualTo(.28f).Within(.001f));
            Assert.That(left.x, Is.GreaterThan(0f));
            Assert.That(left.y, Is.GreaterThan(.039f));
            Assert.That(right.x, Is.LessThan(.56f));
            Assert.That(right.y, Is.LessThan(.881f));

            var day = camera.transform.position;
            framing.Show(true, true);
            Assert.That(camera.transform.position, Is.EqualTo(day));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsTrue(framing.IsWide);
            Assert.That(camera.WorldToViewportPoint(baseCorner).x, Is.GreaterThan(0f));
            var street = combat.Barricade.transform.position + 10f * Vector3.right;
            Assert.That(camera.WorldToViewportPoint(street).x, Is.LessThanOrEqualTo(1.001f));
            CheckReach(framing, combat, "_defenderAimPivot");

            Assert.IsTrue(wave.TryClearSlot("front-2"));
            Assert.IsTrue(wave.TryAssignHero("front-2", "starter", false));
            framing.Show(true, true);
            CheckReach(framing, combat, "_floor2DefenderAimPivot");
            framing.Show(true, false);
            Assert.IsFalse(framing.GetComponentsInChildren<LineRenderer>().Any(line => line.enabled));
            framing.Show(false, false);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(Vector3.Distance(camera.transform.position, day), Is.LessThan(.001f));
        }

        private static void CheckReach(KajFraming framing, FirstWaveCombat combat, string post)
        {
            var line = framing.GetComponentsInChildren<LineRenderer>().Single(item => item.enabled);
            using var settings = new SerializedObject(combat);
            var pivot = (Transform)settings.FindProperty(post).objectReferenceValue;
            var walker = (Component)settings.FindProperty("_zombieTemplate").objectReferenceValue;
            var aim = walker.transform.TransformPoint(settings.FindProperty("_enemyAimOffset").vector2Value);
            aim.x += line.GetPosition(1).x - walker.transform.position.x;
            Assert.That(Vector2.Distance(aim, pivot.position),
                Is.EqualTo(settings.FindProperty("_defenderRange").floatValue).Within(.001f));
        }
    }
}
#endif
