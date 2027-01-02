#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Survive.Enemies;
using Survive.Persistence;
using Survive.Waves;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    public sealed class WaveAnnouncementTests
    {
        private IsolatedShelterSave _save;
        private WaveCampaign _campaign;
        private WaveDefinition _wave;

        [UnityTearDown]
        public IEnumerator Close()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Object.Destroy(_campaign);
            Object.Destroy(_wave);
            _save.Dispose();
        }

        [UnityTest]
        public IEnumerator AnnouncesEachWaveWithinTheNightAndRestartsAfterDefeat()
        {
            _save = new IsolatedShelterSave();
            _save.Store.Save(new ProgressSnapshot(0, 2, System.Array.Empty<string>()));
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            var desk = Object.FindObjectOfType<KajDesk>();
            var game = desk.Game;
            Assert.AreEqual(2, game.CurrentNight);
            ConfigureNight(game);
            var banner = desk.Battle.transform.Find("Wave announcement").GetComponent<CanvasGroup>();
            Assert.IsFalse(banner.gameObject.activeInHierarchy);

            desk.Launch.Button.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.35f);
            AssertVisible(banner, "موج 1 در راه است");
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(WaveState.Active, game.State);
            Assert.AreEqual(1, game.WaveInNight);
            Assert.AreEqual(0, game.BreakSeconds);
            Assert.IsFalse(banner.gameObject.activeInHierarchy);

            float deadline = Time.realtimeSinceStartup + 10f;
            while (game.WaveInNight != 2)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Second wave did not launch automatically.");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.35f);
            AssertVisible(banner, "موج 2 در راه است");

            game.Combat.Barricade.TakeDamage(int.MaxValue);
            yield return null;
            yield return null;
            Assert.AreEqual(WaveState.Defeat, game.State);
            Assert.IsFalse(banner.gameObject.activeInHierarchy);
            desk.Launch.Button.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.35f);
            AssertVisible(banner, "موج 1 در راه است");
        }

        private static void AssertVisible(CanvasGroup banner, string message)
        {
            Assert.IsTrue(banner.gameObject.activeInHierarchy);
            Assert.Greater(banner.alpha, .9f);
            Assert.IsFalse(banner.blocksRaycasts);
            var label = banner.GetComponentInChildren<TMP_Text>();
            Assert.AreEqual(KajDesk.Fa(message), label.text);
            Assert.Greater(label.textInfo.meshInfo[0].vertexCount, 0);
            Assert.IsFalse(label.canvasRenderer.cull);
            Assert.IsFalse(label.raycastTarget);
        }

        private void ConfigureNight(FirstWaveController game)
        {
            // Delay the only target so the banner must expire before combat can end.
            var group = new SpawnGroup();
            SetField(group, "_enemy", AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                "Assets/Features/Enemies/Walker/Walker.asset"));
            SetField(group, "_healthOverride", 1);
            SetField(group, "_start", 3.5f);
            _wave = ScriptableObject.CreateInstance<WaveDefinition>();
            SetField(_wave, "_groups", new[] { group });
            _campaign = ScriptableObject.CreateInstance<WaveCampaign>();
            SetField(_campaign, "_waves", new[] { _wave, _wave, _wave });
            SetField(_campaign, "_nightWaveCounts", new[] { 1, 2 });
            SetField(game.Combat, "_campaign", _campaign);
            SetField(game.Combat, "_spawnX", 4f);
            SetField(game, "_waveBreakSeconds", .75f);
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
#endif
