using System.Linq;
using NUnit.Framework;
using Survive.Heroes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Survive.Tests.Arash
{
    public sealed class ArashPreviewTests
    {
        private const string PreviewPath = "Assets/Features/Heroes/Arash/Preview/ArashPreview.unity";
        private const string PrefabPath = "Assets/Features/Heroes/Arash/Arash.prefab";

        private Scene _previous;
        private Scene _preview;
        private bool _openedPreview;
        private GameObject[] _roots;

        [SetUp]
        public void SetUp()
        {
            _previous = SceneManager.GetActiveScene();
            _preview = SceneManager.GetSceneByPath(PreviewPath);
            _openedPreview = !_preview.isLoaded;
            if (_openedPreview)
                _preview = EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Additive);
            _roots = _preview.GetRootGameObjects();
        }

        [TearDown]
        public void TearDown()
        {
            if (_openedPreview && _preview.isLoaded)
            {
                SceneManager.SetActiveScene(_previous);
                EditorSceneManager.CloseScene(_preview, true);
            }
        }

        [Test]
        public void BothCamerasFrameTheSamePrefabAtInspectionAndShelterScale()
        {
            var rigs = _roots.SelectMany(root => root.GetComponentsInChildren<ArashRig>(true)).ToArray();
            Assert.That(rigs, Has.Length.EqualTo(1));
            ArashRig rig = rigs[0];
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(rig), Is.EqualTo(PrefabPath));
            ArashPreviewPlayback playback = _roots.SelectMany(root => root.GetComponentsInChildren<ArashPreviewPlayback>()).Single();
            Assert.That(playback.Rig, Is.EqualTo(rig));
            Assert.That(playback.Speed, Is.EqualTo(0.5f));

            var cameras = _roots.SelectMany(root => root.GetComponentsInChildren<Camera>()).OrderBy(c => c.rect.x).ToArray();
            Assert.That(cameras, Has.Length.EqualTo(2));
            Camera close = cameras[0];
            Camera station = cameras[1];
            Assert.That(station.orthographicSize, Is.EqualTo(5f));
            Assert.That(station.rect.height, Is.EqualTo(1f));
            Assert.That(close.rect.xMax, Is.EqualTo(station.rect.xMin).Within(0.00001f));
            Assert.That(close.orthographicSize, Is.LessThan(station.orthographicSize));

            var floor = _roots.Single(root => root.name == "Sole contact line").GetComponent<SpriteRenderer>();
            Assert.That(floor.bounds.max.y, Is.EqualTo(rig.transform.position.y).Within(0.00001f));
            Assert.That(station.cullingMask & (1 << floor.gameObject.layer), Is.Zero);
            Assert.That(close.cullingMask & (1 << floor.gameObject.layer), Is.Not.Zero);
            var scenery = _roots.Single(root => root.name == "Station artwork").GetComponentsInChildren<SpriteRenderer>();
            Assert.That(scenery, Is.Not.Empty);
            foreach (var sprite in scenery)
            {
                Assert.That(sprite.sprite, Is.Not.Null);
                Assert.That(station.cullingMask & (1 << sprite.gameObject.layer), Is.Not.Zero);
                Assert.That(close.cullingMask & (1 << sprite.gameObject.layer), Is.Zero);
            }
            foreach (var sprite in rig.GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.That(station.cullingMask & (1 << sprite.gameObject.layer), Is.Not.Zero);
                Assert.That(close.cullingMask & (1 << sprite.gameObject.layer), Is.Not.Zero);
            }
        }

        [Test]
        public void FullSilhouetteFitsInsideTheCloseCameraThroughTheLoop()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var sample = Object.Instantiate(prefab);
            try
            {
                var playback = _roots.SelectMany(root => root.GetComponentsInChildren<ArashPreviewPlayback>()).Single();
                sample.transform.position = playback.Rig.transform.position;
                var rig = sample.GetComponent<ArashRig>();
                Camera close = _roots.Single(root => root.name == "Joint inspection").GetComponent<Camera>();
                // Use the exported 1280 × 720 layout regardless of the Editor's Game view resolution.
                Vector3 center = close.transform.position;
                float halfHeight = close.orthographicSize;
                float halfWidth = halfHeight * (1280f * close.rect.width / 720f);
                var sprites = sample.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(sprites, Is.Not.Empty);
                for (int i = 0; i <= 80; i++)
                {
                    rig.SampleLoop(ArashRig.LoopDuration * i / 80f);
                    foreach (var sprite in sprites)
                    {
                        if (!sprite.enabled || sprite.sprite == null)
                            continue;
                        Bounds bounds = sprite.bounds;
                        Assert.That(bounds.min.x, Is.GreaterThan(center.x - halfWidth), sprite.name);
                        Assert.That(bounds.max.x, Is.LessThan(center.x + halfWidth), sprite.name);
                        Assert.That(bounds.min.y, Is.GreaterThan(center.y - halfHeight), sprite.name);
                        Assert.That(bounds.max.y, Is.LessThan(center.y + halfHeight), sprite.name);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(sample);
            }
        }
    }
}
