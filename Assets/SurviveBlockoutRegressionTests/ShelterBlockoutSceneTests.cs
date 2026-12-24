using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Survive.Tests
{
    public sealed class ShelterBlockoutSceneTests
    {
        private const string ScenePath = "Assets/Scenes/ShelterDefense.unity";
        private Scene _scene;
        private bool _openedScene;

        [SetUp]
        public void OpenShelter()
        {
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _openedScene = !_scene.isLoaded;
            if (_openedScene)
            {
                _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            Assert.That(_scene.IsValid(), Is.True);
            Assert.That(_scene.isDirty, Is.False);
        }

        [TearDown]
        public void CloseShelter()
        {
            if (_openedScene && _scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void SpriteAndSceneComponentReferencesResolve()
        {
            GameObject[] roots = _scene.GetRootGameObjects();
            var sprites = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
            Assert.That(sprites, Is.Not.Empty);
            foreach (SpriteRenderer renderer in sprites)
            {
                Assert.That(renderer.sprite, Is.Not.Null, renderer.name);
                Assert.That(renderer.sharedMaterial, Is.Not.Null, renderer.name);
            }

            foreach (Transform sceneObject in roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)))
            {
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(sceneObject.gameObject),
                    Is.Zero, sceneObject.name);
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(20f / 9f)]
        public void OrthographicFrameContainsStationAndCombatPosts(float aspect)
        {
            var camera = Root("Main Camera").GetComponent<Camera>();
            Assert.That(camera.orthographic, Is.True);
            var station = Root("Tehran police station - four floors");
            var street = Root("Street - approach from right");
            var barricade = Child(street, "Barricade - across lane, front faces right");
            var enemy = Child(street, "Enemy marker - barricade approach side");
            var artwork = station.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(renderer => renderer.sprite.name == "ShelterCutaway");
            Bounds stationBounds = artwork.bounds;
            AssertInFrame(camera, aspect, stationBounds.min, artwork.name);
            AssertInFrame(camera, aspect, stationBounds.max, artwork.name);
            foreach (var renderer in barricade.GetComponentsInChildren<SpriteRenderer>(true)
                         .Where(renderer => renderer.name is "Barricade Base" or "Barricade Upgrade 01")
                         .Append(Child(enemy, "Walker 01").GetComponent<SpriteRenderer>()))
            {
                AssertInFrame(camera, aspect, renderer.bounds.min, renderer.name);
                AssertInFrame(camera, aspect, renderer.bounds.max, renderer.name);
            }
        }

        [Test]
        public void FloorTwoTapAreaCoversItsRoomAndExcludesTheAdjacentFloors()
        {
            var station = Root("Tehran police station - four floors");
            Transform first = Child(station, "Floor 1 - open front office");
            Transform second = Child(station, "Floor 2 - blocked room");
            Transform third = Child(station, "Floor 3 - blocked room");
            SerializedObject controller = ReadController();
            var origin = (Transform)controller.FindProperty("_roomTapOrigin").objectReferenceValue;
            Rect area = controller.FindProperty("_roomTapArea").rectValue;
            Assert.That(origin.parent, Is.SameAs(second));
            Vector3 bottomLeft = origin.TransformPoint(area.min);
            Vector3 topRight = origin.TransformPoint(area.max);
            Assert.That(bottomLeft.y, Is.GreaterThan(second.position.y));
            Assert.That(topRight.y, Is.LessThan(third.position.y));
            Assert.That(first.position.y + area.height, Is.LessThan(bottomLeft.y));
            Assert.That(area.width, Is.GreaterThan(7f));
        }

        [Test]
        public void GroundFloorHeroIsActiveAndAllUpperRoomsHaveVisibleRubble()
        {
            var station = Root("Tehran police station - four floors");
            Transform first = Child(station, "Floor 1 - open front office");
            GameObject hero = Child(first, "Hero02Defender").gameObject;
            Assert.That(hero.activeInHierarchy, Is.True);
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hero),
                Is.EqualTo("Assets/Features/Heroes/Hero02/Prefabs/Hero02Defender.prefab"));
            Assert.That(Child(first, "Defender - standing at ground-floor post").gameObject.activeInHierarchy, Is.False);

            foreach (Transform floor in new[] { Child(station, "Floor 2 - blocked room"),
                         Child(station, "Floor 3 - blocked room"), Child(station, "Floor 4 - blocked room") })
            {
                Transform rubble = Child(floor, "Rubble - blocked stairwell door");
                var renderer = Child(rubble, "Large rubble").GetComponent<SpriteRenderer>();
                Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy, Is.True, floor.name);
                Transform outline = Child(floor, "Whole-room touch area - review outline");
                Assert.That(outline.GetComponentsInChildren<SpriteRenderer>().Any(edge => edge.enabled), Is.False);
            }
        }

        private SerializedObject ReadController()
        {
            var controller = Root("First Wave").GetComponents<MonoBehaviour>()
                .Single(component => component.GetType().FullName == "Survive.Waves.FirstWaveController");
            return new SerializedObject(controller);
        }

        private Transform Root(string name) =>
            _scene.GetRootGameObjects().Single(root => root.name == name).transform;

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            Assert.That(child, Is.Not.Null, $"{parent.name} / {name}");
            return child;
        }

        private static void AssertInFrame(Camera camera, float aspect, Vector3 position, string name)
        {
            Vector3 viewport = camera.WorldToViewportPoint(position);
            float viewportX = 0.5f + (viewport.x - 0.5f) * camera.aspect / aspect;
            Assert.That(viewportX, Is.InRange(0f, 1f), name);
            Assert.That(viewport.y, Is.InRange(0f, 1f), name);
            Assert.That(viewport.z, Is.InRange(camera.nearClipPlane, camera.farClipPlane), name);
        }
    }
}
