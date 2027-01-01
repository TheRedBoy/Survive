#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using Survive.Waves;
using Survive.Shelter;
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

        private RunProgression ExpandCatalog(bool cleared = false)
        {
            // Swap only the isolated session to exercise future content without mutating shared assets.
            var kaj = _desk.Game.Rules;
            var expanded = new ShelterRules(kaj.Id, kaj.Slots.ToArray(), kaj.Blueprints
                    .Append(new BlueprintRules("clinic", 5, 3, true, "درمانگاه"))
                    .Append(new BlueprintRules("reserve", 5, 3, false, "انبار")).ToArray(),
                kaj.Heroes.Append(new HeroRules("scout", 10, "دیده‌بان")).ToArray(), kaj.UpgradeIds.ToArray());
            if (cleared) Tap(_desk.Rows[0]);
            var field = typeof(FirstWaveController).GetField("_progression", BindingFlags.NonPublic | BindingFlags.Instance);
            var previous = (RunProgression)field.GetValue(_desk.Game);
            var session = new RunProgression(previous.CreateSnapshot(), expanded, 0, new GeneratorPower());
            field.SetValue(_desk.Game, session);
            return session;
        }

        [UnityTest]
        public IEnumerator ExtraRearRoomBlocksFrontBalconyUntilCleared()
        {
            // Exercise a fifth slot without editing the shared shell or campaign assets.
            var game = _desk.Game;
            var shell = game.Shell;
            var original = game.Rules;
            var front = original.Slots[0];
            var rear = new SlotRules("test-rear", false, 5, 1, false, null, null, null,
                combatPostReady: false, floorNumber: front.FloorNumber);
            var rules = new ShelterRules("test-layout", original.Slots.Append(rear).ToArray(),
                original.Blueprints.ToArray(), original.Heroes.ToArray(), original.UpgradeIds.ToArray());
            var run = new RunProgression(rules.CreateStartingSnapshot(100), rules, 0, new GeneratorPower());
            typeof(FirstWaveController).GetField("_progression", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(game, run);

            var extra = Object.Instantiate(shell.RoomFor(front.Id), shell.transform);
            using var view = new UnityEditor.SerializedObject(extra);
            view.FindProperty("_slotId").stringValue = rear.Id;
            view.FindProperty("_postAnchor").objectReferenceValue = null;
            view.ApplyModifiedPropertiesWithoutUndo();
            using var layout = new UnityEditor.SerializedObject(shell);
            var rooms = layout.FindProperty("_rooms");
            rooms.arraySize++;
            rooms.GetArrayElementAtIndex(rooms.arraySize - 1).objectReferenceValue = extra;
            rooms.MoveArrayElement(rooms.arraySize - 1, 0);
            layout.ApplyModifiedPropertiesWithoutUndo();

            _desk.gameObject.SetActive(false);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Menus/Kaj/KajDesk.prefab");
            var desk = Object.Instantiate(prefab).GetComponent<KajDesk>();
            SceneManager.MoveGameObjectToScene(desk.gameObject, _scene);
            desk.Game = game;
            desk.World = _desk.World;
            desk.Framing = _desk.Framing;
            yield return null;
            Assert.AreEqual(rules.Slots.Count, desk.Floors.Length);
            Assert.AreEqual(extra.WorldBounds, desk.RoomBounds(rules.Slots.Count - 1));
            Assert.IsFalse(game.HasUsableBalcony(front.Id));
            Tap(desk.Floors[0]);
            Tap(desk.Rows.Single(row => row.Label.text == KajDesk.Fa("بالکن")));
            Assert.AreEqual(KajDesk.Fa(desk.Theme.BlockedBalcony), desk.Title.text);
            Tap(desk.Rows[0]);
            Assert.AreEqual(KajDesk.Fa($"{rear.ClearCost} سکه"), desk.Rows[0].Detail.text);
            Tap(desk.Rows[0]);
            Assert.IsTrue(game.Shelter.GetSlot(rear.Id).IsCleared);
            Assert.IsTrue(game.HasUsableBalcony(front.Id));
            Assert.IsFalse(game.HasUsableBalcony(rear.Id));
        }

        [UnityTest]
        public IEnumerator ExpandedRosterScrollsAndBindsTheNewHeroOnlyOnce()
        {
            ExpandCatalog();
            Tap(_desk.Tabs[1]);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.Greater(_desk.Options.content.rect.height, _desk.Options.viewport.rect.height);
            var hire = _desk.Rows.Single(row => row.Label.text == KajDesk.Fa("استخدام دیده‌بان"));
            _desk.Options.verticalNormalizedPosition = 0;
            yield return null;
            Tap(hire);
            Assert.AreEqual("scout", hire.Drag.Hero);
            Assert.AreEqual(115, _desk.Game.Balance);
            Tap(_desk.Tabs[0]);
            Tap(_desk.Tabs[1]);
            Assert.AreEqual(_desk.Game.Rules.Heroes.Count, _desk.Rows.Count);
            Assert.AreEqual(KajDesk.Fa("دیده‌بان"), hire.Label.text);
        }

        [UnityTest]
        public IEnumerator ExpandedBlueprintListFiltersLockedAndBuildsAddedDefault()
        {
            var game = _desk.Game;
            var session = ExpandCatalog(cleared: true);
            Tap(_desk.Tabs[0]);
            Assert.Greater(_desk.Rows.Count, 3);
            Assert.IsFalse(_desk.Rows.Any(row => row.Label.text == KajDesk.Fa("انبار")));
            Tap(_desk.Rows.Single(row => row.Label.text == KajDesk.Fa("درمانگاه")));
            Assert.AreEqual("clinic", game.GetBlueprintId("front-2"));
            Assert.AreEqual(60, game.Balance);
            Assert.IsTrue(session.TryUnlockBlueprint("reserve"));
            Tap(_desk.Tabs[0]);
            Assert.IsTrue(_desk.Rows.Any(row => row.Label.text == KajDesk.Fa("انبار")));
            yield return null;
        }

        [UnityTest]
        public IEnumerator IndoorAssignmentShowsBothPostsAndRequiresRestaffingForLaunch()
        {
            Tap(_desk.Rows[0]);
            Tap(_desk.Rows[0]);
            Tap(_desk.Tabs[1]);
            Tap(_desk.Rows.Single(row => row.Drag.Hero == "starter"));
            Tap(_desk.Rows[1]);
            Tap(_desk.Tabs[0]);
            Assert.IsFalse(_desk.Launch.Button.interactable);
            Assert.AreEqual(KajDesk.Fa(_desk.Theme.NeedsDefender), _desk.Launch.Label.text);
            Assert.AreEqual(KajDesk.Fa("خالی"), _desk.Rows.Single(r => r.Label.text == KajDesk.Fa("بالکن")).Detail.text);
            var inside = _desk.Rows.Single(r => r.Label.text == KajDesk.Fa("داخل اتاق"));
            Assert.AreEqual(KajDesk.Fa(_desk.Game.Rules.Heroes.Single(h => h.Id == "starter").DisplayName), inside.Detail.text);
            Tap(inside);
            Tap(_desk.Rows.Single(row => row.Drag.Hero == "starter"));
            Tap(_desk.Rows[0]);
            Assert.IsTrue(_desk.Launch.Button.interactable);
            yield return null;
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
            var dismantle = _desk.Rows.Last(row => row.Button.gameObject.activeSelf);
            Tap(dismantle);
            Assert.IsNotNull(_desk.Game.GetBlueprintId("front-2"));
            Tap(dismantle);
            Assert.IsNull(_desk.Game.GetBlueprintId("front-2"));
            Assert.AreEqual(25, _desk.Game.Balance);
            yield return null;
        }

        [UnityTest]
        public IEnumerator UnaffordableNextBarricadeUpgradeStillShowsItsPrice()
        {
            Tap(_desk.Tabs[2]);
            int health = _desk.Game.MaxHealth;
            Tap(_desk.Rows[1]);
            Assert.AreEqual(health + _desk.Game.BarricadeHealthBonus, _desk.Game.MaxHealth);
            Assert.AreEqual(KajDesk.Fa("150 سکه"), _desk.Rows[1].Detail.text);
            Assert.IsFalse(_desk.Rows[1].Button.interactable);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BarricadePurchasesRefreshPriceAndHealthUntilTheLastTier()
        {
            var game = _desk.Game;
            var rules = game.Rules;
            var run = new RunProgression(rules.CreateStartingSnapshot(1000), rules, 0, new GeneratorPower());
            typeof(FirstWaveController).GetField("_progression", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(game, run);
            Tap(_desk.Tabs[2]);
            int health = game.MaxHealth;
            int balance = game.Balance;
            Assert.AreEqual(1, game.BarricadeLevel);
            foreach (int cost in new[] { 100, 150, 200, 250 })
            {
                var upgrade = _desk.Rows[1];
                Assert.AreEqual(KajDesk.Fa($"{cost} سکه"), upgrade.Detail.text);
                string label = game.HasBarbedWire ? "ارتقای سنگر" : "سیم خاردار";
                Assert.AreEqual(KajDesk.Fa($"{label}   +25"), upgrade.Label.text);
                int level = game.BarricadeLevel;
                Tap(upgrade);
                balance -= cost;
                health += 25;
                Assert.AreEqual(level + 1, game.BarricadeLevel);
                Assert.AreEqual(balance, game.Balance);
                Assert.AreEqual(KajDesk.Fa($"{health}"), _desk.Rows[0].Detail.text);
            }

            yield return null;
            var final = _desk.Rows[1];
            Assert.IsTrue(final.Button.isActiveAndEnabled);
            Assert.IsFalse(final.Button.IsInteractable());
            Assert.IsFalse(final.Coin.enabled);
            Assert.AreEqual(KajDesk.Fa("بالاترین سطح"), final.Detail.text);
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

        private void Capture(RenderTexture target, string name) => Capture(_desk, target, name, "Logs/Kaj");

        internal static void Capture(KajDesk desk, RenderTexture target, string name, string directory)
        {
            Canvas.ForceUpdateCanvases();
            var previous = RenderTexture.active;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                desk.World.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, $"{name}-{target.width}.png"), texture.EncodeToPNG());
                foreach (var label in desk.GetComponentsInChildren<TMP_Text>())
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
