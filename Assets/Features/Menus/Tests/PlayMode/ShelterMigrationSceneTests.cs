#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class ShelterMigrationSceneTests
    {
        [UnityTest]
        public IEnumerator CorruptSaveShowsDismissibleWarningAndPreservesFile()
        {
            using var shelter = new IsolatedShelterSave();
            File.WriteAllText(shelter.Store.SavePath, "{broken");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(shelter.Store);
            var panel = view.transform.Find("SecondaryPanel");
            Assert.IsTrue(panel.gameObject.activeInHierarchy);
            Assert.IsNotEmpty(panel.Find("Heading").GetComponent<TMPro.TMP_Text>().text);
            view.Back();
            Assert.IsFalse(panel.gameObject.activeInHierarchy);
            Assert.IsFalse(view.GetComponentsInChildren<Button>().Any(b => b.name == "ContinueButton"));
            Assert.AreEqual("{broken", File.ReadAllText(shelter.Store.SavePath));
        }

        [UnityTest]
        public IEnumerator ContinueRestoresLegacyShelterAndOnlyWritesAfterPurchase()
        {
            using var shelter = new IsolatedShelterSave();
            var store = shelter.Store;
            File.WriteAllText(store.SavePath,
                "{\"_version\":1,\"_walletBalance\":500,\"_currentWave\":4," +
                "\"_clearedRoomIds\":[\"floor-2\",\"floor-4\"],\"_hasBarbedWire\":true," +
                "\"_hasHiredFloor2Defender\":true,\"_isFloor2DefenderAssigned\":true}");
            byte[] original = File.ReadAllBytes(store.SavePath);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(store);
            var resume = view.GetComponentsInChildren<Button>().Single(b => b.name == "ContinueButton");
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            resume.onClick.Invoke();

            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != "ShelterDefense")
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Continue did not load ShelterDefense.");
                yield return null;
            }

            var wave = shelter.FindController();
            Assert.AreEqual(500, wave.Balance);
            Assert.AreEqual(4, wave.CurrentWave);
            Assert.IsTrue(wave.HasBarbedWire);
            Assert.IsTrue(wave.HasHiredFloor2Defender);
            Assert.IsTrue(wave.IsFloor2DefenderAssigned);
            Assert.AreEqual("command", wave.GetBlueprintId("front-1"));
            Assert.IsTrue(wave.HasUsableBalcony("front-2"));
            Assert.IsFalse(wave.HasUsableBalcony("front-3"));
            Assert.IsTrue(wave.HasUsableBalcony("front-4"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));

            Assert.IsTrue(wave.TryBuild("front-2", "workshop"));
            Assert.AreEqual(ProgressLoadStatus.Loaded, store.Load(out var saved));
            var command = saved.Slots.Single(s => s.Id == "front-1");
            Assert.AreEqual("mina", command.Specialist);
            Assert.AreEqual("starter", command.Defender);
            var upstairs = saved.Slots.Single(s => s.Id == "front-2");
            Assert.AreEqual("defender-02", upstairs.Defender);
            Assert.AreEqual("workshop", upstairs.Blueprint);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
    }

    internal sealed class IsolatedShelterSave : System.IDisposable
    {
        private readonly string _directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
        private readonly string _previous;

        public ProgressStore Store { get; }

        public IsolatedShelterSave()
        {
            _previous = FirstWaveController.SaveDirectoryOverride;
            Store = new ProgressStore(_directory);
            Directory.CreateDirectory(_directory);
            FirstWaveController.SaveDirectoryOverride = _directory;
        }

        public FirstWaveController FindController()
        {
            var wave = Object.FindObjectOfType<FirstWaveController>();
            Assert.IsNotNull(wave);
            return wave;
        }

        public void Dispose()
        {
            FirstWaveController.SaveDirectoryOverride = _previous;
            Directory.Delete(_directory, true);
        }
    }
}
#endif
