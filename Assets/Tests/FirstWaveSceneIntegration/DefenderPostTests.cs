#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Tests.FirstWaveSceneIntegration
{
    public sealed class DefenderPostTests
    {
        private const string ScenePath = "Assets/Scenes/ShelterDefense.unity";
        private string _previousOverride;
        private string _directory;
        private Scene _scene;
        private FirstWaveController _wave;
        private FirstWaveCombat _combat;
        private SpriteRenderer _groundFlash;
        private SpriteRenderer _upstairsFlash;
        private Transform _upstairsMuzzle;

        [SetUp]
        public void SetUp()
        {
            _previousOverride = FirstWaveController.SaveDirectoryOverride;
            _directory = Path.Combine(Application.temporaryCachePath, "SurvivePosts-" + Guid.NewGuid());
            FirstWaveController.SaveDirectoryOverride = _directory;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);

            FirstWaveController.SaveDirectoryOverride = _previousOverride;
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator StarterReassignedUpstairs_DoesNotFireFromGroundFloor()
        {
            SavePosts(null, "starter");
            yield return LoadScene();

            Assert.That(_combat.GroundDefenderId, Is.Null);
            Assert.That(_combat.UpstairsDefenderId, Is.EqualTo("starter"));
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => _upstairsFlash.enabled);

            Assert.That(_groundFlash.enabled, Is.False);
            Assert.That(_combat.LivingEnemyCount, Is.EqualTo(1), "Only one of the two lethal hits was delivered.");
            Assert.That(_wave.Balance, Is.Zero);
            // The flash stays at the shot while the rifle recovers up to 0.045 units of recoil.
            Assert.That(Vector3.Distance(_upstairsFlash.transform.position, _upstairsMuzzle.position),
                Is.LessThan(0.046f));
            Assert.That(Quaternion.Angle(_upstairsFlash.transform.rotation, _upstairsMuzzle.rotation),
                Is.LessThan(0.01f));
            Assert.That(_upstairsFlash.transform.right.y, Is.LessThan(0f));
            yield return WaitFor(() => !_upstairsFlash.enabled);
        }

        [UnityTest]
        public IEnumerator VacantPost_CannotAttack()
        {
            SavePosts(null, null);
            yield return LoadScene();
            Assert.IsFalse(_wave.TryStartWave());
            // Exercise the combat component separately even though the campaign blocks an unstaffed start.
            _combat.BeginWave(_wave.CurrentWave);
            yield return WaitFor(() =>
            {
                Assert.That(_groundFlash.enabled || _upstairsFlash.enabled, Is.False);
                return _combat.Barricade.CurrentHealth < _combat.Barricade.MaxHealth;
            });
            Assert.That(_wave.Balance, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AssignedDefender_RestoresCorrectPostAfterReload()
        {
            SavePosts("defender-02", "starter");
            yield return LoadScene();
            yield return SceneManager.UnloadSceneAsync(_scene);
            yield return LoadScene();

            Assert.That(_combat.GroundDefenderId, Is.EqualTo("defender-02"));
            Assert.That(_combat.UpstairsDefenderId, Is.EqualTo("starter"));
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => _groundFlash.enabled && _upstairsFlash.enabled);
            Assert.That(_upstairsFlash.transform.position.y, Is.GreaterThan(_groundFlash.transform.position.y));
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(_wave.Balance, Is.EqualTo(20));
        }

        [UnityTest]
        public IEnumerator OlderUpperPostAssignmentReturnsToRosterWithoutRewritingSave()
        {
            SavePosts("starter", null, "defender-02");
            var store = new ProgressStore(_directory);
            byte[] original = File.ReadAllBytes(store.SavePath);
            yield return LoadScene();
            Assert.That(_wave.StatusText, Does.Contain("returned to roster"));
            Assert.IsTrue(_wave.HasHiredFloor2Defender);
            Assert.IsTrue(_wave.HasUsableBalcony("front-3"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            Assert.IsTrue(_wave.TryAssignFloor2Defender());
            Assert.AreEqual("defender-02", _combat.UpstairsDefenderId);
            Assert.AreEqual(ProgressLoadStatus.Loaded, store.Load(out var saved));
            Assert.IsNull(saved.Slots.Single(s => s.Id == "front-3").Defender);
        }

        [UnityTest]
        public IEnumerator UnstaffedSaveCanRestoreItsStartingPostAndPersistBeforeLaunch()
        {
            SavePosts(null, null);
            yield return LoadScene();
            Assert.IsFalse(_wave.CanStartWave);
            Assert.IsTrue(_wave.TryRestoreStartingDefender());
            Assert.IsTrue(_wave.CanStartWave);
            Assert.IsFalse(_wave.TryRestoreStartingDefender());
            Assert.AreEqual(ProgressLoadStatus.Loaded, new ProgressStore(_directory).Load(out var restored));
            Assert.AreEqual(_combat.GroundDefenderId, restored.Slots.Single(s => s.Id == "front-1").Defender);
            Assert.IsTrue(_wave.TryStartWave());
        }

        private void SavePosts(string ground, string upstairs, string third = null)
        {
            var slots = new[]
            {
                new SlotSnapshot("front-1", true, "command", "mina", ground),
                new SlotSnapshot("front-2", true, defender: upstairs),
                new SlotSnapshot("front-3", third != null, defender: third),
                new SlotSnapshot("front-4", false)
            };
            new ProgressStore(_directory).Save(new ProgressSnapshot(0, 2, "kaj-relief-base", slots,
                new[] { "mina", "starter", "defender-02" }, new[] { "command", "workshop", "armory" },
                Array.Empty<string>(), Array.Empty<string>()));
        }

        private IEnumerator LoadScene()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            var roots = _scene.GetRootGameObjects();
            _combat = roots.SelectMany(root => root.GetComponentsInChildren<FirstWaveCombat>()).Single();
            _wave = roots.SelectMany(root => root.GetComponentsInChildren<FirstWaveController>()).Single();

            using var settings = new SerializedObject(_combat);
            _groundFlash = (SpriteRenderer)settings.FindProperty("_muzzleFlash").objectReferenceValue;
            _upstairsFlash = (SpriteRenderer)settings.FindProperty("_floor2MuzzleFlash").objectReferenceValue;
            _upstairsMuzzle = (Transform)settings.FindProperty("_floor2WeaponMuzzle").objectReferenceValue;
            var ground = (Heroes.Hero02Presentation)settings.FindProperty("_defenderPresentation").objectReferenceValue;
            var upstairs = (Heroes.Hero02Presentation)settings.FindProperty("_floor2DefenderPresentation").objectReferenceValue;
            Assert.That(ground.gameObject.activeInHierarchy, Is.EqualTo(_combat.GroundDefenderId != null));
            Assert.That(upstairs.gameObject.activeInHierarchy, Is.EqualTo(_combat.UpstairsDefenderId != null));

            // Spawn within both ranges. Each occupied post can deliver one hit before the next spawn.
            settings.FindProperty("_spawnX").floatValue = 1f;
            settings.FindProperty("_enemyHealth").intValue = 20;
            settings.FindProperty("_defenderAttackInterval").floatValue = 30f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!ready())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Post combat timed out.");
                yield return null;
            }
        }
    }
}
#endif
