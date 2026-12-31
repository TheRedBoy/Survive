#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class RoomLifecycleSceneTests
    {
        private static void Tap(KajDesk.Control item)
        {
            Assert.IsTrue(item.Button.isActiveAndEnabled && item.Button.IsInteractable(), item.Button.name);
            item.Button.onClick.Invoke();
        }

        private static void TapRoom(KajDesk desk, int floor, bool balcony = false)
        {
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = desk.World.WorldToScreenPoint((balcony ? desk.BalconyBounds(floor) : desk.RoomBounds(floor)).center)
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            // Batch Editor can have no active display. Check the actual uGUI surfaces in that case.
            var camera = desk.GetComponent<GraphicRaycaster>().eventCamera;
            var surface = desk.Markers.GetComponentsInChildren<Image>().Single(image =>
                image.raycastTarget && image.Raycast(pointer.position, camera) &&
                RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform, pointer.position, camera));
            if (Display.activeEditorGameViewTarget == desk.World.targetDisplay || hits.Count > 0)
            {
                Assert.IsNotEmpty(hits);
                Assert.AreSame(surface.gameObject, hits[0].gameObject);
            }
            Assert.IsNotNull(ExecuteEvents.ExecuteHierarchy(surface.gameObject, pointer, ExecuteEvents.pointerClickHandler));
            Assert.AreEqual(desk.Theme.Gold, desk.Floors[floor].Button.image.color);
        }

        [UnityTest]
        public IEnumerator BalconyIsSeparateFromRoomAndPersistsPlacementAndSwap()
        {
            using var shelter = new IsolatedShelterSave();
            shelter.Store.Save(new ProgressSnapshot(500, 2, System.Array.Empty<string>()));
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            var desk = Object.FindObjectOfType<KajDesk>();
            yield return null;
            for (int i = 0; i < desk.Floors.Length; i++)
            {
                Assert.AreEqual(desk.RoomBounds(i).xMax, desk.BalconyBounds(i).xMin);
                TapRoom(desk, i, true);
                if (desk.Game.Shelter.Slots[i].HasUsableBalcony) continue;
                Assert.AreEqual(KajDesk.Fa(desk.Theme.BlockedBalcony), desk.Title.text);
                Assert.AreEqual(KajDesk.Fa(desk.Theme.ClearBalconyTip), desk.Advice.text);
            }
            TapRoom(desk, 1, true);
            Assert.AreEqual(desk.Theme.DefenseArt, desk.Banner.uvRect);
            yield return CaptureDay(desk, "BlockedBalcony");
            Tap(desk.Rows[0]);
            Assert.AreEqual(500, desk.Game.Balance);
            Tap(desk.Rows[0]);
            Assert.IsTrue(desk.Game.TryHireHero("defender-02"));
            int balance = desk.Game.Balance;
            TapRoom(desk, 1, true);
            Assert.AreEqual(KajDesk.Fa(desk.Theme.PlaceDefender), desk.Title.text);
            Assert.AreEqual(KajDesk.Fa("خالی"), desk.Rows[0].Detail.text);
            yield return CaptureDay(desk, "EmptyBalcony");
            void Place(string id)
            {
                var name = KajDesk.Fa(desk.Game.Rules.Heroes.Single(h => h.Id == id).DisplayName);
                Tap(desk.Rows.Single(row => row.Button.gameObject.activeSelf && row.Label.text == name));
                Assert.AreEqual(name, desk.Rows[0].Detail.text);
            }
            Place("defender-02");
            Assert.AreEqual(KajDesk.Fa(desk.Theme.ReplaceDefender), desk.Title.text);
            yield return CaptureDay(desk, "StaffedBalcony");
            Place("starter");
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            var game = shelter.FindController();
            Assert.AreEqual("defender-02", game.Shelter.Slots[0].DefenderId);
            Assert.AreEqual("starter", game.Shelter.Slots[1].DefenderId);
            Assert.AreEqual(balance, game.Balance);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator RoomTouchesSelectWithoutSpendingAndRespectLocksAndBalance()
        {
            using var shelter = new IsolatedShelterSave();
            shelter.Store.Save(new ProgressSnapshot(0, 2, System.Array.Empty<string>()));
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            var desk = Object.FindObjectOfType<KajDesk>();
            Tap(desk.Tabs[2]);
            yield return null;
            for (int i = 0; i < desk.Floors.Length; i++)
            {
                TapRoom(desk, i);
                var room = desk.Game.Shelter.Slots[i];
                if (room.IsCleared) continue;
                Assert.AreEqual(KajDesk.Fa(desk.Theme.ClearAction), desk.Rows[0].Label.text);
                Assert.AreEqual(KajDesk.Fa($"{room.Definition.ClearCost} سکه"), desk.Rows[0].Detail.text);
                Assert.IsFalse(desk.Rows[0].Button.IsInteractable());
                if (room.Definition.UnlockWave > desk.Game.CurrentWave)
                    Assert.AreEqual(KajDesk.Fa($"موج {room.Definition.UnlockWave}"), desk.Rows[1].Detail.text);
            }
            Tap(desk.Preview);
            Assert.IsFalse(desk.Markers.activeInHierarchy);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator LiveDeskSavesEachDayPurchaseAndLaunchesPersianNightHud()
        {
            using var shelter = new IsolatedShelterSave();
            shelter.Store.Save(new ProgressSnapshot(500, 2, System.Array.Empty<string>()));
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            var desk = Object.FindObjectOfType<KajDesk>();
            Assert.AreSame(shelter.FindController(), desk.Game);
            Assert.IsFalse(desk.Game.IsDesignPreview);
            Assert.IsFalse(desk.Framing.IsWide);
            Assert.IsNull(typeof(FirstWaveController).GetMethod("OnGUI",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            Assert.AreEqual(KajDesk.Fa("پاکسازی آوار"), desk.Rows[0].Label.text);
            yield return null;
            TapRoom(desk, 0);
            TapRoom(desk, 1);
            Assert.AreEqual(500, desk.Game.Balance);
            Assert.AreSame(desk.Theme.Banners, desk.Banner.texture);
            Assert.AreEqual(desk.Theme.ClearanceArt, desk.Banner.uvRect);
            Assert.AreSame(desk.Theme.Icons, desk.Rows[0].Emblem.texture);
            Assert.IsTrue(desk.Rows[0].Coin.enabled);
            Assert.IsFalse(desk.Rows[1].Coin.enabled);
            Assert.IsFalse(desk.Rows[0].Emblem.raycastTarget || desk.Rows[0].Plate.raycastTarget);
            yield return CaptureDay(desk, "LiveDay", combat: false);

            string SavedBlueprint()
            {
                Assert.AreEqual(ProgressLoadStatus.Loaded, shelter.Store.Load(out var snapshot));
                Assert.AreEqual(desk.Game.Balance, snapshot.WalletBalance);
                return snapshot.Slots.Single(s => s.Id == "front-2").Blueprint;
            }

            Tap(desk.Rows[0]); // Clear
            Assert.That(SavedBlueprint(), Is.Null.Or.Empty);
            TapRoom(desk, 0);
            TapRoom(desk, 1);
            Assert.AreEqual(KajDesk.Fa(desk.Theme.BuildTitle), desk.Title.text);
            Assert.AreEqual(desk.Theme.ConstructionArt, desk.Banner.uvRect);
            Assert.AreNotEqual(desk.Rows[0].Emblem.uvRect, desk.Rows[1].Emblem.uvRect);
            foreach (var plan in desk.Game.Rules.Blueprints.Where(plan => desk.Game.IsBlueprintUnlocked(plan.Id)
                         && !desk.Game.Shelter.Slots.Any(slot => slot.BlueprintId == plan.Id)))
            {
                var option = desk.Rows.Single(row => row.Label.text == KajDesk.Fa(plan.DisplayName));
                Assert.AreEqual(KajDesk.Fa($"{plan.BuildCost} سکه"), option.Detail.text);
            }
            yield return CaptureDay(desk, "LiveBuild");
            Tap(desk.Rows[0]); // Build
            TapRoom(desk, 1);
            var first = SavedBlueprint();
            Assert.IsNotEmpty(first);
            Tap(desk.Rows[0]); // Retrofit
            Assert.AreNotEqual(first, SavedBlueprint());
            var dismantle = desk.Rows.Last(row => row.Button.gameObject.activeSelf);
            Tap(dismantle);
            Tap(dismantle);
            Assert.That(SavedBlueprint(), Is.Null.Or.Empty);
            Tap(desk.Tabs[1]);
            Assert.AreSame(desk.Theme.TeamBanner, desk.Banner.texture);
            Assert.AreEqual(desk.Theme.TeamArt, desk.Banner.uvRect);
            Assert.AreEqual(KajDesk.Fa("مینا"), desk.Rows[0].Label.text);
            Assert.AreEqual(KajDesk.Fa("آرش"), desk.Rows[1].Label.text);
            Assert.AreEqual(KajDesk.Fa("استخدام عمو رحمان"), desk.Rows[2].Label.text);
            Assert.AreSame(desk.Theme.Roster, desk.Rows[1].Emblem.texture);
            Assert.AreNotEqual(desk.Rows[0].Emblem.uvRect, desk.Rows[1].Emblem.uvRect);
            Assert.IsFalse(desk.Rows[0].Coin.enabled);
            Assert.IsTrue(desk.Rows[2].Coin.enabled);
            yield return CaptureDay(desk, "Roster");
            Tap(desk.Rows[2]);
            Assert.IsFalse(desk.Rows[2].Coin.enabled);
            Tap(desk.Rows[2]);
            Tap(desk.Rows[0]);
            Tap(desk.Tabs[2]);
            Assert.AreSame(desk.Theme.Banners, desk.Banner.texture);
            Assert.AreEqual(desk.Theme.DefenseArt, desk.Banner.uvRect);
            yield return CaptureDay(desk, "Gate");
            Tap(desk.Rows[1]);
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            desk = Object.FindObjectOfType<KajDesk>();
            Assert.IsTrue(desk.Game.HasBarbedWire);
            Assert.IsTrue(desk.Game.IsFloor2DefenderAssigned);
            Assert.AreEqual(230, desk.Game.Balance);
            var day = desk.World.transform.position;
            Tap(desk.Launch);
            Assert.IsTrue(desk.Framing.IsWide);
            Assert.AreEqual(day, desk.World.transform.position);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.Greater(Vector3.Distance(day, desk.World.transform.position), .01f);
            Assert.IsFalse(desk.Drawer.blocksRaycasts);
            Assert.AreEqual(KajDesk.Fa("نور فرابنفش"), desk.Spotlight.Label.text);
            Assert.AreEqual(KajDesk.Fa("تعمیر اضطراری"), desk.Repair.Label.text);
            Assert.AreEqual(KajDesk.Fa($"{desk.Game.SpotlightCost} برق"), desk.Spotlight.Detail.text);
            yield return CaptureDay(desk, "NightHud", combat: true);
            Object.FindObjectOfType<FirstWaveCombat>().Barricade.TakeDamage(25);
            yield return null;
            Tap(desk.Repair);
            Assert.IsFalse(desk.Repair.Button.interactable);
            Assert.AreEqual(0, desk.RepairBar.fillAmount, .001f);
            Assert.AreEqual(1, desk.SpotlightBar.fillAmount, .001f);
            yield return CaptureDay(desk, "RepairCooldown", combat: true);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        private static void AssertTopHud(KajDesk desk, bool combat, int width)
        {
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(combat, desk.HealthBar.isActiveAndEnabled);
            Assert.AreEqual(combat, desk.PowerBar.isActiveAndEnabled);
            Assert.IsTrue(desk.Phase.isActiveAndEnabled && desk.Coins.isActiveAndEnabled);
            Assert.AreEqual(combat, desk.Health.isActiveAndEnabled);
            Assert.AreEqual(combat, desk.Power.isActiveAndEnabled);
            Assert.AreEqual(!combat, desk.Skyline.isActiveAndEnabled);
            if (combat)
            {
                AssertMeter(desk.PowerBar, desk.Game.CurrentPower, desk.Game.MaxPower);
                AssertMeter(desk.HealthBar, desk.Game.CurrentHealth, desk.Game.MaxHealth);
                AssertCombatAction(desk.Repair, desk.Theme.NightActions, width);
                AssertCombatAction(desk.Spotlight, desk.Theme.ProjectorIcon, width);
                Assert.AreEqual(desk.Theme.SpotlightArt, desk.Spotlight.Emblem.uvRect);
                Assert.AreEqual(desk.Theme.UvAccent, desk.SpotlightBar.color);
            }

            var labels = new[] { desk.Phase, desk.Coins, desk.Health, desk.Power };
            var spans = labels.Where(label => label.isActiveAndEnabled).Select(label =>
            {
                label.ForceMeshUpdate();
                var bounds = label.textBounds;
                Assert.Greater(bounds.size.x, 0f, label.name);
                return (label.name, left: label.transform.TransformPoint(bounds.min).x,
                    right: label.transform.TransformPoint(bounds.max).x);
            }).OrderBy(span => span.left).ToArray();
            for (int i = 1; i < spans.Length; i++)
                Assert.LessOrEqual(spans[i - 1].right, spans[i].left,
                    $"{spans[i - 1].name} overlaps {spans[i].name} at {width} × 720");
        }

        private static void AssertCombatAction(KajDesk.Control action, Texture atlas, int width)
        {
            string context = $"{action.Button.name} at {width} × 720";
            Assert.IsNotNull(action.Plate, context);
            Assert.IsTrue(action.Plate.isActiveAndEnabled, context);
            Assert.IsFalse(action.Plate.raycastTarget, context);
            Assert.AreSame(action.Plate, action.Button.targetGraphic, context);
            Assert.IsTrue(action.Button.GetComponent<Image>().raycastTarget, context);
            var emblem = action.Emblem;
            Assert.IsNotNull(emblem, context);
            Assert.IsTrue(emblem.isActiveAndEnabled, context);
            Assert.IsFalse(emblem.raycastTarget, context);
            Assert.IsNotNull(atlas, context);
            Assert.AreSame(atlas, emblem.texture, context);
            Assert.Greater(emblem.color.a, 0f, context);
            Assert.Greater(emblem.uvRect.width, 0f, context);
            Assert.Greater(emblem.uvRect.height, 0f, context);

            var title = action.Label;
            title.ForceMeshUpdate();
            var bounds = title.textBounds;
            Assert.Greater(bounds.size.x, 0f, context);
            var icon = emblem.rectTransform;
            var min = icon.InverseTransformPoint(title.transform.TransformPoint(bounds.min));
            var max = icon.InverseTransformPoint(title.transform.TransformPoint(bounds.max));
            Assert.IsFalse(icon.rect.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y)),
                $"Title overlaps emblem on {context}");
        }

        private static void AssertMeter(Image meter, int current, int maximum)
        {
            // Unity falls back to a full rectangle for a sprite-less filled Image.
            Assert.IsNotNull(meter.sprite, meter.name);
            Assert.AreEqual(Image.Type.Filled, meter.type);
            Assert.AreEqual(Image.FillMethod.Horizontal, meter.fillMethod);
            Assert.AreEqual((float)current / maximum, meter.fillAmount, .001f, meter.name);
        }

        private static IEnumerator CaptureDay(KajDesk desk, string name, bool? combat = null)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVE_CAPTURE_PATH");
            bool capture = !string.IsNullOrEmpty(directory);
            if (!capture && !combat.HasValue) yield break;
            var canvas = desk.GetComponent<Canvas>();
            var mode = canvas.renderMode;
            var originalCamera = canvas.worldCamera;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = desk.World;
            canvas.planeDistance = 1;
            foreach (int width in new[] { 1280, 1600 })
            {
                var target = RenderTexture.GetTemporary(width, 720, 24);
                try
                {
                    desk.World.targetTexture = target;
                    yield return null;
                    yield return null;
                    if (combat.HasValue) AssertTopHud(desk, combat.Value, width);
                    if (capture) DesignPreviewUITests.Capture(desk, target, name, directory);
                }
                finally
                {
                    desk.World.targetTexture = null;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
            canvas.renderMode = mode;
            canvas.worldCamera = originalCamera;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClearingUnlocksBalconyBeforeConstructionAndRetrofitSurvivesReload()
        {
            const string slot = "front-2";
            using var shelter = new IsolatedShelterSave();
            shelter.Store.Save(new ProgressSnapshot(500, 2, System.Array.Empty<string>()));
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            var wave = shelter.FindController();

            Assert.IsFalse(wave.HasUsableBalcony(slot));
            Assert.IsTrue(wave.TryClearRoom());
            Assert.IsTrue(wave.HasUsableBalcony(slot));
            Assert.That(wave.GetBlueprintId(slot), Is.Null.Or.Empty);
            Assert.AreEqual(440, wave.Balance);
            Assert.IsFalse(wave.HasHiredFloor2Defender);

            Assert.IsTrue(wave.TryBuild(slot, "workshop"));
            Assert.AreEqual("workshop", wave.GetBlueprintId(slot));
            Assert.AreEqual(400, wave.Balance);
            Assert.IsTrue(wave.TryRetrofit(slot, "armory"));
            Assert.AreEqual("armory", wave.GetBlueprintId(slot));
            int balance = wave.Balance;
            Assert.AreEqual(380, balance);

            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            wave = shelter.FindController();
            Assert.AreEqual(balance, wave.Balance);
            Assert.IsTrue(wave.HasUsableBalcony(slot));
            Assert.AreEqual("armory", wave.GetBlueprintId(slot));
            Assert.IsFalse(wave.HasHiredFloor2Defender);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
    }
}
#endif
