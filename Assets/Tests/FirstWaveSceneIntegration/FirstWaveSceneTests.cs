#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Survive.Waves;
using Survive.Persistence;
using Survive.Shelter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ZombieMovement = Survive.Enemies.ZombieMovement;

namespace Survive.Tests.FirstWaveSceneIntegration
{
    public sealed class FirstWaveSceneTests
    {
        private const string ScenePath = "Assets/Scenes/ShelterDefense.unity";
        private const float TimeoutSeconds = 20f;
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private Scene _previousScene;
        private Scene _scene;
        private FirstWaveController _wave;
        private FirstWaveCombat _combat;
        private string _previousSaveDirectory;
        private string _saveDirectory;

        [UnitySetUp]
        public IEnumerator LoadShelter()
        {
            _previousScene = SceneManager.GetActiveScene();
            _previousSaveDirectory = FirstWaveController.SaveDirectoryOverride;
            _saveDirectory = Path.Combine(Application.temporaryCachePath, "SurviveSceneTests-" + Guid.NewGuid());
            Directory.CreateDirectory(_saveDirectory);
            FirstWaveController.SaveDirectoryOverride = _saveDirectory;
            yield return LoadScene();
        }

        private IEnumerator LoadScene()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            Assert.That(_scene.isLoaded, Is.True);
            Assert.That(SceneManager.SetActiveScene(_scene), Is.True);
            _wave = FindComponent<FirstWaveController>();
            // These combat checks measure time from the first playable frame.
            WriteField(_wave, "_waveWarningSeconds", 0f);
            _combat = FindComponent<FirstWaveCombat>();
        }

        [UnityTearDown]
        public IEnumerator UnloadShelter()
        {
            yield return UnloadScene();
            FirstWaveController.SaveDirectoryOverride = _previousSaveDirectory;
            if (_saveDirectory != null && Directory.Exists(_saveDirectory))
            {
                Directory.Delete(_saveDirectory, true);
            }
        }

