#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Survive.Persistence;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    public sealed class RoomLifecycleSceneTests
    {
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
