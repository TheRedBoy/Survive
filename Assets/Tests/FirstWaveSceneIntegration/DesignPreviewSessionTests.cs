#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Shelter;
using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Tests.FirstWaveSceneIntegration
{
    public sealed class DesignPreviewSessionTests
    {
        private const string ScenePath = "Assets/Features/Shelter/Design/Scenes/KajDesign.unity";
        private string _previousOverride;
        private string _directory;
        private Scene _scene;
        private FirstWaveController _wave;

        [SetUp]
        public void SetUp()
        {
            _previousOverride = FirstWaveController.SaveDirectoryOverride;
            _directory = Path.Combine(Application.temporaryCachePath, "SurvivePreview-" + Guid.NewGuid());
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

        private IEnumerator LoadPreview()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _wave = Find<FirstWaveController>();
            Assert.IsTrue(_wave.IsDesignPreview);
            using var timing = new SerializedObject(_wave);
            timing.FindProperty("_waveWarningSeconds").floatValue = 0;
            timing.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(2, _wave.CurrentWave);
            Assert.AreEqual(125, _wave.Balance);
        }

        private T Find<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>()).Single();

        [UnityTest]
        public IEnumerator PlannerStartsSelectedWaveWithoutReadingOrWritingCampaign()
        {
            var store = new ProgressStore(_directory);
            store.Save(ShelterRules.Kaj().CreateStartingSnapshot(777));
            byte[] original = File.ReadAllBytes(store.SavePath);
            const string path = "Assets/Scenes/ShelterDefense.unity";
            SessionState.SetInt(FirstWaveController.PlannerWaveKey, 2);
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Additive));
                _scene = SceneManager.GetSceneByPath(path);
                yield return null;
                var wave = Find<FirstWaveController>();
                Assert.AreEqual(2, wave.CurrentWave);
                Assert.AreEqual(WaveState.Active, wave.State);
                Assert.AreEqual(125, wave.Balance);
                Assert.IsFalse(wave.IsDesignPreview, "Planner must retain the full night HUD.");
                yield return SceneManager.UnloadSceneAsync(_scene);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            }
            finally { SessionState.EraseInt(FirstWaveController.PlannerWaveKey); }
        }

        [UnityTest]
        public IEnumerator MovingAndHiringDefenders_WinsWaveWithoutTouchingCampaign()
        {
            var store = new ProgressStore(_directory);
            store.Save(ShelterRules.Kaj().CreateStartingSnapshot(777));
            byte[] original = File.ReadAllBytes(store.SavePath);
            yield return LoadPreview();
            var combat = Find<FirstWaveCombat>();
            Assert.IsFalse(_wave.TryClearSlot("front-3"));
            Assert.IsTrue(_wave.TryClearSlot("front-2"));
            Assert.IsTrue(_wave.TryAssignHero("front-2", "starter", false));
            Assert.IsNull(combat.Posts.Single(p => p.SlotId == "front-1").DefenderId);
            Assert.AreEqual("starter", combat.Posts.Single(p => p.SlotId == "front-2").DefenderId);
            Assert.IsFalse(_wave.HasHero("defender-02"));
            Assert.IsTrue(_wave.TryHireHero("defender-02"));
            Assert.IsTrue(_wave.HasHero("defender-02"));
            Assert.IsTrue(_wave.TryAssignHero("front-1", "defender-02", false));
            Assert.AreEqual("defender-02", combat.Posts.Single(p => p.SlotId == "front-1").DefenderId);
            Assert.AreEqual(15, _wave.Balance);

            using (var settings = new SerializedObject(combat))
            {
                settings.FindProperty("_waveTwoEnemyCount").intValue = 1;
                settings.FindProperty("_spawnX").floatValue = 1f;
                settings.FindProperty("_enemyHealth").intValue = 1;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            Assert.IsTrue(_wave.TryStartWave());
            combat.Barricade.TakeDamage(_wave.RepairAmount);
            Assert.IsTrue(_wave.TryEmergencyRepair());
            Assert.AreEqual(_wave.MaxHealth, _wave.CurrentHealth);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (_wave.State == WaveState.Active && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.AreEqual(WaveState.Victory, _wave.State);
            Assert.AreEqual(3, _wave.CurrentWave);
            Assert.AreEqual(60, _wave.Balance);
            Assert.IsTrue(_wave.TryBuild("front-2", "workshop"));
            Assert.IsTrue(_wave.TryAssignHero("front-2", "starter", true));
            Assert.IsNull(combat.Posts.Single(p => p.SlotId == "front-2").DefenderId);
            Assert.AreEqual("starter", _wave.Shelter.GetSlot("front-2").SpecialistId);
            Assert.IsTrue(_wave.TryAssignHero("front-2", "starter", false));
            Assert.IsNull(_wave.Shelter.GetSlot("front-2").SpecialistId);
            Assert.AreEqual("starter", combat.Posts.Single(p => p.SlotId == "front-2").DefenderId);
            yield return SceneManager.UnloadSceneAsync(_scene);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
        }

        [UnityTest]
        public IEnumerator LiveHireWritesBalanceAndRosterBeforeAnotherFrame()
        {
            const string path = "Assets/Scenes/ShelterDefense.unity";
            var store = new ProgressStore(_directory);
            store.Save(new ProgressSnapshot(500, 2, new[] { "floor-2" }));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(path);
            _wave = Find<FirstWaveController>();
            var recruit = _wave.Rules.Heroes.Single(hero => hero.Id == RunProgression.SecondDefender);
            int balance = _wave.Balance;
            Assert.IsTrue(_wave.TryHireFloor2Defender());
            Assert.AreEqual(ProgressLoadStatus.Loaded, store.Load(out var saved));
            Assert.AreEqual(balance - recruit.HireCost, saved.WalletBalance);
            CollectionAssert.Contains(saved.HeroIds, recruit.Id);
            var bytes = File.ReadAllBytes(store.SavePath);
            Assert.IsFalse(_wave.TryHireFloor2Defender());
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(store.SavePath));
        }

        [UnityTest]
        public IEnumerator LiveScene_RestrictsManagementToDaytime()
        {
            const string liveScene = "Assets/Scenes/ShelterDefense.unity";
            new ProgressStore(_directory).Save(new ProgressSnapshot(500, 2, new[] { "floor-2" }));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(liveScene,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(liveScene);
            _wave = Find<FirstWaveController>();
            Assert.IsFalse(_wave.IsDesignPreview);
            Assert.IsTrue(_wave.TryBuild("front-2", "workshop"));
            int balance = _wave.Balance;
            Assert.IsTrue(_wave.TryStartWave());
            Assert.IsFalse(_wave.TryHireHero("defender-02"));
            Assert.IsFalse(_wave.TryAssignHero("front-2", "starter", false));
            Assert.AreEqual(balance, _wave.Balance);
            Assert.IsFalse(_wave.TryDismantle("front-2"));
        }

        [UnityTest]
        public IEnumerator RoomChanges_AllowVacanciesDuringDayAndResetOnReload()
        {
            yield return LoadPreview();
            var upstairs = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RoomSlotView>())
                .Single(room => room.SlotId == "front-2");
            Assert.IsTrue(upstairs.Rubble.Any(piece => piece.activeSelf));
            Assert.IsTrue(_wave.TryClearSlot("front-2"));
            Assert.IsFalse(upstairs.Rubble.Any(piece => piece.activeSelf));
            Assert.IsTrue(_wave.TryBuild("front-2", "workshop"));
            Assert.IsTrue(_wave.TryAssignHero("front-2", "starter", true));
            Assert.IsNull(Find<FirstWaveCombat>().Posts.Single(p => p.SlotId == "front-1").DefenderId);
            Assert.IsFalse(_wave.TryStartWave());
            Assert.IsTrue(_wave.TryAssignHero("front-1", "starter", false));
            Assert.AreEqual("starter", Find<FirstWaveCombat>().Posts.Single(p => p.SlotId == "front-1").DefenderId);
            Assert.IsTrue(_wave.TryRetrofit("front-2", "armory"));
            Assert.IsTrue(_wave.TryStartWave());
            Assert.IsFalse(_wave.TryDismantle("front-2"));
            Assert.IsFalse(_wave.TryAssignHero("front-2", "starter", false));
            Find<FirstWaveCombat>().Barricade.TakeDamage(_wave.MaxHealth);
            yield return null;
            yield return null;
            Assert.AreEqual(WaveState.Defeat, _wave.State);
            Assert.IsTrue(_wave.TryDismantle("front-2"));
            Assert.IsNull(_wave.GetBlueprintId("front-2"));
            yield return SceneManager.UnloadSceneAsync(_scene);
            Assert.IsFalse(Directory.Exists(_directory));
            yield return LoadPreview();
            Assert.IsFalse(_wave.IsRoomCleared);
        }
    }
}
#endif
