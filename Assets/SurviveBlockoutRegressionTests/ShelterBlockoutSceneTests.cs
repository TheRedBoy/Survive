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
                .Single(renderer => renderer.sprite.name == "shelter01_kaj_relief_base_empty_shell_v3_transparent");
            Bounds stationBounds = artwork.bounds;
            Assert.That(stationBounds.size.y, Is.EqualTo(7.6f).Within(.001f));
            Assert.LessOrEqual(stationBounds.max.y, 4.051f);
            AssertInFrame(camera, aspect, stationBounds.min, artwork.name);
            AssertInFrame(camera, aspect, stationBounds.max, artwork.name);
            foreach (var renderer in barricade.GetComponentsInChildren<SpriteRenderer>(true)
                         .Where(renderer => renderer.name == "Barricade Base")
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
            var area = second.GetComponent<Shelter.RoomSlotView>().WorldBounds;
            Assert.Greater(area.yMin, second.position.y);
            Assert.Less(area.yMax, third.position.y);
            Assert.Less(first.position.y + area.height, area.yMin);
            Assert.Greater(area.width, 4.6f);
        }

        [Test]
        public void FloorAnchorsMatchTheShellAndRubbleIsDistinct()
        {
            var combat = Root("First Wave").GetComponent<Waves.FirstWaveCombat>();
            var rooms = Root("Tehran police station - four floors").GetComponentsInChildren<Shelter.RoomSlotView>()
                .OrderBy(room => room.transform.position.y).ToArray();
            Assert.AreEqual(4, rooms.Length);
            var shell = Root("First Wave").GetComponent<Waves.FirstWaveController>().Shell;
            Assert.AreEqual("Assets/Features/Shelter/Kaj/KajShell.prefab",
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(shell));
            Assert.AreEqual(3, combat.AttackSlots.Count);
            Assert.IsEmpty(rooms[0].Rubble);
            for (int i = 0; i < rooms.Length; i++)
            {
                Assert.AreEqual(rooms[i], shell.Rooms[i]);
                Assert.IsNotNull(rooms[i].Flash);
                Assert.That(rooms[i].PostAnchor.position.y,
                    Is.EqualTo(rooms[0].PostAnchor.position.y + i * 1.55f).Within(.001f));
                if (i == 0) continue;
                var rubble = rooms[i].Rubble.Single().GetComponent<SpriteRenderer>();
                Assert.IsTrue(rubble.enabled && rubble.gameObject.activeInHierarchy);
                Assert.That(rubble.sprite.name, Does.StartWith($"rubble_variant_{i:00}"));
            }
        }

        [Test]
        public void EachClearanceOnlyRemovesItsOwnOverlay()
        {
            var rooms = Root("First Wave").GetComponent<Waves.FirstWaveController>().Shell.Rooms;
            var run = new Waves.RunProgression(180, 4, false, 125);
            for (int i = 1; i < rooms.Length; i++)
            {
                Assert.IsTrue(run.TryClearRoom(rooms[i].SlotId));
                foreach (var room in rooms)
                    room.Refresh(run.Shelter.GetSlot(room.SlotId));
                for (int j = 1; j < rooms.Length; j++)
                    Assert.AreEqual(j > i, rooms[j].Rubble.Single().activeSelf);
            }
        }

        [Test]
        public void TierChangesPreserveCableAndAnchor()
        {
            var gate = Root("Street - approach from right").GetComponentInChildren<Shelter.BarricadePresentation>();
            var cable = gate.GetComponentInChildren<LineRenderer>();
            Assert.AreEqual(2, cable.positionCount);
            Assert.Greater(cable.GetPosition(1).x, cable.GetPosition(0).x);
            var position = gate.Visual.transform.position;
            try
            {
                for (int tier = 1; tier <= 5; tier++)
                {
                    gate.SetTier(tier);
                    Assert.AreEqual($"barricade_ch1_tier{tier:00}", gate.Visual.sprite.name);
                    Assert.AreEqual(position, gate.Visual.transform.position);
                }
            }
            finally { gate.SetTier(1); }
        }

        [Test]
        public void OwnerArtworkKeepsSourceDimensionsAndAlpha()
        {
            var expected = new[] { (225,471), (298,493), (454,492), (398,497), (378,496),
                (923,243), (924,237), (923,241), (507,522), (731,1038), (1344,756), (1344,756) };
            var paths = System.IO.Directory.GetFiles("Assets/Features/Shelter/Kaj/Art", "*.png")
                .OrderBy(p => p).ToArray();
            Assert.AreEqual(expected.Length, paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i].Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool isOpaqueBackdrop = path.Contains("/tehran_kaj_bg_");
                if (!isOpaqueBackdrop)
                    Assert.IsTrue(importer.DoesSourceTextureHaveAlpha() && importer.alphaIsTransparency, path);
                Assert.IsFalse(importer.mipmapEnabled);
                Assert.AreEqual(expected[i], ((int)sprite.rect.width, (int)sprite.rect.height), path);
            }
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
