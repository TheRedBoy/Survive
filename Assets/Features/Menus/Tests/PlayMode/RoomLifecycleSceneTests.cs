#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    public sealed class RoomLifecycleSceneTests
    {
        private static void Tap(KajDesk.Control item)
        {
            Assert.IsTrue(item.Button.isActiveAndEnabled && item.Button.IsInteractable(), item.Button.name);
            item.Button.onClick.Invoke();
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
            yield return CaptureDay(desk);

            string SavedBlueprint()
            {
                Assert.AreEqual(ProgressLoadStatus.Loaded, shelter.Store.Load(out var snapshot));
                Assert.AreEqual(desk.Game.Balance, snapshot.WalletBalance);
                return snapshot.Slots.Single(s => s.Id == "front-2").Blueprint;
            }

            Tap(desk.Rows[0]); // Clear
            Assert.That(SavedBlueprint(), Is.Null.Or.Empty);
            Tap(desk.Rows[0]); // Build
            var first = SavedBlueprint();
            Assert.IsNotEmpty(first);
            Tap(desk.Rows[0]); // Retrofit
            Assert.AreNotEqual(first, SavedBlueprint());
            var dismantle = desk.Rows.Last(row => row.Button.gameObject.activeSelf);
            Tap(dismantle);
            Tap(dismantle);
            Assert.That(SavedBlueprint(), Is.Null.Or.Empty);
            Tap(desk.Tabs[1]);
            Assert.AreEqual(KajDesk.Fa("مینا"), desk.Rows[0].Label.text);
            Assert.AreEqual(KajDesk.Fa("آرش"), desk.Rows[1].Label.text);
            Assert.AreEqual(KajDesk.Fa("استخدام عمو رحمان"), desk.Rows[2].Label.text);
            Tap(desk.Rows[2]);
            Tap(desk.Rows[2]);
            Tap(desk.Rows[0]);
            Tap(desk.Tabs[2]);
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
            Assert.AreEqual(KajDesk.Fa("نورافکن"), desk.Spotlight.Label.text);
            Assert.AreEqual(KajDesk.Fa("تعمیر اضطراری"), desk.Repair.Label.text);
            Assert.AreEqual(KajDesk.Fa($"{desk.Game.SpotlightCost} برق"), desk.Spotlight.Detail.text);
            Object.FindObjectOfType<FirstWaveCombat>().Barricade.TakeDamage(25);
            yield return null;
            Tap(desk.Repair);
            Assert.IsFalse(desk.Repair.Button.interactable);
            Assert.AreEqual(0, desk.RepairBar.fillAmount, .001f);
            Assert.AreEqual(1, desk.SpotlightBar.fillAmount, .001f);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        private static IEnumerator CaptureDay(KajDesk desk)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVE_CAPTURE_PATH");
            if (string.IsNullOrEmpty(directory)) yield break;
            var canvas = desk.GetComponent<Canvas>();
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
                    DesignPreviewUITests.Capture(desk, target, "LiveDay", directory);
                }
                finally
                {
                    desk.World.targetTexture = null;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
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
