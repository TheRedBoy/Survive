#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class CampaignValidationSceneTests
    {
        [UnityTest]
        public IEnumerator CampaignValidation_IsIdenticalInMenuAndShelter()
        {
            using var shelter = new IsolatedShelterSave();
            var store = shelter.Store;
            store.Save(new ProgressSnapshot(70, 2, System.Array.Empty<string>(), hasBarbedWire: true));
            yield return SceneManager.LoadSceneAsync("MainMenu");
            var view = Object.FindObjectOfType<MainMenuView>();
            view.Refresh(store);
            var resume = view.GetComponentsInChildren<Button>().Single(b => b.name == "ContinueButton");

            // Continue must recheck the file even when the previous read was valid.
            string json = File.ReadAllText(store.SavePath).Replace("barbed-wire-01", "missing-upgrade");
            File.WriteAllText(store.SavePath, json);
            var original = File.ReadAllBytes(store.SavePath);
            resume.onClick.Invoke();
            Assert.That(view.transform.Find("SecondaryPanel").gameObject.activeInHierarchy, Is.True);
            Assert.That(resume.gameObject.activeSelf, Is.False);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));

            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            var wave = shelter.FindController();
            var desk = Object.FindObjectOfType<KajDesk>();
            Assert.IsFalse(desk.Drawer.interactable);
            Assert.AreEqual(KajDesk.Fa("خطای بارگذاری"), desk.Title.text);
            Assert.That(wave.StatusText, Does.Contain("Save needs recovery."));
            Assert.That(wave.TryStartWave(), Is.False);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
    }
}
#endif
