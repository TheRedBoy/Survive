#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Survive.Persistence;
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
                    if (button.name == "ExitButton")
                    {
                        var exit = view.transform.Find("ExitPanel");
                        Assert.IsTrue(exit.gameObject.activeInHierarchy);
                        exit.Find("CancelButton").GetComponent<Button>().onClick.Invoke();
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
        public IEnumerator ContinueRestoresSavedShelterWithoutChangingProgress()
        {
            var controller = System.Type.GetType("Survive.Waves.FirstWaveController, Assembly-CSharp", true);
            var saveOverride = controller.GetField("_saveDirectoryOverride", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = saveOverride.GetValue(null);
            string directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            var store = new ProgressStore(directory);
            saveOverride.SetValue(null, directory);
            try
            {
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
                var wave = Object.FindObjectOfType(controller);
                Assert.IsNotNull(wave);
                object Read(string name) => controller.GetProperty(name).GetValue(wave);
                Assert.AreEqual("Ready", Read("State").ToString());
                Assert.AreEqual(4, Read("CurrentWave"));
                Assert.AreEqual(73, Read("Balance"));
                Assert.AreEqual(true, Read("IsRoomCleared"));
                Assert.AreEqual(true, Read("HasBarbedWire"));
                Assert.AreEqual(true, Read("HasHiredFloor2Defender"));
                Assert.AreEqual(true, Read("IsFloor2DefenderAssigned"));
                CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            }
            finally
            {
                saveOverride.SetValue(null, previous);
                if (File.Exists(store.SavePath)) File.Delete(store.SavePath);
                if (Directory.Exists(directory)) Directory.Delete(directory);
            }
        }
    }
}
#endif