        private IEnumerator UnloadScene()
        {
            if (_previousScene.isLoaded)
            {
                SceneManager.SetActiveScene(_previousScene);
            }

            if (_scene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
        }

        [UnityTest]
        public IEnumerator WeaponEffectFinishesEnemyDuringGunCooldown()
        {
            var hero = ReadField<ShelterDefinition>(_combat, "_shelterDefinition").FindHero("starter");
            var original = hero.DefaultWeapon;
            var gun = UnityEngine.Object.Instantiate(original);
            try
            {
                WriteField(gun, "_burstCount", 1);
                WriteField(gun, "_fireInterval", 30f);
                WriteField(gun, "_damagePerShot", 2);
                WriteField(gun, "_damagePerSecond", 3);
                WriteField(gun, "_durationSeconds", 2);
                WriteField(hero, "_defaultWeapon", gun);
                WriteField(_combat, "_enemyCount", 1);
                WriteField(_combat, "_spawnX", 1.6f);
                WriteField(_combat, "_enemyHealth", 8);
                Assert.IsTrue(_wave.TryStartWave());
            }
            finally
            {
                WriteField(hero, "_defaultWeapon", original);
                UnityEngine.Object.Destroy(gun);
            }

            yield return WaitFor(() => Enemies.Count == 1 && Health(Enemies[0]) == 6, "Expected direct damage.");
            yield return WaitFor(() => Enemies.Count == 1 && Health(Enemies[0]) == 3, "Expected the first damage tick.");
            yield return WaitFor(() => Enemies.Count == 0, "The second tick should kill the enemy.");
        }

        [UnityTest]
        public IEnumerator MixedGroupsFreezeHealthSpeedAndCountAtStart()
        {
            var authored = _combat.Campaign;
            Assert.That(authored.ValidationError(), Is.Null);
            Assert.That(authored.ForWave(int.MaxValue), Is.SameAs(authored.Waves.Last()));
            var campaign = ScriptableObject.CreateInstance<WaveCampaign>();
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            var walker = authored.ForWave(1).Groups[0].Enemy;
            var variant = UnityEngine.Object.Instantiate(walker);
            bool passThrough = GameplaySettings.ZombiePassThrough;
            try
            {
                GameplaySettings.ZombiePassThrough = true;
                WriteField(variant, "_id", "runner");
                var runner = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Features/Enemies/Runner/Frames/Runner.png");
                Assert.IsNotNull(runner);
                WriteField(variant, "_model", runner);
                WriteField(variant, "_health", 7);
                WriteField(variant, "_moveSpeed", 4f);
                var pair = new SpawnGroup();
                WriteField(pair, "_enemy", variant);
                WriteField(pair, "_count", 2);
                WriteField(pair, "_interval", 0f);
                var single = new SpawnGroup();
                WriteField(single, "_enemy", walker);
                var tougher = new SpawnGroup();
                WriteField(tougher, "_enemy", variant);
                WriteField(tougher, "_healthOverride", 60);
                WriteField(tougher, "_speedOverride", 1.5f);
                WriteField(wave, "_groups", new[] { tougher, single, pair });
                WriteField(campaign, "_waves", new[] { wave });
                WriteField(_combat, "_campaign", campaign);
                WriteField(_combat, "_defenderEnabled", false);
                Assert.That(_wave.TryStartWave(), Is.True);
                WriteField(variant, "_health", 99);
                WriteField(variant, "_model", null);
                WriteField(variant, "_moveSpeed", 1f);
                WriteField(pair, "_count", 1);
                WriteField(tougher, "_healthOverride", 0);
                WriteField(tougher, "_speedOverride", 0f);
                yield return WaitFor(() => Enemies.Count > 0, "Spawn the opening groups.");
                Assert.That(_combat.SpawningFinished, Is.True);
                Assert.That(Enemies.Count, Is.EqualTo(4));
                Assert.Throws<InvalidOperationException>(() => _combat.ContinueWave(1));
                Assert.That(Health(Enemies[0]), Is.EqualTo(60));
                Assert.That(Movement(Enemies[0]).MoveSpeed, Is.EqualTo(1.5f));
                Assert.That(Health(Enemies[1]), Is.EqualTo(walker.Health));
                Assert.That(Movement(Enemies[1]).MoveSpeed, Is.EqualTo(walker.MoveSpeed));
                Assert.That(Health(Enemies[2]), Is.EqualTo(7));
                Assert.That(Movement(Enemies[3]).MoveSpeed, Is.EqualTo(4f));
                Sprite Model(int index) => Movement(Enemies[index]).GetComponent<Survive.Enemies.WalkerPresentation>().Visual.sprite;
                Assert.AreSame(runner, Model(0));
                Assert.AreNotSame(runner, Model(1));
                Assert.AreSame(runner, Model(2));

                // The fourth spawn shares the first one's anchor and can strike ahead of it.
                yield return WaitFor(() => Movement(Enemies[3]).HasArrived, "The runner should pass the slow enemy.");
                yield return null;
                Assert.AreSame(runner, Model(3));
                Assert.IsFalse(Movement(Enemies[0]).HasArrived);
                Assert.That(Vector2.Distance(Movement(Enemies[3]).transform.position,
                    _combat.AttackSlots[0].position), Is.LessThan(.001f));
                Assert.Less(BarricadeHealth, Barricade.MaxHealth);
            }
            finally
            {
                GameplaySettings.ZombiePassThrough = passThrough;
                WriteField(_combat, "_campaign", authored);
                UnityEngine.Object.Destroy(campaign);
                UnityEngine.Object.Destroy(wave);
                UnityEngine.Object.Destroy(variant);
            }
        }

        [Test]
        public void ContinuingRequiresAnActiveNightWithAllSpawnsCleared()
        {
            Assert.Throws<InvalidOperationException>(() => _combat.ContinueWave(1));
            WriteField(_combat, "_defenderEnabled", false);
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(_combat.SpawningFinished, Is.False);
            Assert.Throws<InvalidOperationException>(() => _combat.ContinueWave(1));
        }

        [Test]
        public void SpawnGroupRejectsNegativeOrNonfiniteOverrides()
        {
            var group = new SpawnGroup();
            WriteField(group, "_enemy", _combat.Campaign.ForWave(1).Groups[0].Enemy);
            Assert.That(group.ValidationError(), Is.Null);
            WriteField(group, "_healthOverride", -1);
            Assert.That(group.ValidationError(), Does.Contain("Health"));
            WriteField(group, "_healthOverride", 0);
            foreach (float speed in new[] { -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                WriteField(group, "_speedOverride", speed);
                Assert.That(group.ValidationError(), Does.Contain("Speed"));
            }
        }

        private void PrepareFastKill(int count)
        {
            WriteField(_combat, "_enemyCount", count);
            WriteField(_combat, "_spawnX", 1.6f);
            WriteField(_combat, "_enemyHealth", 1);
            WriteField(_combat, "_spawnInterval", 30f);
            Assert.IsTrue(_wave.TryStartWave());
        }

        private void AssertPersisted(int coins, int wave)
        {
            var store = new ProgressStore(_saveDirectory);
            Assert.AreEqual(ProgressLoadStatus.Loaded, store.Load(out var snapshot));
            Assert.AreEqual(coins, snapshot.WalletBalance);
            Assert.AreEqual(wave, snapshot.CurrentWave);
        }

        [UnityTest]
        public IEnumerator UvLightUsesCampaignSettingsForOneActivation()
        {
            var original = _combat.Campaign;
            var campaign = UnityEngine.Object.Instantiate(original);
            try
            {
                WriteField(campaign, "_uvPowerCost", 7);
                WriteField(campaign, "_uvDuration", .5f);
                WriteField(campaign, "_uvDamagePerSecond", 12);
                WriteField(campaign, "_uvSlowPercent", 75f);
                WriteField(campaign, "_uvRadius", 1.25f);
                WriteField(campaign, "_uvCooldown", 2.5f);
                WriteField(_combat, "_campaign", campaign);
                WriteField(_combat, "_defenderEnabled", false);
                WriteField(_combat, "_enemyCount", 2);
                WriteField(_combat, "_spawnInterval", 0f);
                WriteField(_combat, "_enemyHealth", 20);
                Assert.IsTrue(_wave.TryStartWave());
                yield return WaitFor(() => Enemies.Count == 2, "Opening zombies did not spawn.");
                var target = Enemies[0];
                var outside = Enemies[1];
                float x = Movement(target).transform.position.x;
                // Hold the second walker outside the configured radius but inside the old 2.2-unit radius.
                Movement(outside).enabled = false;
                Movement(outside).transform.position = Movement(target).transform.position + Vector3.right * 1.5f;
                int power = _wave.CurrentPower;
                Assert.AreEqual(7, _wave.SpotlightCost);
                Assert.AreEqual(1.25f, _wave.SpotlightRadius);
                Assert.AreEqual(2.5f, _wave.SpotlightCooldown);
                Assert.IsTrue(_wave.TrySpotlight(x));
                Assert.AreEqual(_wave.SpotlightRadius, _wave.Abilities.Radius);
                Assert.AreEqual(_wave.SpotlightCooldown, _wave.SpotlightRemaining);
                Assert.IsFalse(_wave.TrySpotlight(x));
                Assert.AreEqual(power - 7, _wave.CurrentPower);
                Assert.AreEqual(.5f, _wave.Abilities.ActiveRemaining);
                Assert.AreEqual(.25f, _wave.Abilities.SpeedMultiplier(x));
                Assert.AreEqual(1f, _wave.Abilities.SpeedMultiplier(x + 1.5f));
                yield return WaitFor(() => _wave.Abilities.ActiveRemaining == 0, "UV did not expire.");
                Assert.AreEqual(1f, _wave.Abilities.SpeedMultiplier(x));
                Assert.AreEqual(14, Health(target));
                Assert.AreEqual(20, Health(outside));
                Assert.IsFalse(_wave.CanSpotlight);
                yield return WaitFor(() => _wave.CanSpotlight, "UV did not recharge.");
                Assert.IsTrue(_wave.TrySpotlight(x));
            }
            finally
            {
                WriteField(_combat, "_campaign", original);
                UnityEngine.Object.Destroy(campaign);
            }
        }

        [UnityTest]
        public IEnumerator NightContinuesAfterBreakWithoutResettingDamageOrOpeningManagement()
        {
            var original = _combat.Campaign;
            var night = UnityEngine.Object.Instantiate(original);
            try
            {
                WriteField(night, "_waves", new[] { original.ForWave(1), original.ForWave(2) });
                WriteField(night, "_nightWaveCounts", new[] { 2 });
                WriteField(_combat, "_campaign", night);
                WriteField(_combat, "_waveTwoEnemyCount", 1);
                WriteField(_wave, "_waveBreakSeconds", 0.75f);
                WriteField(night, "_uvPowerCost", 10);
                PrepareFastKill(1);
                Barricade.TakeDamage(7);
                yield return WaitFor(() => _wave.BreakSeconds > 0, "No intermission after the first group.");
                Assert.AreEqual(WaveState.Active, State);
                Assert.AreEqual(1, _wave.CurrentNight);
                Assert.AreEqual(20, Balance);
                Assert.IsFalse(_wave.CanStartWave);
                Assert.IsFalse(_wave.TryClearSlot("front-2"));
                Assert.IsTrue(_wave.TrySpotlight(2f));
                yield return WaitFor(() => _wave.WaveInNight == 2, "Second wave did not launch automatically.");
                Assert.AreEqual(0, _wave.BreakSeconds);
                Assert.Greater(_wave.SpotlightRemaining, 0);
                Assert.AreEqual(Barricade.MaxHealth - 7, Barricade.CurrentHealth);
                yield return WaitFor(() => State == WaveState.Victory, "Night did not finish.");
                AssertPersisted(65, 2);
            }
            finally
            {
                WriteField(_combat, "_campaign", original);
                UnityEngine.Object.Destroy(night);
            }
        }

        [UnityTest]
        public IEnumerator VictoryAndDefeat_FlushPermanentRewards()
        {
            PrepareFastKill(2);
            yield return WaitFor(() => Balance == 20, "Expected immediate kill credit.");
            Assert.IsFalse(File.Exists(Path.Combine(_saveDirectory, ProgressStore.FileName)));
            Barricade.TakeDamage(Barricade.MaxHealth);
            yield return WaitFor(() => State == WaveState.Defeat, "Expected defeat.");
            AssertPersisted(20, 1);
            PrepareFastKill(1);
            yield return WaitFor(() => State == WaveState.Victory, "Expected victory.");
            AssertPersisted(65, 2);
        }

        [UnityTest]
        public IEnumerator Pause_FlushesPendingProgress()
        {
            PrepareFastKill(2);
            yield return WaitFor(() => Balance == 20, "Expected immediate kill credit.");
            _wave.SendMessage("OnApplicationPause", false);
            _wave.SendMessage("OnApplicationFocus", true);
            Assert.IsFalse(File.Exists(Path.Combine(_saveDirectory, ProgressStore.FileName)));
            _wave.SendMessage("OnApplicationPause", true);
            AssertPersisted(20, 1);
        }

        [UnityTest]
        public IEnumerator FocusLossAndQuitFlushOnlyDirtyRewards()
        {
            PrepareFastKill(2);
            yield return WaitFor(() => Balance == 20, "Expected immediate kill credit.");
            _wave.SendMessage("OnApplicationFocus", false);
            AssertPersisted(20, 1);
            _wave.SendMessage("CreditKill", 20);
            _wave.SendMessage("OnApplicationQuit");
            AssertPersisted(40, 1);
        }

        [UnityTest]
        public IEnumerator CheckpointUsesUnscaledTimeWhileCombatIsPaused()
        {
            PrepareFastKill(2);
            yield return WaitFor(() => Balance == 20, "Expected immediate kill credit.");
            Assert.IsFalse(File.Exists(Path.Combine(_saveDirectory, ProgressStore.FileName)));
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(3.2f);
                AssertPersisted(20, 1);
                Assert.AreEqual(WaveState.Active, State);
            }
            finally
            {
                Time.timeScale = scale;
            }
        }

        [UnityTest]
        public IEnumerator RoomTap_UsesLocalBoundsAndCannotClearALockedRoom()
        {
            var camera = ReadField<Camera>(_wave, "_camera");
            var room = _wave.Shell.Rooms[1];
            var origin = room.transform;
            var area = room.LocalBounds;
            Vector3 position = origin.localPosition;
            Quaternion rotation = origin.localRotation;
            Vector3 scale = origin.localScale;
            try
            {
                origin.localPosition += new Vector3(1f, 0.5f, 0f);
                origin.localRotation *= Quaternion.Euler(0f, 0f, 20f);
                origin.localScale = Vector3.Scale(scale, new Vector3(0.75f, 1.25f, 1f));
                Vector2 inside = camera.WorldToScreenPoint(origin.TransformPoint(area.center));
                Vector2 outside = camera.WorldToScreenPoint(origin.TransformPoint(area.center + Vector2.up * area.height));
                Assert.IsTrue(_wave.IsRoomTap(inside));
                Assert.IsFalse(_wave.IsRoomTap(outside));
                Assert.IsFalse(_wave.TryClearRoomAt(inside));
                Assert.IsFalse(_wave.IsRoomCleared);
            }
            finally
            {
                origin.localPosition = position;
                origin.localRotation = rotation;
                origin.localScale = scale;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Victory_CreditsKillsAndOneClearBonus_AndRestoresRoomAndNextWave()
        {
            int killCount = 0;
            var killErrors = new List<string>();
            ObserveKills(coins =>
            {
                killCount++;
                if (coins != 20 || Balance != killCount * 20 || State != WaveState.Active
                    || !_wave.StatusText.Contains($"Coins {Balance}"))
                {
                    killErrors.Add($"Kill {killCount} awarded {coins}; balance {Balance}; wave {State}.");
                }
            });

            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(Enemies.Count, Is.Zero);
            Assert.That(_wave.TrySpendForAbility(1, true), Is.False);
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(_wave.TryStartWave(), Is.False);
            bool damagedBeforeArrival = false;
            bool arrivedBeforeFirstReward = false;
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (State == WaveState.Ready || State == WaveState.Active)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Timed out waiting for the default wave.");
                Assert.That(Balance, Is.EqualTo(killCount * 20), "Only a kill should add coins.");
                Assert.That(_wave.TryClearRoom(), Is.False, "Floor 2 must stay locked during the wave.");
                foreach (object enemy in Enemies)
                {
                    bool arrived = Movement(enemy).HasArrived;
                    damagedBeforeArrival |= Health(enemy) < 40 && !arrived;
                    arrivedBeforeFirstReward |= arrived && killCount == 0;
                }

                yield return null;
            }

            Assert.That(State, Is.EqualTo(WaveState.Victory));
            Assert.That(damagedBeforeArrival, Is.True, "An approaching zombie should lose health before reaching the barricade.");
            Assert.That(arrivedBeforeFirstReward, Is.True, "The default run should exercise arrival without a payout.");
            Assert.That(killErrors, Is.Empty);
            Assert.That(killCount, Is.EqualTo(5));
            int victoryBalance = 100 + ReadField<int>(_wave, "_waveClearBonus");
            Assert.That(Balance, Is.EqualTo(victoryBalance));
            Assert.That(CurrentWave, Is.EqualTo(2));

            var camera = ReadField<Camera>(_wave, "_camera");
            Rect area = _wave.RoomBounds(1);
            Vector2 tap = camera.WorldToScreenPoint(area.center);
            Vector2 outside = camera.WorldToScreenPoint(area.center + Vector2.up * area.height);
            Assert.That(_wave.TryClearRoomAt(outside), Is.False);
            Assert.That(Balance, Is.EqualTo(victoryBalance));
            Assert.That(_wave.IsRoomCleared, Is.False);

            var hud = ReadField<object>(_wave, "_hud");
            Rect hudArea = ReadField<Rect>(hud, "_hudArea");
            try
            {
                var guiTap = new Vector2(tap.x, Screen.height - tap.y);
                WriteField(hud, "_hudArea", new Rect(guiTap - Vector2.one, Vector2.one * 2f));
                Assert.That(_wave.TryClearRoomAt(tap), Is.False, "A HUD tap must not clear the room behind it.");
                Assert.That(Balance, Is.EqualTo(victoryBalance));
            }
            finally
            {
                WriteField(hud, "_hudArea", hudArea);
            }

            int remainingBalance = victoryBalance - ReadField<int>(_wave, "_roomClearCost");
            Assert.That(_wave.TryClearRoomAt(tap), Is.True);
            Assert.That(Balance, Is.EqualTo(remainingBalance));
            Assert.That(_wave.TryClearRoomAt(tap), Is.False);
            AssertRoomCleared();

            yield return null;
            Assert.That(killCount, Is.EqualTo(5), "Resolution and cleanup must not raise another kill.");
            Assert.That(Balance, Is.EqualTo(remainingBalance));
            yield return StartAndCountAllSpawns(6);

            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(CurrentWave, Is.EqualTo(2));
            Assert.That(Balance, Is.EqualTo(remainingBalance));
            Assert.That(Enemies.Count, Is.Zero);
            AssertRoomCleared();
            yield return StartAndCountAllSpawns(6);
        }

        [UnityTest]
        public IEnumerator Defeat_KeepsPriorKillCoins_AndRetryRestoresCombat()
        {
            int killCount = 0;
            ObserveKills(_ =>
            {
                killCount++;
                WriteField(_combat, "_defenderEnabled", false);
            });

            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => State == WaveState.Defeat, "The barricade should fall after the defender stops.");
            Assert.That(killCount, Is.EqualTo(1));
            Assert.That(Balance, Is.EqualTo(20));
            Assert.That(_combat.Barricade.CurrentHealth, Is.Zero);
            Assert.That(_wave.TryClearRoom(), Is.False);
            yield return null;
            Assert.That(Balance, Is.EqualTo(20), "Survivor arrival and defeat must add no coins.");
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(Enemies.Count, Is.Zero);
            Assert.That(_wave.TryStartWave(), Is.True);
            var barricade = _combat.Barricade;
            Assert.That(barricade.CurrentHealth, Is.EqualTo(barricade.MaxHealth));
            Assert.That(_wave.TrySpendForAbility(5, false), Is.False);
            Assert.That(_wave.TrySpendForAbility(26, true), Is.False);
            Assert.That(Power, Is.EqualTo(25));
            Assert.That(Balance, Is.EqualTo(20));
            Assert.That(_wave.TrySpendForAbility(5, true), Is.True);
            Assert.That(Power, Is.EqualTo(20));
            Assert.That(Balance, Is.EqualTo(20));

            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(Balance, Is.EqualTo(20));
            Assert.That(_wave.TryClearRoom(), Is.False);
        }

        [UnityTest]
        public IEnumerator Floor2Defender_SeparateActionsRestoreThePostAndBothDefendersFireInWaveTwo()
        {
            Assert.That(_wave.TryHireFloor2Defender(), Is.False);
            Assert.That(_combat.Posts[1].Hero, Is.Null);
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => State == WaveState.Victory, "Default Wave 1 did not clear.");
            Assert.That(Balance, Is.EqualTo(125));
            Assert.That(_wave.TryClearRoom(), Is.True);
            Assert.That(Balance, Is.EqualTo(65));
            Assert.That(_wave.TryAssignFloor2Defender(), Is.False);

            yield return UnloadScene();
            File.WriteAllText(Path.Combine(_saveDirectory, "progress.json"),
                "{\"_version\":1,\"_walletBalance\":65,\"_currentWave\":2,\"_clearedRoomIds\":[\"floor-2\"]}");
            yield return LoadScene();
            AssertRoomCleared();
            Assert.That(_wave.HasHiredFloor2Defender, Is.False);
            Assert.That(_wave.IsFloor2DefenderAssigned, Is.False);
            Assert.That(_combat.Posts[1].Hero, Is.Null);

            Assert.That(_wave.TryHireFloor2Defender(), Is.True);
            Assert.That(_wave.TryHireFloor2Defender(), Is.False);
            Assert.That(Balance, Is.EqualTo(15));
            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(_wave.HasHiredFloor2Defender, Is.True);
            Assert.That(_combat.Posts[1].Hero, Is.Null);
            Assert.That(_wave.TryAssignFloor2Defender(), Is.True);
            Assert.That(_wave.TryAssignFloor2Defender(), Is.False);
            Assert.That(Balance, Is.EqualTo(15));
            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(_wave.HasHiredFloor2Defender, Is.True);
            Assert.That(_wave.IsFloor2DefenderAssigned, Is.True);
            Assert.That(Floor2Presentation.gameObject.activeInHierarchy, Is.True);
            var groundPresentation = _combat.Posts[0].Hero;
            Assert.That(groundPresentation.GetType().Name, Is.EqualTo("ArashDefenderPresentation"));
            AssertMountedHands(Floor2Presentation);
            AssertStanceFitsLedge(Floor2Presentation, -2.4f);
            Assert.That(Balance, Is.EqualTo(15));
            Assert.That(CurrentWave, Is.EqualTo(2));

            var killRewards = new List<int>();
            ObserveKills(killRewards.Add);
            Transform upstairsAim = Floor2Presentation.AimPivot;
            var upstairsFlash = _combat.Posts[1].Flash;
            float restSocketX = upstairsAim.localPosition.x;
            var groundFlash = _combat.Posts[0].Flash;
            bool groundShot = false;
            bool upstairsShot = false;
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() =>
            {
                if (groundFlash.enabled && !groundShot)
                {
                    Assert.That(Vector3.Distance(groundFlash.transform.position, groundPresentation.Muzzle.position),
                        Is.LessThan(0.001f), "Live Arash shot should originate at the IK rifle muzzle.");
                    Assert.That(Quaternion.Angle(groundFlash.transform.rotation, groundPresentation.Muzzle.rotation),
                        Is.LessThan(0.1f));
                    groundShot = true;
                }
                if (upstairsFlash.enabled && upstairsAim.localPosition.x < restSocketX && Enemies.Count > 0
                    && upstairsAim.right.y < 0f)
                {
                    // This is the exterior edge of the opening in the approved shelter art.
                    const float openingX = -2.4f;
                    float openingY = upstairsAim.position.y
                        + (openingX - upstairsAim.position.x) * upstairsAim.right.y / upstairsAim.right.x;
                    Assert.That(openingY - Floor2Presentation.transform.position.y, Is.InRange(0.44f, 1.4f), "Shotgun must clear railing.");
                    if (!upstairsShot)
                    {
                        AssertMountedHands(Floor2Presentation);
                    }
                    upstairsShot = true;
                }
                return State != WaveState.Active;
            }, "Wave 2 did not finish.");

