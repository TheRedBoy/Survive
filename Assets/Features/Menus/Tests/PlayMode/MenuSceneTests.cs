#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Cutscenes;
using Survive.Persistence;
using Survive.Waves;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuSceneTests
    {
        [UnityTest]
        public IEnumerator ReorderedBindingsRouteToDedicatedPanelAndBack()
        {
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            var source = Object.FindObjectOfType<MainMenuView>();
            source.gameObject.SetActive(false);
            var view = Object.Instantiate(source, source.transform.parent);
            try
            {
                var panel = new GameObject("SettingsPanel");
                panel.transform.SetParent(view.transform);
                var serialized = new UnityEditor.SerializedObject(view);
                var actions = serialized.FindProperty("_actions");
                actions.MoveArrayElement(4, 0);
                actions.GetArrayElementAtIndex(0).FindPropertyRelative("_panel").objectReferenceValue = panel;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                view.gameObject.SetActive(true);
                view.Refresh(new ProgressStore(Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"))));
                var stack = view.GetComponentInChildren<VerticalLayoutGroup>();
                var buttons = stack.GetComponentsInChildren<Button>(true);
                Assert.IsFalse(buttons[0].gameObject.activeSelf);
                Assert.AreNotEqual(buttons[1].image.color, buttons[4].image.color);
                Assert.IsFalse(panel.activeSelf);
                buttons.Single(b => b.name == "SettingsButton").onClick.Invoke();
                Assert.IsTrue(panel.activeInHierarchy);
                Assert.IsFalse(view.transform.Find("SecondaryPanel").gameObject.activeSelf);
                view.Back();
                Assert.IsFalse(panel.activeSelf);
                Assert.IsTrue(stack.isActiveAndEnabled);
            }
            finally
            {
                Object.Destroy(view.gameObject);
                source.gameObject.SetActive(true);
            }
        }

        [UnityTest]
        public IEnumerator FirstActionTracksActualProgressAndBackRestoresHome()
        {
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            yield return null;
            var view = Object.FindObjectOfType<MainMenuView>();
            var stack = view.GetComponentInChildren<VerticalLayoutGroup>();
            var buttons = stack.GetComponentsInChildren<Button>(true);
            var store = new ProgressStore(Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N")));
            try
            {
                view.Refresh(store);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.IsFalse(buttons[0].gameObject.activeSelf);
                Assert.AreEqual(6, stack.GetComponentsInChildren<Button>().Length);
                Assert.AreEqual("NewGameButton", stack.GetComponentInChildren<Button>().name);
                var firstPosition = buttons[1].transform.position;
                var primary = buttons[1].image.color;
                Assert.Greater(primary.a, 0);
                Assert.IsFalse(File.Exists(store.SavePath));
                var version = view.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Version");
                Assert.AreEqual("v" + Application.version, version.text);
                Assert.Greater(version.mesh.vertexCount, 0);
                buttons[0].onClick.Invoke();
                Assert.IsTrue(stack.isActiveAndEnabled);

                store.Save(new ProgressSnapshot(0, 1, new string[0]));
                view.Refresh(store);
                Assert.IsFalse(buttons[0].gameObject.activeSelf);
                store.Save(new ProgressSnapshot(0, 2, new string[0]));
                var original = File.ReadAllText(store.SavePath);
                view.Refresh(store);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(7, stack.GetComponentsInChildren<Button>().Length);
                Assert.AreEqual(primary, buttons[0].image.color);
                Assert.AreNotEqual(primary, buttons[1].image.color);
                Assert.Less(Vector3.Distance(firstPosition, buttons[0].transform.position), 1f);
                Assert.Greater(buttons[0].GetComponentInChildren<TMP_Text>().mesh.vertexCount, 4);
                foreach (var button in buttons.Skip(1))
                {
                    var label = button.GetComponentInChildren<TMP_Text>();
                    label.ForceMeshUpdate();
                    Assert.Greater(label.mesh.vertexCount, 4);
                    button.onClick.Invoke();
                    Assert.IsFalse(stack.isActiveAndEnabled);
                    if (button.name == "ExitButton" || button.name == "NewGameButton")
                    {
                        var dialog = view.transform.Find(button.name == "ExitButton" ? "ExitPanel" : "NewGamePanel");
                        Assert.IsTrue(dialog.gameObject.activeInHierarchy);
                        dialog.Find("CancelButton").GetComponent<Button>().onClick.Invoke();
                        Assert.IsTrue(stack.isActiveAndEnabled);
                        continue;
                    }
                    bool settings = button.name == "SettingsButton";
                    var heading = settings ? "SettingsPanel/Controls/Heading" : "SecondaryPanel/Heading";
                    Assert.AreEqual(label.text, view.transform.Find(heading).GetComponent<TMP_Text>().text);
                    var back = view.GetComponentsInChildren<Button>()
                        .Single(b => b.name == (settings ? "SettingsBackButton" : "BackButton"));
                    back.onClick.Invoke();
                    Assert.IsTrue(stack.isActiveAndEnabled);
                }
                Assert.AreEqual(original, File.ReadAllText(store.SavePath));

                File.Delete(store.SavePath);
                buttons[0].onClick.Invoke();
                Assert.IsFalse(buttons[0].gameObject.activeSelf);
                Assert.IsTrue(stack.isActiveAndEnabled);
                Assert.IsFalse(File.Exists(store.SavePath));
            }
            finally
            {
                if (File.Exists(store.SavePath)) File.Delete(store.SavePath);
                string folder = Path.GetDirectoryName(store.SavePath);
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator BackOpensExitAndOnlyConfirmationRequestsQuit()
        {
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            var view = Object.FindObjectOfType<MainMenuView>();
            var exit = view.transform.Find("ExitPanel");
            var confirm = exit.Find("ConfirmButton").GetComponent<Button>();
            Assert.IsFalse(exit.gameObject.activeSelf);
            view.Back();
            Assert.IsTrue(exit.gameObject.activeInHierarchy);
            Assert.AreSame(view, confirm.onClick.GetPersistentTarget(0));
            Assert.AreEqual(nameof(MainMenuView.ConfirmExit), confirm.onClick.GetPersistentMethodName(0));
            if (Application.isBatchMode)
            {
                LogAssert.Expect(LogType.Log, "Exit requested.");
                confirm.onClick.Invoke();
            }
            view.Back();
            Assert.IsFalse(exit.gameObject.activeSelf);
            Assert.IsTrue(view.transform.Find("Home").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator NewGamePlaysBothPagesThenStartsWaveOne()
        {
            using var shelter = new IsolatedShelterSave();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(shelter.Store);
            var button = view.GetComponentsInChildren<Button>().Single(b => b.name == "NewGameButton");
            button.onClick.Invoke();
            button.onClick.Invoke();
            view.Back();
            Assert.IsFalse(view.transform.Find("NewGamePanel").gameObject.activeSelf);
            foreach (var page in new[] { "OpeningCutscenePage1", "OpeningCutscenePage2", "OpeningCutscenePage3" })
            {
                yield return WaitForScene(page);
                var comic = Object.FindObjectOfType<ComicCutscenePlayer>();
                Assert.IsTrue(comic.IsPlaying);
                comic.Seek(double.MaxValue);
            }
            yield return CheckFreshShelter(shelter);
        }

        [UnityTest]
        public IEnumerator ConfirmedRestartCanSkipTheWholeIntroFromEitherPage(
            [ValueSource(nameof(SkipPages))] int skipPage)
        {
            using var shelter = new IsolatedShelterSave();
            var store = shelter.Store;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(store);
            // Progress may change after the menu first checked it.
            store.Save(new ProgressSnapshot(73, 4, new[] { "floor-2" }, hasBarbedWire: true));
            var original = File.ReadAllBytes(store.SavePath);
            var button = view.GetComponentsInChildren<Button>().Single(b => b.name == "NewGameButton");
            button.onClick.Invoke();
            var panel = view.transform.Find("NewGamePanel");
            Assert.IsTrue(panel.gameObject.activeInHierarchy);
            view.Back();
            view.ConfirmNewGame();
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            button.onClick.Invoke();
            var confirm = panel.Find("ConfirmButton").GetComponent<Button>();
            confirm.onClick.Invoke();
            confirm.onClick.Invoke();
            yield return WaitForScene("OpeningCutscenePage1");
            if (skipPage >= 2)
            {
                Object.FindObjectOfType<ComicCutscenePlayer>().Seek(double.MaxValue);
                yield return WaitForScene("OpeningCutscenePage2");
            }
            if (skipPage >= 3)
            {
                Object.FindObjectOfType<ComicCutscenePlayer>().Seek(double.MaxValue);
                yield return WaitForScene("OpeningCutscenePage3");
            }
            GameObject.Find("Skip").GetComponent<Button>().onClick.Invoke();
            yield return CheckFreshShelter(shelter);
            Assert.AreEqual(ProgressLoadStatus.Loaded, store.Load(out var reset));
            Assert.AreEqual(1, reset.CurrentWave);
            Assert.AreEqual(0, reset.WalletBalance);
        }

        private static readonly int[] SkipPages = { 1, 2, 3 };

        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != name)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Expected " + name);
                yield return null;
            }
            yield return null;
        }

        private static IEnumerator CheckFreshShelter(IsolatedShelterSave shelter)
        {
            yield return WaitForScene("ShelterDefense");
            var wave = shelter.FindController();
            Assert.AreEqual(WaveState.Ready, wave.State);
            Assert.AreEqual(1, wave.CurrentWave);
            Assert.AreEqual(0, wave.Balance);
            Assert.IsFalse(wave.IsRoomCleared);
            Assert.IsFalse(wave.HasBarbedWire);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(shelter.Store);
            Assert.IsFalse(view.GetComponentsInChildren<Button>().Any(b => b.name == "ContinueButton"));
        }

        [UnityTest]
        public IEnumerator ContinueRestoresSavedShelterWithoutChangingProgress()
        {
            using var shelter = new IsolatedShelterSave();
            var store = shelter.Store;
            store.Save(new ProgressSnapshot(73, 4, new[] { "floor-2" }, hasBarbedWire: true,
                hasHiredFloor2Defender: true, isFloor2DefenderAssigned: true));
            var original = File.ReadAllBytes(store.SavePath);
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(store);
            var button = view.GetComponentInChildren<VerticalLayoutGroup>().GetComponentInChildren<Button>();
            Assert.AreEqual("ContinueButton", button.name);
            button.onClick.Invoke();
            button.onClick.Invoke();

            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != "ShelterDefense")
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Continue did not load ShelterDefense.");
                yield return null;
            }

            Assert.IsTrue(view == null);
            var wave = shelter.FindController();
            Assert.AreEqual(WaveState.Ready, wave.State);
            Assert.AreEqual(4, wave.CurrentWave);
            Assert.AreEqual(73, wave.Balance);
            Assert.IsTrue(wave.IsRoomCleared);
            Assert.IsTrue(wave.HasBarbedWire);
            Assert.IsTrue(wave.HasHiredFloor2Defender);
            Assert.IsTrue(wave.IsFloor2DefenderAssigned);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        }
    }
}
#endif
