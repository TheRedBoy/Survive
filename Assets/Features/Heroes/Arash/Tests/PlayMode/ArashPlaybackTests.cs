#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Survive.Heroes;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Tests.Arash
{
    public sealed class ArashPlaybackTests
    {
        private Scene _preview;

        [UnityTest]
        public IEnumerator OpeningPreviewAndPressingPlayRaisesTheRifleInBothViews()
        {
            const string path = "Assets/Features/Heroes/Arash/Preview/ArashPreview.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
            _preview = SceneManager.GetSceneByPath(path);
            var roots = _preview.GetRootGameObjects();
            var player = roots.SelectMany(root => root.GetComponentsInChildren<ArashPreviewPlayback>()).Single();
            var rig = player.Rig;
            var cameras = roots.SelectMany(root => root.GetComponentsInChildren<Camera>()).ToArray();
            Assert.That(cameras.Length, Is.EqualTo(2));
            yield return null;

            var initialAngle = rig.Muzzle.eulerAngles.z;
            var plantedBoot = rig.NearLeg.End.position;
            var timeout = Time.realtimeSinceStartup + 10f;
            while (Mathf.Abs(Mathf.DeltaAngle(initialAngle, rig.Muzzle.eulerAngles.z)) < 10f &&
                   Time.realtimeSinceStartup < timeout)
                yield return null;

            Assert.That(Mathf.Abs(Mathf.DeltaAngle(initialAngle, rig.Muzzle.eulerAngles.z)), Is.GreaterThanOrEqualTo(10f));
            Assert.That(Vector3.Distance(plantedBoot, rig.NearLeg.End.position), Is.LessThan(0.0001f));
            foreach (var camera in cameras)
            {
                Assert.That(camera.isActiveAndEnabled, Is.True);
                var point = camera.WorldToViewportPoint(rig.Muzzle.position);
                Assert.That(point.z, Is.Positive);
                Assert.That(point.x, Is.InRange(0f, 1f));
                Assert.That(point.y, Is.InRange(0f, 1f));
            }
        }

        [UnityTearDown]
        public IEnumerator ClosePreview()
        {
            if (_preview.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_preview);
        }
    }
}
#endif
