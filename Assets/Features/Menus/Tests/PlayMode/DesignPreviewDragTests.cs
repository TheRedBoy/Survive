#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class DesignPreviewDragTests
    {
        private Scene _scene;
        private KajDesk _desk;
        private KajDrag _row;
        private int _floor;

        [UnitySetUp]
        public IEnumerator Open()
        {
            const string path = "Assets/Features/Shelter/Design/Scenes/KajDesign.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(path);
            _desk = _scene.GetRootGameObjects().Select(go => go.GetComponent<KajDesk>()).Single(d => d);
            yield return null;
            _desk.Rows[0].Button.onClick.Invoke(); // Clear the selected post.
            _desk.Tabs[1].Button.onClick.Invoke();
            _desk.Rows[2].Button.onClick.Invoke(); // Hire the reserve.
            _row = _desk.Rows[2].Drag;
            Assert.IsNotNull(_row.Hero);
            _floor = Enumerable.Range(0, _desk.Floors.Length).Single(i =>
                _desk.Game.Shelter.Slots[i].CanAssignDefender && _desk.Game.Shelter.Slots[i].DefenderId == null);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (_scene.isLoaded) yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private PointerEventData Begin()
        {
            var pointer = new PointerEventData(EventSystem.current) { pointerDrag = _row.gameObject };
            ExecuteEvents.Execute(_row.gameObject, pointer, ExecuteEvents.beginDragHandler);
            Assert.IsTrue(_desk.Ghost.gameObject.activeSelf);
            pointer.position = _desk.World.WorldToScreenPoint(_desk.BalconyBounds(_floor).center);
            return pointer;
        }

        private void Release(PointerEventData pointer)
        {
            ExecuteEvents.Execute(_row.gameObject, pointer, ExecuteEvents.endDragHandler);
            Assert.IsFalse(_desk.Ghost.gameObject.activeSelf);
            Assert.IsFalse(_desk.Framing.IsWide);
            Assert.IsTrue(_desk.Drawer.interactable && _desk.Drawer.blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator ImmediateDropUsesVisibleDayPost()
        {
            string hero = _row.Hero;
            Release(Begin());
            Assert.AreEqual(hero, _desk.Game.Shelter.Slots[_floor].DefenderId);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InterruptedDragCannotCommitOnLateRelease()
        {
            var pointer = Begin();
            pointer.position = _desk.World.WorldToScreenPoint(_desk.RoomBounds(_floor).center);
            Release(pointer);
            Assert.IsNull(_desk.Game.Shelter.Slots[_floor].DefenderId);

            pointer = Begin();
            _desk.SendMessage("OnApplicationFocus", false);
            Assert.IsFalse(_desk.Ghost.gameObject.activeSelf);
            Release(pointer);
            Assert.IsNull(_desk.Game.Shelter.Slots[_floor].DefenderId);

            pointer = Begin();
            ExecuteEvents.Execute(_row.gameObject, pointer, ExecuteEvents.cancelHandler);
            Release(pointer);
            Assert.IsNull(_desk.Game.Shelter.Slots[_floor].DefenderId);

            pointer = Begin();
            pointer.pointerId++;
            Release(pointer);
            Assert.IsNull(_desk.Game.Shelter.Slots[_floor].DefenderId);

            pointer = Begin();
            pointer.position = _desk.World.pixelRect.max;
            Release(pointer);
            Assert.IsNull(_desk.Game.Shelter.Slots[_floor].DefenderId);
            yield return null;
        }

        [UnityTest]
        public IEnumerator VerticalGestureInOverflowListScrollsInsteadOfMovingHero()
        {
            var scroll = _row.GetComponentInParent<ScrollRect>();
            Assert.IsNotNull(scroll);
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, scroll.viewport.rect.height * 2);
            var pointer = new PointerEventData(EventSystem.current)
            {
                pointerDrag = _row.gameObject,
                position = Vector2.up * scroll.viewport.rect.height
            };
            ExecuteEvents.Execute(_row.gameObject, pointer, ExecuteEvents.beginDragHandler);
            Assert.AreEqual(scroll.gameObject, pointer.pointerDrag);
            Assert.IsFalse(_desk.Ghost.gameObject.activeSelf);
            ExecuteEvents.Execute(pointer.pointerDrag, pointer, ExecuteEvents.endDragHandler);
            yield return null;
        }
    }
}
#endif
