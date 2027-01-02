#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Domain;
using Survive.Heroes;
using Survive.Persistence;
using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Tests.FirstWaveSceneIntegration
{
    public sealed class WeaponAudioSceneTests
    {
        private const string ScenePath = "Assets/Scenes/ShelterDefense.unity";
        private string _previousOverride;
        private string _directory;
        private Scene _scene;
        private FirstWaveController _wave;
        private FirstWaveCombat _combat;

        [SetUp]
        public void SetUp()
        {
            _previousOverride = FirstWaveController.SaveDirectoryOverride;
            _directory = Path.Combine(Application.temporaryCachePath, "SurviveWeaponAudio-" + Guid.NewGuid());
            FirstWaveController.SaveDirectoryOverride = _directory;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);

            FirstWaveController.SaveDirectoryOverride = _previousOverride;
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator ArashUsesSingleShotsForCustomBurstSpacing()
        {
            SavePosts("starter", null);
            yield return LoadScene(enemyHealth: 100, enemyCount: 1);
            Assert.IsTrue(_wave.TryStartWave());
            DefenderPost post = _combat.Posts.Single(p => p.SlotId == "front-1");
            // Replace only the attempt's fighter so the shared weapon asset stays unchanged.
            var profile = new WeaponProfile("custom", "rifle", 10, 3, .25f, 1.4f, 30, 1.8f,
                6.75f, 6.75f, 1f, 0f);
            typeof(DefenderPost).GetField("_fighter",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(post, new TacticalDefender("starter", profile));

            yield return WaitFor(() => post.Flash.enabled);
            StringAssert.StartsWith("arash_ak_shot_0", post.FireAudio.clip.name);
            Assert.AreNotEqual("arash_ak_shot_02_burst3", post.FireAudio.clip.name);
            yield return WaitFor(() => post.Weapon.AmmoRemaining <= 27);
        }

        [UnityTest]
        public IEnumerator ArashPlaysNativeThreeRoundBurstWithSyncedFlashPulsesThenSingleTapFinisher()
        {
            SavePosts("starter", null);
            yield return LoadScene(enemyHealth: 40, enemyCount: 1);

            DefenderPost post = _combat.Posts.Single(p => p.SlotId == "front-1");
            Assert.IsNotNull(post.FireAudio);
            Assert.IsNotNull(post.FoleyAudio);
            Assert.AreEqual(0f, post.FireAudio.spatialBlend, 0.001f);
            Assert.IsNotNull(post.FireAudio.outputAudioMixerGroup);
            Assert.AreEqual("SFX", post.FireAudio.outputAudioMixerGroup.name);
            Assert.AreEqual("Menu", post.FireAudio.outputAudioMixerGroup.audioMixer.name);

            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 120;
                Assert.IsTrue(_wave.TryStartWave());

                yield return WaitFor(() => post.Flash.enabled);
                Assert.AreEqual("arash_ak_shot_02_burst3", post.FireAudio.clip.name);
                Assert.IsTrue(post.FireAudio.isPlaying);

                // Count BrightFlash re-ignitions across the 3-round 0 / 83 / 166 ms burst.
                int brightPulses = 1;
                string previousSprite = post.Flash.sprite.name;
                float burstWindowEnd = Time.time + 0.32f;
                while (Time.time < burstWindowEnd)
                {
                    if (post.Flash.enabled && post.Flash.sprite != null)
                    {
                        string current = post.Flash.sprite.name;
                        if (current == "BrightFlash" && previousSprite != "BrightFlash")
                            brightPulses++;
                        previousSprite = current;
                    }
                    yield return null;
                }

                Assert.AreEqual(3, brightPulses, "Expected 3 BrightFlash pulses synced with arash_ak_shot_02_burst3.");
                Assert.AreEqual(1, _combat.LivingEnemyCount, "After 3x10 burst damage the 40 HP Walker should have 10 HP left.");

                // The remaining 10 HP requires only a 1-tap finisher (shot_01 or shot_03, NOT burst3).
                yield return WaitFor(() => _wave.State == WaveState.Victory);
                StringAssert.StartsWith("arash_ak_shot_0", post.FireAudio.clip.name);
                Assert.AreNotEqual("arash_ak_shot_02_burst3", post.FireAudio.clip.name);
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator RahmanUsesRowSixShotgunMuzzleFireAndPlaysSyncedPumpAtPoint38Seconds()
        {
            SavePosts(null, "defender-02");
            yield return LoadScene(enemyHealth: 25, enemyCount: 1, spawnOffset: 0f);

            DefenderPost post = _combat.Posts.Single(p => p.SlotId == "front-2");
            var rig = ((Component)post.Hero).GetComponent<RahmanRig>();
            Assert.IsNotNull(rig);
            float slideRest = rig.ForendSlide.localPosition.x;

            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 120;
                Assert.IsTrue(_wave.TryStartWave());
                yield return WaitFor(() => post.Flash.enabled);

                Assert.AreEqual("SFX", post.FireAudio.outputAudioMixerGroup.name);
                Assert.AreEqual("SFX", post.FoleyAudio.outputAudioMixerGroup.name);
                StringAssert.StartsWith("rahman_shotgun_fire_", post.FireAudio.clip.name);
                Assert.IsNull(post.FoleyAudio.clip, "Pump foley must wait until +0.38s.");

                var seenPaths = new List<string>();
                while (post.Flash.enabled)
                {
                    string path = AssetDatabase.GetAssetPath(post.Flash.sprite);
                    if (seenPaths.Count == 0 || seenPaths[seenPaths.Count - 1] != path)
                        seenPaths.Add(path);
                    yield return null;
                }

                CollectionAssert.AreEqual(new[]
                {
                    "Assets/Features/Weapons/PumpShotgun/MuzzleFire/BrightFlash.png",
                    "Assets/Features/Weapons/PumpShotgun/MuzzleFire/Ember.png",
                    "Assets/Features/Weapons/PumpShotgun/MuzzleFire/Smoke.png"
                }, seenPaths);

                Assert.AreEqual(WaveState.Victory, _wave.State);
                yield return WaitFor(() => slideRest - rig.ForendSlide.localPosition.x > 0.01f);
                Assert.IsNotNull(post.FoleyAudio.clip);
                StringAssert.StartsWith("rahman_shotgun_pump_", post.FoleyAudio.clip.name);
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator RahmanCompletesEachPumpBeforeFiringAgainAndLoadsShellsAfterShotSix()
        {
            SavePosts(null, "defender-02");
            yield return LoadScene(enemyHealth: 1000, enemyCount: 1, spawnOffset: 0f);
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_defenderAttackInterval").floatValue = .2f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var post = _combat.Posts.Single(p => p.Occupied);
            var slide = ((RahmanDefenderPresentation)post.Hero).GetComponent<RahmanRig>().ForendSlide;
            float rest = slide.localPosition.x;
            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 120;
                Assert.IsTrue(_wave.TryStartWave());
                Assert.AreEqual(6, post.Weapon.AmmoRemaining);
                Assert.AreEqual(.2f, post.Weapon.Profile.FireInterval);

                AudioClip previousPump = null;
                for (int remaining = 5; remaining >= 0; remaining--)
                {
                    yield return WaitFor(() => post.Weapon.AmmoRemaining == remaining);
                    // The coroutine observes the shot on the frame after combat's LateUpdate.
                    float firedAt = Time.time - Time.deltaTime;
                    Assert.IsTrue(post.Flash.enabled);
                    Assert.AreEqual(remaining == 0, post.Weapon.IsReloading);
                    yield return WaitFor(() => rest - slide.localPosition.x > .04f);
                    Assert.AreEqual(remaining, post.Weapon.AmmoRemaining);
                    var pump = post.FoleyAudio.clip;
                    StringAssert.StartsWith("rahman_shotgun_pump_", pump.name);
                    Assert.AreNotSame(previousPump, pump);
                    previousPump = pump;

                    yield return WaitFor(() => post.Weapon.AmmoRemaining != remaining || post.FoleyAudio.clip != pump);
                    Assert.That(slide.localPosition.x, Is.EqualTo(rest).Within(.0001f));
                    Assert.That(Time.time - firedAt, Is.InRange(.68f, .70f));
                }

                Assert.IsTrue(post.Weapon.IsReloading);
                StringAssert.StartsWith("rahman_shotgun_shell_load_", post.FoleyAudio.clip.name);
                var firstShell = post.FoleyAudio.clip;
                yield return WaitFor(() => post.FoleyAudio.clip != firstShell);
                StringAssert.StartsWith("rahman_shotgun_shell_load_", post.FoleyAudio.clip.name);
                Assert.IsTrue(post.Weapon.IsReloading);
                yield return WaitFor(() => !post.Weapon.IsReloading);
                Assert.AreEqual(5, post.Weapon.AmmoRemaining);
                Assert.IsTrue(post.Flash.enabled);
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator StairwellSwapCancelsPendingAudioAndCarriesWeaponMuzzleFireAndAudioToNewFloor()
        {
            SavePosts("starter", "defender-02");
            yield return LoadScene(enemyHealth: 300, enemyCount: 1);

            DefenderPost ground = _combat.Posts.Single(p => p.SlotId == "front-1");
            DefenderPost upstairs = _combat.Posts.Single(p => p.SlotId == "front-2");

            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => ground.Flash.enabled && upstairs.Flash.enabled);
            Assert.AreEqual("arash_ak_shot_02_burst3", ground.FireAudio.clip.name);
            StringAssert.StartsWith("rahman_shotgun_fire_", upstairs.FireAudio.clip.name);

            // Swap immediately before Arash's +83ms Round 2 and before Rahman's +380ms pump foley.
            Assert.IsTrue(_combat.TryMove(0, 1));
            Assert.IsFalse(ground.FireAudio.isPlaying, "Entering stairwell mid-burst must stop unfired burst rounds.");

            yield return new WaitForSeconds(0.45f);
            Assert.IsNull(upstairs.FoleyAudio.clip, "Entering stairwell before +0.38s must cancel scheduled pump foley.");

            // Wait for both defenders to exit the stairwell on swapped floors (Rahman on front-1, Arash on front-2).
            yield return WaitFor(() => !ground.InTransit && !upstairs.InTransit);
            Assert.AreEqual("defender-02", ground.DefenderId);
            Assert.AreEqual("starter", upstairs.DefenderId);

            yield return WaitFor(() => ground.Flash.enabled);
            StringAssert.StartsWith("Assets/Features/Weapons/PumpShotgun/MuzzleFire/",
                AssetDatabase.GetAssetPath(ground.Flash.sprite));
            StringAssert.StartsWith("rahman_shotgun_fire_", ground.FireAudio.clip.name);

            yield return WaitFor(() => upstairs.Flash.enabled);
            StringAssert.StartsWith("Assets/Features/Weapons/StarterRifle/MuzzleFire/",
                AssetDatabase.GetAssetPath(upstairs.Flash.sprite));
            Assert.AreEqual("arash_ak_shot_02_burst3", upstairs.FireAudio.clip.name);
        }

        private void SavePosts(string ground, string upstairs)
        {
            var slots = new[]
            {
                new SlotSnapshot("front-1", true, "command", "mina", ground),
                new SlotSnapshot("front-2", upstairs != null, defender: upstairs),
                new SlotSnapshot("front-3", false),
                new SlotSnapshot("front-4", false)
            };
            new ProgressStore(_directory).Save(new ProgressSnapshot(0, 2, "kaj-relief-base", slots,
                new[] { "mina", "starter", "defender-02" }, new[] { "command", "workshop", "armory" },
                Array.Empty<string>(), Array.Empty<string>()));
        }

        private IEnumerator LoadScene(int enemyHealth, int enemyCount, float spawnOffset = 1.4f)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            var roots = _scene.GetRootGameObjects();
            _combat = roots.SelectMany(r => r.GetComponentsInChildren<FirstWaveCombat>()).Single();
            _wave = roots.SelectMany(r => r.GetComponentsInChildren<FirstWaveController>()).Single();

            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_spawnX").floatValue = _combat.AttackSlots[0].position.x + spawnOffset;
            settings.FindProperty("_enemyHealth").intValue = enemyHealth;
            settings.FindProperty("_enemyCount").intValue = enemyCount;
            settings.FindProperty("_waveTwoEnemyCount").intValue = enemyCount;
            settings.FindProperty("_spawnInterval").floatValue = 30f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!ready())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Weapon audio test timed out.");
                yield return null;
            }
        }
    }
}
#endif
