#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Waves;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    public sealed class DesignPreviewUITests
    {
        private Scene _scene;
        private KajDesk _desk;

        [UnitySetUp]
        public IEnumerator Open()
        {
            const string path = "Assets/Features/Shelter/Design/Scenes/KajDesign.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(path);
            _desk = _scene.GetRootGameObjects().Select(go => go.GetComponent<KajDesk>()).Single(d => d);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (_scene.isLoaded) yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private static void Tap(KajDesk.Control item)
        {
            Assert.IsTrue(item.Button.isActiveAndEnabled && item.Button.IsInteractable(), item.Button.name);
            item.Button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator HireAndDragToBalcony()
        {
            Tap(_desk.Rows[0]);
            Tap(_desk.Tabs[1]);
            Tap(_desk.Rows[2]);
            Assert.AreEqual(15, _desk.Game.Balance);
            var drag = _desk.Rows[2].Drag;
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(drag.gameObject, pointer, ExecuteEvents.beginDragHandler);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsTrue(_desk.Framing.IsWide);
            pointer.position = _desk.World.WorldToScreenPoint(new Vector3(-3, -.81f));
            ExecuteEvents.Execute(drag.gameObject, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(drag.gameObject, pointer, ExecuteEvents.endDragHandler);
            Assert.IsTrue(_desk.Game.IsFloor2DefenderAssigned);
            Assert.IsFalse(_desk.Framing.IsWide);
            Assert.IsTrue(_desk.Drawer.interactable);
        }

        [UnityTest]
        public IEnumerator DismantlingRequiresConfirmation()
        {
            Tap(_desk.Rows[0]);
            Tap(_desk.Rows[0]);
            Tap(_desk.Rows[2]);
            Assert.IsNotNull(_desk.Game.GetBlueprintId("front-2"));
            Tap(_desk.Rows[2]);
            Assert.IsNull(_desk.Game.GetBlueprintId("front-2"));
            Assert.AreEqual(25, _desk.Game.Balance);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BarricadeCanOnlyBePurchasedOnce()
        {
            Tap(_desk.Tabs[2]);
            int health = _desk.Game.MaxHealth;
            Tap(_desk.Rows[1]);
            Assert.AreEqual(health + _desk.Game.BarbedWireHealthBonus, _desk.Game.MaxHealth);
            Assert.IsFalse(_desk.Rows[1].Button.interactable);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LayoutAndRoomFlow()
        {
            var camera = _desk.World;
            var canvas = _desk.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            canvas.sortingOrder = 100;
            foreach (int width in new[] { 1600, 1280 })
            {
                var target = RenderTexture.GetTemporary(width, 720, 24);
                try
                {
                    camera.targetTexture = target;
                    yield return null;
                    yield return null;
                    Capture(target, "Day");
                    var corners = new Vector3[4];
                    ((RectTransform)_desk.Drawer.transform).GetWorldCorners(corners);
                    Assert.Greater(camera.WorldToScreenPoint(corners[0]).x,
                        camera.WorldToScreenPoint(new Vector3(-1.18f, 0)).x);
                    if (width != 1280) continue;
                    Tap(_desk.Floors[3]);
                    Assert.IsFalse(_desk.Rows[0].Button.interactable);
                    Tap(_desk.Floors[1]);
                    Tap(_desk.Rows[0]);
                    Assert.AreEqual(65, _desk.Game.Balance);
                    Tap(_desk.Rows[0]);
                    string first = _desk.Game.GetBlueprintId("front-2");
                    Assert.IsNotNull(first);
                    yield return null;
                    Capture(target, "Built");
                    Tap(_desk.Rows[0]);
                    Assert.AreNotEqual(first, _desk.Game.GetBlueprintId("front-2"));
                    Assert.AreEqual(5, _desk.Game.Balance);
                    Tap(_desk.Preview);
                    yield return new WaitForSecondsRealtime(.4f);
                    Capture(target, "Range");
                    Tap(_desk.Return);
                    Tap(_desk.Launch);
                    yield return new WaitForSecondsRealtime(1.7f);
                    Assert.AreEqual(WaveState.Active, _desk.Game.State);
                    Assert.IsTrue(_desk.Battle.activeSelf);
                    Assert.IsFalse(_desk.Drawer.blocksRaycasts);
                    Capture(target, "Combat");
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
        }

        private void Capture(RenderTexture target, string name)
        {
            Canvas.ForceUpdateCanvases();
            var previous = RenderTexture.active;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                _desk.World.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                Directory.CreateDirectory("Logs/Kaj");
                File.WriteAllBytes($"Logs/Kaj/{name}-{target.width}.png", texture.EncodeToPNG());
                foreach (var label in _desk.GetComponentsInChildren<TMP_Text>())
                    Assert.IsFalse(label.isTextOverflowing, label.name);
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(texture);
            }
        }
    }
}
#endif
