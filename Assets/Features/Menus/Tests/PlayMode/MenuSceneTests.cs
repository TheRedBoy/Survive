#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuSceneTests
    {
        [UnityTest]
        public IEnumerator FirstActionTracksActualProgressAndBackRestoresHome()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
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
                Assert.AreEqual(5, stack.GetComponentsInChildren<Button>().Length);
                Assert.AreEqual("NewGameButton", stack.GetComponentInChildren<Button>().name);
                var firstPosition = buttons[1].transform.position;
                var primary = buttons[1].image.color;
                Assert.Greater(primary.a, 0);
                Assert.IsFalse(File.Exists(store.SavePath));
                Assert.IsTrue(view.GetComponentsInChildren<Text>().Any(t => t.text == "v" + Application.version));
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
                Assert.AreEqual(6, stack.GetComponentsInChildren<Button>().Length);
                Assert.AreEqual(primary, buttons[0].image.color);
                Assert.AreNotEqual(primary, buttons[1].image.color);
                Assert.Less(Vector3.Distance(firstPosition, buttons[0].transform.position), 1f);
                foreach (var button in buttons)
                {
                    Assert.Greater(button.GetComponentInChildren<Text>().cachedTextGenerator.vertexCount, 4);
                    button.onClick.Invoke();
                    Assert.IsFalse(stack.isActiveAndEnabled);
                    var back = view.GetComponentInChildren<Button>();
                    Assert.AreEqual("BackButton", back.name);
                    back.onClick.Invoke();
                    Assert.IsTrue(stack.isActiveAndEnabled);
                }
                Assert.AreEqual(original, File.ReadAllText(store.SavePath));
            }
            finally
            {
                if (File.Exists(store.SavePath)) File.Delete(store.SavePath);
                string folder = Path.GetDirectoryName(store.SavePath);
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }
    }
}
#endif