            Assert.That(groundShot && upstairsShot, Is.True, "Both defenders should fire during Wave 2.");
            Assert.That(State, Is.EqualTo(WaveState.Victory));
            Assert.That(killRewards, Is.EqualTo(Enumerable.Repeat(20, 6)));
            Assert.That(Balance, Is.EqualTo(160));
            Assert.That(CurrentWave, Is.EqualTo(3));
        }

        private Heroes.RahmanDefenderPresentation Floor2Presentation =>
            (Heroes.RahmanDefenderPresentation)_combat.Posts[1].Hero;

        private static void AssertStanceFitsLedge(Component defender, float ledgeX)
        {
            var rig = defender.GetComponent<Heroes.RahmanRig>();
            foreach (Transform boot in new[] { rig.NearLeg.End, rig.FarLeg.End })
            {
                Bounds bounds = boot.GetComponent<SpriteRenderer>().bounds;
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(ledgeX), boot.name);
                Assert.That(bounds.min.y, Is.EqualTo(defender.transform.position.y).Within(.025f), boot.name);
            }
        }

        private static void AssertMountedHands(Heroes.RahmanDefenderPresentation defender)
        {
            var rig = defender.GetComponent<Heroes.RahmanRig>();
            Assert.That(rig.Shotgun, Is.SameAs(defender.AimPivot));
            Assert.That(rig.SupportSocket.parent, Is.SameAs(rig.ForendSlide));
            Assert.That(Vector3.Distance(rig.NearArm.Upper.position, rig.Shotgun.position), Is.LessThan(.13f));
            Assert.That(Vector3.Distance(rig.NearArm.End.position, rig.TriggerSocket.position), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(rig.FarArm.End.position, rig.SupportSocket.position), Is.LessThan(.001f));
        }

        [UnityTest]
        public IEnumerator BarricadeChain_ContinuesFromLegacyWireAndRestoresLastTier()
        {
            yield return UnloadScene();
            new ProgressStore(_saveDirectory).Save(new ProgressSnapshot(1000, 2, Array.Empty<string>(), hasBarbedWire: true));
            yield return LoadScene();
            Assert.That(_wave.BarricadeLevel, Is.EqualTo(2));
            int wireHealth = _wave.MaxHealth;
            var gate = ReadField<Shelter.BarricadePresentation>(_wave, "_barricadeVisual");
            for (int level = 3; level <= 5; level++)
            {
                int before = Balance;
                var next = _wave.NextBarricadeTier;
                Assert.That(_wave.TryUpgradeBarricade(), Is.True);
                Assert.That(Balance, Is.EqualTo(before - next.Cost));
                Assert.That(_wave.BarricadeLevel, Is.EqualTo(level));
                Assert.That(_wave.MaxHealth, Is.EqualTo(wireHealth + (level - 2) * 25));
                Assert.That(gate.Visual.sprite.name, Is.EqualTo($"barricade_ch1_tier{level:00}"));
            }

            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(_wave.BarricadeLevel, Is.EqualTo(5));
            Assert.That(_wave.CurrentHealth, Is.EqualTo(wireHealth + 75));
            Assert.That(_wave.NextBarricadeTier, Is.Null);
            Assert.That(_wave.CanUpgradeBarricade, Is.False);
            Assert.That(_wave.TryUpgradeBarricade(), Is.False);
            Assert.That(Balance, Is.EqualTo(400));
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(_wave.MaxHealth, Is.EqualTo(wireHealth + 75));
        }

        [UnityTest]
        public IEnumerator BarbedWire_FromLegacySave_ChargesOnceAndRestoresUpgradeBeforePlay()
        {
            AssertBarricadeAppearance(upgraded: false);
            Assert.That(_wave.TryUpgradeBarricade(), Is.False, "A fresh wallet cannot afford the upgrade.");
            Assert.That(Balance, Is.Zero);

            yield return UnloadScene();
            File.WriteAllText(Path.Combine(_saveDirectory, "progress.json"),
                "{\"_version\":1,\"_walletBalance\":205,\"_currentWave\":1,\"_clearedRoomIds\":[]}");
            yield return LoadScene();
            Assert.That(HasBarbedWire, Is.False);
            AssertBarricadeAppearance(upgraded: false);
            int baseHealth = Barricade.MaxHealth;
            Assert.That(BarricadeHealth, Is.EqualTo(baseHealth));

            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(_wave.TryUpgradeBarricade(), Is.False);
            Assert.That(Balance, Is.EqualTo(205));
            AssertBarricadeAppearance(upgraded: false);

            Barricade.TakeDamage(int.MaxValue);
            yield return WaitFor(() => State == WaveState.Defeat, "The destroyed barricade should end the attempt.");
            Assert.That(_wave.TryUpgradeBarricade(), Is.True);
            Assert.That(HasBarbedWire, Is.True);
            AssertBarricadeAppearance(upgraded: true);
            Assert.That(Barricade.MaxHealth, Is.EqualTo(baseHealth + 25));
            Assert.That(BarricadeHealth, Is.Zero, "A purchase after defeat should leave health at zero until retry.");
            Assert.That(_wave.TryUpgradeBarricade(), Is.False, "The remaining coins cannot pay for level 3.");
            Assert.That(Balance, Is.EqualTo(105));
            Assert.That(_wave.StatusText, Does.Contain("Barricade level 2"));
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(BarricadeHealth, Is.EqualTo(baseHealth + 25));

            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(Balance, Is.EqualTo(105));
            Assert.That(HasBarbedWire, Is.True);
            AssertBarricadeAppearance(upgraded: true);
            Assert.That(BarricadeHealth, Is.EqualTo(baseHealth + 25));
            Assert.That(_wave.TryUpgradeBarricade(), Is.False);

            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => Enemies.Count == 1, "The first enemy should spawn.");
            object enemy = Enemies[0];
            yield return WaitFor(() => Health(enemy) < 40, "The defender should still hit an approaching enemy.");
            Assert.That(Movement(enemy).HasArrived, Is.False);
            AssertAim(_combat.Posts[0].AimPivot, AimPosition(enemy, _combat.AimOffset));
        }

        private void AssertBarricadeAppearance(bool upgraded)
        {
            var barricade = (Component)Barricade;
            var expected = ReadField<Shelter.BarricadePresentation>(_wave, "_barricadeVisual").Visual;
            Assert.That(expected.sprite, Is.Not.Null);
            Assert.That(expected.sprite.name, Is.EqualTo(upgraded ? "barricade_ch1_tier02" : "barricade_ch1_tier01"));
            Assert.That(expected.transform.IsChildOf(barricade.transform), Is.True);
            Assert.That(expected.GetComponent<Collider2D>(), Is.Null);
            Assert.That(expected.GetComponent<Collider>(), Is.Null);
            Assert.That(expected.gameObject.activeInHierarchy, Is.True);
            Assert.That(expected.transform.localScale.x, Is.EqualTo(expected.transform.localScale.y));
            foreach (SpriteRenderer renderer in barricade.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy,
                    Is.EqualTo(renderer == expected), renderer.name);
            }

            var pivot = _combat.Posts[0].AimPivot;
            var stop = _combat.AttackSlots[0];
            Vector3 target = stop.position + (Vector3)_combat.AimOffset;
            Bounds artBounds = expected.bounds;
            Assert.That(artBounds.min.y, Is.EqualTo(stop.position.y).Within(0.1f),
                "Only the sprite's transparent padding should sit below the street.");
            Assert.That(artBounds.min.x, Is.GreaterThan(pivot.position.x));
            Assert.That(artBounds.max.x, Is.LessThan(target.x));
            Assert.That(ClosestShotClearance(expected, pivot.position, target), Is.GreaterThan(0.02f),
                "The closest shot should clear the solid wedge below the open spikes.");
        }

        [UnityTest]
        public IEnumerator InfectedDogRunsAndBitesOnTheDamageTick() =>
            VerifyEnemyAttack("InfectedDog", "dog_run_", "dog_bite_05", "dog_bite_06", "dog_bite_12");

        [UnityTest]
        public IEnumerator RunnerRunsAndStrikesOnTheDamageTick() =>
            VerifyEnemyAttack("Runner", "runner_run_", "runner_attack_06", "runner_attack_07", "runner_attack_16");

        [UnityTest]
        public IEnumerator BruteWalksAndSmashesOnTheDamageTick() =>
            VerifyEnemyAttack("Brute", "brute_walk_", "brute_smash_06", "brute_smash_07", "brute_smash_16");

        private IEnumerator VerifyEnemyAttack(string name, string gaitPrefix, string windup, string impact, string recovery)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<Survive.Enemies.EnemyDefinition>(
                $"Assets/Features/Enemies/{name}/{name}.asset");
            Assert.IsNotNull(enemy);
            var authored = _combat.Campaign;
            var campaign = ScriptableObject.CreateInstance<WaveCampaign>();
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            float previousCaptureDeltaTime = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 60;
                var group = new SpawnGroup();
                WriteField(group, "_enemy", enemy);
                WriteField(group, "_count", 1);
                WriteField(wave, "_groups", new[] { group });
                WriteField(campaign, "_waves", new[] { wave });
                WriteField(_combat, "_campaign", campaign);
                WriteField(_combat, "_defenderEnabled", false);
                // Give each enemy two seconds to approach, even at the Brute's slower pace.
                WriteField(_combat, "_spawnX", _combat.AttackSlots[0].position.x + 2f * enemy.MoveSpeed);
                Assert.That(_wave.TryStartWave(), Is.True);
                yield return WaitFor(() => Enemies.Count == 1, $"{name} should spawn.");
                var movement = Movement(Enemies[0]);
                var visual = movement.GetComponent<Survive.Enemies.WalkerPresentation>().Visual;
                int health = BarricadeHealth;
                yield return WaitFor(() => visual.sprite.name.StartsWith(gaitPrefix), $"Expected {gaitPrefix} frames.");
                var firstPose = visual.sprite;
                yield return WaitFor(() => visual.sprite != firstPose, "The movement cycle should advance.");
                Assert.That(visual.sprite.name, Does.StartWith(gaitPrefix));
                Assert.That(movement.HasArrived, Is.False);

                yield return WaitFor(() => visual.sprite.name == windup, $"Expected wind-up frame {windup}.");
                Assert.That(BarricadeHealth, Is.EqualTo(health));
                yield return WaitFor(() => BarricadeHealth < health, $"Expected damage from {name}.");
                Assert.That(movement.HasArrived, Is.True);
                Assert.That(visual.sprite.name, Is.EqualTo(impact));
                yield return WaitFor(() => visual.sprite.name == recovery, $"Expected recovery frame {recovery}.");
                Assert.That(BarricadeHealth, Is.EqualTo(health - ReadField<int>(_combat, "_enemyDamage")));
            }
            finally
            {
                Time.captureDeltaTime = previousCaptureDeltaTime;
                _combat.Stop();
                WriteField(_combat, "_campaign", authored);
                UnityEngine.Object.Destroy(campaign);
                UnityEngine.Object.Destroy(wave);
            }
        }

        [UnityTest]
        public IEnumerator WalkerWindsUpAndHitsOnTheDamageTickForConsecutiveStrikes()
        {
            WriteField(_combat, "_defenderEnabled", false);
            WriteField(_combat, "_enemyCount", 1);
            float previousCaptureDeltaTime = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 60;
                Assert.That(_wave.TryStartWave(), Is.True);
                yield return WaitFor(() => Enemies.Count == 1, "The Walker should spawn.");
                var movement = Movement(Enemies[0]);
                var visual = movement.GetComponent<Survive.Enemies.WalkerPresentation>().Visual;
                int damage = ReadField<int>(_combat, "_enemyDamage");
                for (int strike = 0; strike < 2; strike++)
                {
                    int health = BarricadeHealth;
                    yield return WaitFor(() => visual.sprite.name == "walker_attack_04", "Expected a wind-up.");
                    Assert.That(BarricadeHealth, Is.EqualTo(health));
                    Assert.That(movement.HasArrived, Is.EqualTo(strike > 0));
                    yield return WaitFor(() => BarricadeHealth < health, "Expected the barricade to take damage.");
                    Assert.That(BarricadeHealth, Is.EqualTo(health - damage));
                    Assert.That(movement.HasArrived, Is.True);
                    Assert.That(visual.sprite.name, Is.EqualTo("walker_attack_05"));
                }
            }
            finally
            {
                Time.captureDeltaTime = previousCaptureDeltaTime;
            }
        }

        [UnityTest]
        public IEnumerator SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat()
        {
            var hero = _combat.Posts[0].Hero;
            Assert.That(hero.GetType().Name, Is.EqualTo("ArashDefenderPresentation"));
            var root = ((Component)hero).transform;
            var shelter = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<SpriteRenderer>())
                .Single(renderer => renderer.sprite != null &&
                    renderer.sprite.name == "shelter01_kaj_relief_base_empty_shell_v3_transparent");
            Assert.That(shelter.enabled, Is.True);
            var rifle = hero.Muzzle.parent.GetComponentInChildren<SpriteRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(rifle.sprite),
                Is.EqualTo("Assets/Features/Weapons/StarterRifle/StarterRifle.png"));
            var flash = _combat.Posts[0].Flash;
            Assert.That(flash.enabled, Is.False);

            WriteField(_combat, "_defenderEnabled", false);
            WriteField(_combat, "_enemyHealth", 10);
            WriteField(_combat, "_enemyCount", 1);
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => Enemies.Count == 1, "The Walker should spawn.");
            var movement = Movement(Enemies[0]);
            GameObject clone = movement.gameObject;
            var presentation = clone.GetComponent<Survive.Enemies.WalkerPresentation>();
            var walker = ReadField<SpriteRenderer>(presentation, "_visual");
            Assert.That(walker.sprite.name, Does.StartWith("walker_walk_"));
            Assert.That(walker.flipX, Is.True);
            Assert.That(root.position, Is.EqualTo(_wave.Shell.Rooms[0].PostAnchor.position));
            Assert.That(root.position.y, Is.GreaterThan(movement.transform.position.y));
            float height = root.GetComponentsInChildren<SpriteRenderer>().Max(part => part.bounds.max.y) - root.position.y;
            Assert.That(height, Is.InRange(1.05f, 1.2f));
            Assert.That(VisibleSpriteHeight(walker), Is.InRange(0.94f, 1.08f));
            int startingHealth = BarricadeHealth;
            float arrivalDeadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!movement.HasArrived)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(arrivalDeadline), "The Walker should reach the barricade.");
                Assert.That(ReadField<bool>(presentation, "_striking"), Is.False);
                Assert.That(BarricadeHealth, Is.EqualTo(startingHealth));
                yield return null;
            }
            yield return WaitFor(() => BarricadeHealth < startingHealth, "The Walker should damage the barricade.");
            Assert.That(ReadField<bool>(presentation, "_striking"), Is.True);
            Assert.That(walker.sprite.name, Does.StartWith("walker_attack_"));
            Assert.That(Balance, Is.Zero, "A Walker reaching the barricade must not grant coins.");

            int killBalance = -1;
            bool movementDisabledOnKill = false;
            int livingOnKill = -1;
            ObserveKills(_ =>
            {
                killBalance = Balance;
                movementDisabledOnKill = !((Behaviour)movement).enabled;
                livingOnKill = Enemies.Count;
            });
            WriteField(_combat, "_defenderEnabled", true);
            yield return WaitFor(() => killBalance >= 0, "The defender should kill the Walker in one shot.");
            Assert.That(killBalance, Is.EqualTo(20));
            Assert.That(livingOnKill, Is.Zero);
            Assert.That(movementDisabledOnKill, Is.True);
            Assert.That(ReadField<bool>(presentation, "_dying"), Is.True);
            Assert.That(walker.sprite.name, Does.StartWith("walker_death_"));
            Assert.That(clone.activeInHierarchy, Is.True, "The death pose remains visible after the coin reward.");
            Assert.That(flash.enabled, Is.True);
            var visualPivot = hero.AimPivot;
            Vector2 expectedAim = (Vector2)movement.transform.position + _combat.AimOffset;
            Vector2 shotDirection = (expectedAim - (Vector2)visualPivot.position).normalized;
            Assert.That(Vector2.Dot(flash.transform.right, shotDirection), Is.GreaterThan(0.999f));
            // The bore sits above the shoulder. Check its authored offset even after Stop resets the pose.
            Vector3 bore = hero.AimPivot.InverseTransformPoint(hero.Muzzle.position);
            Assert.That(Vector3.Dot(flash.transform.position - visualPivot.position, flash.transform.up),
                Is.EqualTo(bore.y).Within(.01f));

            yield return WaitFor(() => State == WaveState.Victory, "The final death animation should not delay victory.");
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(clone == null || !clone.activeSelf, Is.True, "A new attempt should hide old death visuals immediately.");
            Assert.That(flash.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator StarterRifle_PlaysFlashEmberAndSmokeAfterTheFinalShot()
        {
            const string assetDirectory = "Assets/Features/Weapons/StarterRifle/MuzzleFire/";
            var flash = _combat.Posts[0].Flash;
            float duration = ReadField<float>(_combat, "_muzzleFlashDuration");
            Assert.That(duration, Is.InRange(0.15f, 0.18f));
            Assert.That(duration, Is.LessThan(ReadField<float>(_combat, "_defenderAttackInterval")));
            Assert.That(flash.enabled, Is.False);
            WriteField(_combat, "_enemyCount", 1);
            WriteField(_combat, "_enemyHealth", 10);

            float previousCaptureDeltaTime = Time.captureDeltaTime;
            try
            {
                // Sample every authored frame even if the Editor stalls between updates.
                Time.captureFramerate = 120;
                Assert.That(_wave.TryStartWave(), Is.True);
                yield return WaitFor(() => flash.enabled, "The defender's first shot should show a flash.");
                Assert.That(Enemies.Count, Is.Zero, "The one-shot kill should stop combat while the effect plays.");

                var frames = new List<string>();
                Sprite previousFrame = null;
                Vector3 shotPosition = flash.transform.position;
                Quaternion shotRotation = flash.transform.rotation;
                float deadline = Time.time + 0.25f;
                while (flash.enabled && Time.time < deadline)
                {
                    Assert.That(flash.gameObject.activeInHierarchy, Is.True);
                    Assert.That(flash.sprite, Is.Not.Null);
                    if (flash.sprite != previousFrame)
                    {
                        previousFrame = flash.sprite;
                        frames.Add(AssetDatabase.GetAssetPath(previousFrame));
                        if (frames.Count == 3)
                        {
                            Assert.That(State, Is.EqualTo(WaveState.Victory),
                                "The wave should resolve while the terminal effect is still visible.");
                        }
                    }
                    Assert.That(flash.transform.position, Is.EqualTo(shotPosition));
                    Assert.That(Quaternion.Angle(flash.transform.rotation, shotRotation), Is.LessThan(0.01f));
                    yield return null;
                }

                Assert.That(frames, Is.EqualTo(new[]
                {
                    assetDirectory + "BrightFlash.png",
                    assetDirectory + "Ember.png",
                    assetDirectory + "Smoke.png"
                }));
                Assert.That(flash.enabled, Is.False, "Smoke should clear on its own after combat stops.");
            }
            finally
            {
                Time.captureDeltaTime = previousCaptureDeltaTime;
            }
        }

        private static float ClosestShotClearance(SpriteRenderer renderer, Vector2 origin, Vector2 target)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.That(texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(renderer.sprite))), Is.True);
                Color32[] pixels = texture.GetPixels32();
                float clearance = float.PositiveInfinity;
                // Top of the wood slats or steel crossbar measured from the source image bottom.
                int wedgeHeight = renderer.sprite.name == "barricade_ch1_tier01" ? 217 : 220;
                for (int x = 0; x < texture.width; x++)
                {
                    for (int y = wedgeHeight - 1; y >= 0; y--)
                    {
                        if (pixels[y * texture.width + x].a < 128)
                        {
                            continue;
                        }

                        Vector2 corner = (new Vector2(x + 1, y + 1) - renderer.sprite.pivot) / renderer.sprite.pixelsPerUnit;
                        Vector2 world = renderer.transform.TransformPoint(corner);
                        float lineY = Mathf.Lerp(origin.y, target.y, Mathf.InverseLerp(origin.x, target.x, world.x));
                        clearance = Mathf.Min(clearance, lineY - world.y);
                        break;
                    }
                }

                return clearance;
            }
            finally
            {
                UnityEngine.Object.Destroy(texture);
            }
        }

        private static float VisibleSpriteHeight(SpriteRenderer renderer)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Sprite sprite = renderer.sprite;
                Assert.That(texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))), Is.True);
                Color32[] pixels = texture.GetPixels32();
                int min = (int)sprite.rect.yMax;
                int max = (int)sprite.rect.yMin;
                for (int y = (int)sprite.rect.yMin; y < (int)sprite.rect.yMax; y++)
                {
                    for (int x = (int)sprite.rect.xMin; x < (int)sprite.rect.xMax; x++)
                    {
                        if (pixels[y * texture.width + x].a >= 128)
                        {
                            min = Mathf.Min(min, y);
                            max = Mathf.Max(max, y);
                            break;
                        }
                    }
                }

                return (max - min + 1) * renderer.transform.lossyScale.y / sprite.pixelsPerUnit;
            }
            finally
            {
                UnityEngine.Object.Destroy(texture);
            }
        }

        [UnityTest]
        public IEnumerator GeneratorPower_FillsOnlyDuringCombat_AndResetsBetweenAttempts()
        {
            yield return AssertPowerStaysStill(WaveState.Ready);
            WriteField(_combat, "_enemyCount", 1);
            WriteField(_combat, "_enemyHealth", 10);
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(Power, Is.EqualTo(25));
            yield return WaitFor(() => State == WaveState.Victory, "The single walker should fall.");
            Assert.That(Power, Is.GreaterThan(25));
            yield return AssertPowerStaysStill(WaveState.Victory);

            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(Power, Is.EqualTo(25));
            Assert.That(_wave.TrySpendForAbility(20, true), Is.True);
            Barricade.TakeDamage(int.MaxValue);
            yield return WaitFor(() => State == WaveState.Defeat, "The destroyed barricade should end Wave 2.");
            Assert.That(Power, Is.LessThan(25));
            yield return AssertPowerStaysStill(WaveState.Defeat);

            // Keep the retry active long enough to reach capacity.
            WriteField(_combat, "_spawnX", 100f);
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(Power, Is.EqualTo(25));
            var hud = ReadField<object>(_wave, "_hud");
            var refresh = hud.GetType().GetMethod("RefreshHudContent", InstanceMembers);
            refresh.Invoke(hud, new object[] { _wave });
            yield return new WaitForSeconds(10f);
            Assert.That(State, Is.EqualTo(WaveState.Active));
            Assert.That(Power, Is.EqualTo(100));
            refresh.Invoke(hud, new object[] { _wave });
            Assert.That(ReadField<GUIContent>(hud, "_statusContent").text, Does.Contain("Generator Power 100/100"));
            Assert.That(ReadField<GUIContent>(hud, "_repairContent").text, Does.Contain("20 power").IgnoreCase);
        }

        private IEnumerator AssertPowerStaysStill(WaveState expectedState)
        {
            int charge = Power;
            Assert.That(charge, Is.LessThan(100), "A full generator would mask accidental regeneration.");
            yield return new WaitForSeconds(0.3f);
            Assert.That(State, Is.EqualTo(expectedState));
            Assert.That(Power, Is.EqualTo(charge));
        }

        [UnityTest]
        public IEnumerator EmergencyRepair_UsesRegeneratingPowerWithAnEmptyWallet_AndPersistsOnlyCoins()
        {
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(_wave.StatusText, Does.Contain("Generator Power 25/100"));
            Assert.That(Balance, Is.Zero);

            int maxHealth = Barricade.MaxHealth;
            Barricade.TakeDamage(BarricadeHealth - 50);
            Assert.That(BarricadeHealth, Is.EqualTo(50));
            Assert.That(_wave.TryEmergencyRepair(), Is.True);
            Assert.That(BarricadeHealth, Is.EqualTo(75));
            Assert.That(Power, Is.EqualTo(5));
            Assert.That(Balance, Is.Zero);
            AssertRepairRejected(75, 0);
            Assert.That(_wave.TryStartWave(), Is.False);
            Assert.That(Power, Is.EqualTo(5));

            yield return WaitFor(() => Balance == 20 && Power >= 20, "Power should regenerate by the first kill.");
            int beforeRepair = Power;
            int beforeHealth = BarricadeHealth;
            Assert.That(_wave.RepairRemaining, Is.GreaterThan(0));
            Assert.That(_wave.TryEmergencyRepair(), Is.False, "Power alone cannot bypass the repair cooldown.");
            Assert.That(BarricadeHealth, Is.EqualTo(beforeHealth));
            Assert.That(Power, Is.EqualTo(beforeRepair));
            Assert.That(Balance, Is.EqualTo(20));

            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(CurrentWave, Is.EqualTo(1));
            Assert.That(Balance, Is.EqualTo(20));
            Assert.That(BarricadeHealth, Is.EqualTo(maxHealth));
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(Power, Is.EqualTo(25));
            Assert.That(BarricadeHealth, Is.EqualTo(maxHealth));
        }

        [UnityTest]
        public IEnumerator EmergencyRepair_RejectsInactiveFullInvalidAndDestroyedBarricadesWithoutCharging()
        {
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => State == WaveState.Victory, "The first clear should leave enough coins to detect wallet spending.");
            int balance = Balance;
            int maxHealth = Barricade.MaxHealth;
            Assert.That(balance, Is.GreaterThanOrEqualTo(20));

            Barricade.TakeDamage(10);
            Assert.That(BarricadeHealth, Is.InRange(1, maxHealth - 1));
            AssertRepairRejected(BarricadeHealth, balance);

            Assert.That(_wave.TryStartWave(), Is.True);
            AssertRepairRejected(maxHealth, balance);
            Barricade.TakeDamage(10);
            foreach (int invalid in new[] { 0, -1 })
            {
                WriteField(_wave, "_repairCost", invalid);
                AssertRepairRejected(maxHealth - 10, balance);
                WriteField(_wave, "_repairCost", 20);
                WriteField(_wave, "_repairAmount", invalid);
                AssertRepairRejected(maxHealth - 10, balance);
                WriteField(_wave, "_repairAmount", 25);
            }

            Assert.That(_wave.TryEmergencyRepair(), Is.True);
            Assert.That(BarricadeHealth, Is.EqualTo(maxHealth), "Repair should clamp to maximum health.");
            Assert.That(Balance, Is.EqualTo(balance));
            Assert.That(Power, Is.EqualTo(5));
            Barricade.TakeDamage(10);
            AssertRepairRejected(maxHealth - 10, balance);
            yield return WaitFor(() => Power >= 20, "The generator should recharge before testing destruction.");
            Barricade.TakeDamage(int.MaxValue);
            Assert.That(State, Is.EqualTo(WaveState.Active));
            AssertRepairRejected(0, Balance);
        }

        [UnityTest]
        public IEnumerator LaterDefeat_AllowsRoomPurchaseAfterFirstClear()
        {
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => State == WaveState.Victory, "The defender should win the first wave.");
            int victoryBalance = Balance;
            Assert.That(CurrentWave, Is.EqualTo(2));

            yield return StartAndCountAllSpawns(6);
            Assert.That(_wave.TryClearRoom(), Is.False);
            Barricade.TakeDamage(int.MaxValue);
            yield return WaitFor(() => State == WaveState.Defeat, "The second attempt should end in defeat.");
            Assert.That(CurrentWave, Is.EqualTo(2));
            Assert.That(Balance, Is.EqualTo(victoryBalance));
            Assert.That(_wave.TryClearRoom(), Is.True);
            Assert.That(Balance, Is.EqualTo(victoryBalance - ReadField<int>(_wave, "_roomClearCost")));
            AssertRoomCleared();
            yield return StartAndCountAllSpawns(6);
            Assert.That(CurrentWave, Is.EqualTo(2));
            Assert.That(BarricadeHealth, Is.EqualTo(Barricade.MaxHealth));
        }

        private IEnumerator StartAndCountAllSpawns(int expectedCount)
        {
            WriteField(_combat, "_defenderEnabled", false);
            WriteField(_combat, "_spawnInterval", 0.05f);
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => _combat.SpawningFinished,
                $"Wave {CurrentWave} should finish spawning.");
            Assert.That(State, Is.EqualTo(WaveState.Active));
            Assert.That(Enemies.Count, Is.EqualTo(expectedCount));
        }

        [UnityTest]
        public IEnumerator Aiming_AttacksNearestVisibleUpperBody_AndRetargetsOnDeath()
        {
            WriteField(_combat, "_enemyCount", 2);
            WriteField(_combat, "_spawnInterval", 0.15f);
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => Enemies.Count == 2, "Two enemies should spawn.");
            var pivot = _combat.Posts[0].AimPivot;
            var offset = _combat.AimOffset;
            Transform root = ((Component)_combat.Posts[0].Hero).transform;
            Quaternion bodyRotation = root.rotation;
            object nearer = Enemies[0];
            object farther = Enemies[1];
            Assert.That(Health(nearer), Is.EqualTo(40));
            Assert.That(Health(farther), Is.EqualTo(40));

            // The first zombie is farther horizontally but closer in the XY plane.
            PlaceAimPoint(nearer, offset, pivot.position + new Vector3(3f, -1f));
            PlaceAimPoint(farther, offset, pivot.position + new Vector3(2.9f, -4f));
            yield return WaitFor(() => Health(nearer) < 40, "The closer XY target should take the first shot.");
            AssertAim(pivot, AimPosition(nearer, offset));
            Assert.That(Health(farther), Is.EqualTo(40));

            // Tracking resumes on the tick that clears the visible shot.
            PlaceAimPoint(nearer, offset, pivot.position + new Vector3(3f, -2f));
            yield return WaitFor(() => !_combat.Posts[0].Flash.enabled, "The first shot should finish.");
            AssertAim(pivot, AimPosition(nearer, offset));

            yield return WaitFor(() => !Enemies.Contains(nearer), "The nearer target should be killed.");
            Assert.That(Enemies.Count, Is.EqualTo(1));
            Assert.That(Enemies[0], Is.SameAs(farther));
            Assert.That(Health(farther), Is.EqualTo(40), "The lethal shot must not hit both targets.");
            Assert.That(Balance, Is.EqualTo(20));
            yield return WaitFor(() => !_combat.Posts[0].Flash.enabled, "The lethal shot should finish.");
            AssertAim(pivot, AimPosition(farther, offset));
            Assert.That(Quaternion.Angle(root.rotation, bodyRotation), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator DefaultWaveTwo_WithoutRepair() => PlayDefaultWaveTwo(useRepair: false);

        [UnityTest]
        public IEnumerator DefaultWaveTwo_WithOneRepair() => PlayDefaultWaveTwo(useRepair: true);

        private IEnumerator PlayDefaultWaveTwo(bool useRepair)
        {
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => State == WaveState.Victory, "The defender should win the first wave.");
            Assert.That(CurrentWave, Is.EqualTo(2));
            int startingBalance = Balance;
            int killCount = 0;
            ObserveKills(_ => killCount++);

            Assert.That(_wave.TryStartWave(), Is.True);
            int repairAtHealth = 0;
            if (useRepair)
            {
                yield return WaitFor(() => State != WaveState.Active || BarricadeHealth <= 75,
                    "Wave 2 should damage the barricade enough for a full repair.");
                Assert.That(State, Is.EqualTo(WaveState.Active));
                repairAtHealth = BarricadeHealth;
                int powerBeforeRepair = Power;
                Assert.That(_wave.TryEmergencyRepair(), Is.True);
                Assert.That(Power, Is.EqualTo(powerBeforeRepair - 20));
                Assert.That(BarricadeHealth, Is.EqualTo(repairAtHealth + 25));
            }

            yield return WaitFor(() => State != WaveState.Active, "The default second wave should resolve.");
            Assert.That(State, Is.EqualTo(WaveState.Victory).Or.EqualTo(WaveState.Defeat));
            int expectedBalance = startingBalance + killCount * 20;
            if (State == WaveState.Victory)
            {
                Assert.That(killCount, Is.EqualTo(6));
                expectedBalance += ReadField<int>(_wave, "_waveClearBonus");
            }
            else
            {
                Assert.That(BarricadeHealth, Is.Zero);
                Assert.That(killCount, Is.InRange(0, 5));
            }

            Assert.That(Balance, Is.EqualTo(expectedBalance));
            Debug.Log($"Default Wave 2: repair at {repairAtHealth} HP (0 means unused), "
                + $"{State} with {BarricadeHealth} HP, {killCount} kills and {Balance} coins.");
        }

        private WaveState State => _wave.State;
        private int Balance => _wave.Balance;
        private int Power => _wave.CurrentPower;
        private bool HasBarbedWire => _wave.HasBarbedWire;
        private int CurrentWave => _wave.CurrentWave;
        private IList Enemies => ReadField<IList>(_combat, "_enemies");
        private Shelter.BarricadeHealth Barricade => _combat.Barricade;
        private int BarricadeHealth => Barricade.CurrentHealth;

        private void AssertRepairRejected(int health, int balance)
        {
            int charge = Power;
            Assert.That(_wave.TryEmergencyRepair(), Is.False);
            Assert.That(Power, Is.EqualTo(charge));
            Assert.That(BarricadeHealth, Is.EqualTo(health));
            Assert.That(Balance, Is.EqualTo(balance));
        }

        private T FindComponent<T>() where T : Component
        {
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<T>(true) is T component)
                {
                    return component;
                }
            }

            throw new AssertionException($"Missing scene component {typeof(T).Name}.");
        }

        private static T ReadField<T>(object instance, string name)
            => (T)instance.GetType().GetField(name, InstanceMembers).GetValue(instance);

        private static void WriteField(object instance, string name, object value)
            => instance.GetType().GetField(name, InstanceMembers).SetValue(instance, value);

        private void ObserveKills(Action<int> handler)
            => _combat.EnemyKilled += handler;

        private void AssertRoomCleared()
        {
            Assert.That(_wave.IsRoomCleared, Is.True);
            var post = _wave.Shell.Rooms.Single(room => room.SlotId == "front-2");
            Assert.That(post.Rubble, Is.Not.Empty);
            foreach (GameObject rubble in post.Rubble)
            {
                Assert.That(rubble.activeSelf, Is.False);
            }
        }

        private static ZombieMovement Movement(object enemy) => ReadField<ZombieMovement>(enemy, "Movement");
        private static int Health(object enemy) => (int)enemy.GetType().GetProperty("Health").GetValue(enemy);

        private static Vector3 AimPosition(object enemy, Vector2 offset)
            => Movement(enemy).transform.position + (Vector3)offset;

        private static void PlaceAimPoint(object enemy, Vector2 offset, Vector3 position)
        {
            var movement = (Behaviour)Movement(enemy);
            movement.enabled = false;
            movement.transform.position += position - AimPosition(enemy, offset);
        }

        private static void AssertAim(Transform pivot, Vector3 target)
        {
            Vector2 direction = ((Vector2)(target - pivot.position)).normalized;
            Assert.That(Vector2.Dot(direction, (Vector2)pivot.right), Is.GreaterThan(0.9999f));
        }

        private static IEnumerator WaitFor(Func<bool> predicate, string failureMessage)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(predicate(), Is.True, failureMessage);
        }
    }
}
#endif
