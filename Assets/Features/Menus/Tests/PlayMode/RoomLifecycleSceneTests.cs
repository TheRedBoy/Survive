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
            shelter.FindController();

            Assert.AreEqual(false, shelter.Call("HasUsableBalcony", slot));
            Assert.AreEqual(true, shelter.Call("TryClearRoom"));
            Assert.AreEqual(true, shelter.Call("HasUsableBalcony", slot));
            Assert.That(shelter.Call("GetBlueprintId", slot), Is.Null.Or.Empty);
            Assert.AreEqual(440, shelter.Read("Balance"));
            Assert.AreEqual(false, shelter.Read("HasHiredFloor2Defender"));

            Assert.AreEqual(true, shelter.Call("TryBuild", slot, "workshop"));
            Assert.AreEqual("workshop", shelter.Call("GetBlueprintId", slot));
            Assert.AreEqual(true, shelter.Call("TryRetrofit", slot, "armory"));
            Assert.AreEqual("armory", shelter.Call("GetBlueprintId", slot));
            int balance = (int)shelter.Read("Balance");
            Assert.AreEqual(380, balance);

            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            shelter.FindController();
            Assert.AreEqual(balance, shelter.Read("Balance"));
            Assert.AreEqual(true, shelter.Call("HasUsableBalcony", slot));
            Assert.AreEqual("armory", shelter.Call("GetBlueprintId", slot));
            Assert.AreEqual(false, shelter.Read("HasHiredFloor2Defender"));
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
    }
}
#endif
