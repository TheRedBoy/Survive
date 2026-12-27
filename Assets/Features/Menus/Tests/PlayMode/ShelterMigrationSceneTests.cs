#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Survive.Persistence;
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

            shelter.FindController();
            Assert.AreEqual(500, shelter.Read("Balance"));
            Assert.AreEqual(4, shelter.Read("CurrentWave"));
            Assert.AreEqual(true, shelter.Read("HasBarbedWire"));
            Assert.AreEqual(true, shelter.Read("HasHiredFloor2Defender"));
            Assert.AreEqual(true, shelter.Read("IsFloor2DefenderAssigned"));
            Assert.AreEqual("command", shelter.Call("GetBlueprintId", "front-1"));
            Assert.AreEqual(true, shelter.Call("HasUsableBalcony", "front-2"));
            Assert.AreEqual(false, shelter.Call("HasUsableBalcony", "front-3"));
            Assert.AreEqual(true, shelter.Call("HasUsableBalcony", "front-4"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));

            Assert.AreEqual(true, shelter.Call("TryBuild", "front-2", "workshop"));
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

    // The menu test assembly cannot directly reference the scene's Assembly-CSharp controller.
    internal sealed class IsolatedShelterSave : System.IDisposable
    {
        private readonly System.Type _controller = System.Type.GetType(
            "Survive.Waves.FirstWaveController, Assembly-CSharp", true);
        private readonly string _directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
        private readonly FieldInfo _override;
        private readonly object _previous;
        private Object _wave;

        public ProgressStore Store { get; }

        public IsolatedShelterSave()
        {
            _override = _controller.GetField("_saveDirectoryOverride", BindingFlags.Static | BindingFlags.NonPublic);
            _previous = _override.GetValue(null);
            Store = new ProgressStore(_directory);
            Directory.CreateDirectory(_directory);
            _override.SetValue(null, _directory);
        }

        public void FindController()
        {
            _wave = Object.FindObjectOfType(_controller);
            Assert.IsNotNull(_wave);
        }

        public object Read(string property) => _controller.GetProperty(property).GetValue(_wave);

        public object Call(string method, params object[] args) => _controller.GetMethod(method).Invoke(_wave, args);

        public void Dispose()
        {
            _override.SetValue(null, _previous);
            Directory.Delete(_directory, true);
        }
    }
}
#endif
