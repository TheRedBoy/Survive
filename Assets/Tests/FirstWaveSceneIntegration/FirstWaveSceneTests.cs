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
            var origin = ReadField<Transform>(_wave, "_roomTapOrigin");
            var area = ReadField<Rect>(_wave, "_roomTapArea");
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
            Transform room = ReadField<Transform>(_wave, "_roomTapOrigin");
            Rect area = ReadField<Rect>(_wave, "_roomTapArea");
            Vector2 tap = camera.WorldToScreenPoint(room.TransformPoint(area.center));
            Vector2 outside = camera.WorldToScreenPoint(room.TransformPoint(area.center + Vector2.up * area.height));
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
            Assert.That(Floor2Presentation.gameObject.activeSelf, Is.False);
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
            Assert.That(Floor2Presentation.gameObject.activeSelf, Is.False);

            Assert.That(_wave.TryHireFloor2Defender(), Is.True);
            Assert.That(_wave.TryHireFloor2Defender(), Is.False);
            Assert.That(Balance, Is.EqualTo(15));
            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(_wave.HasHiredFloor2Defender, Is.True);
            Assert.That(Floor2Presentation.gameObject.activeSelf, Is.False);
            Assert.That(_wave.TryAssignFloor2Defender(), Is.True);
            Assert.That(_wave.TryAssignFloor2Defender(), Is.False);
            Assert.That(Balance, Is.EqualTo(15));
            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(_wave.HasHiredFloor2Defender, Is.True);
            Assert.That(_wave.IsFloor2DefenderAssigned, Is.True);
            Assert.That(Floor2Presentation.gameObject.activeInHierarchy, Is.True);
            var groundPresentation = ReadField<Heroes.Hero02Presentation>(_combat, "_defenderPresentation");
            AssertMountedHands(groundPresentation);
            AssertMountedHands(Floor2Presentation);
            AssertStanceFitsLedge(groundPresentation, -1.19f);
            AssertStanceFitsLedge(Floor2Presentation, -1.19f);
            Assert.That(Balance, Is.EqualTo(15));
            Assert.That(CurrentWave, Is.EqualTo(2));

            var killRewards = new List<int>();
            ObserveKills(killRewards.Add);
            Transform upstairsAim = Floor2Presentation.AimPivot;
            Transform upstairsSocket = Floor2Presentation.WeaponSocket;
            float restSocketX = upstairsSocket.localPosition.x;
            var groundFlash = ReadField<SpriteRenderer>(_combat, "_muzzleFlash");
            bool groundShot = false;
            bool upstairsShot = false;
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() =>
            {
                if (groundFlash.enabled && !groundShot)
                {
                    AssertMountedHands(groundPresentation);
                    groundShot = true;
                }
                if (upstairsSocket.localPosition.x < restSocketX && Enemies.Count > 0
                    && upstairsAim.right.y < 0f)
                {
                    // This is the exterior edge of the opening in the approved shelter art.
                    const float openingX = -1.24f;
                    float openingY = upstairsAim.position.y
                        + (openingX - upstairsAim.position.x) * upstairsAim.right.y / upstairsAim.right.x;
                    Assert.That(openingY, Is.InRange(-1.15f, -0.36f), "The raised rifle should aim through the opening.");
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

        private Heroes.Hero02Presentation Floor2Presentation => ReadField<Heroes.Hero02Presentation>(_combat, "_floor2DefenderPresentation");

        private static void AssertStanceFitsLedge(Component defender, float ledgeX)
        {
            SpriteRenderer body = defender.transform.Find("Body").GetComponent<SpriteRenderer>();
            var texture = new Texture2D(2, 2);
            try
            {
                Sprite sprite = body.sprite;
                Assert.That(texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))), Is.True);
                Color32[] pixels = texture.GetPixels32();
                int rearSoleY = texture.height;
                int frontSoleY = texture.height;
                int frontToeX = 0;
                for (int y = 0; y < 120; y++)
                {
                    for (int x = 0; x < texture.width; x++)
                    {
                        if (pixels[y * texture.width + x].a < 128)
                        {
                            continue;
                        }

                        if (x < sprite.pivot.x)
                        {
                            rearSoleY = Mathf.Min(rearSoleY, y);
                        }
                        else
                        {
                            frontSoleY = Mathf.Min(frontSoleY, y);
                            frontToeX = Mathf.Max(frontToeX, x);
                        }
                    }
                }

                Assert.That(rearSoleY, Is.InRange(27, 38), defender.name + " rear boot");
                Assert.That(frontSoleY, Is.InRange(27, 38), defender.name + " front boot");
                Vector3 toe = body.transform.TransformPoint((new Vector2(frontToeX, frontSoleY) -
                    sprite.pivot) / sprite.pixelsPerUnit);
                Assert.That(toe.x, Is.LessThanOrEqualTo(ledgeX), defender.name + " front toe");
            }
            finally
            {
                UnityEngine.Object.Destroy(texture);
            }
        }

        private static void AssertMountedHands(Heroes.Hero02Presentation defender)
        {
            const string assetDirectory = "Assets/Features/Heroes/Hero02/Art/RigLayers/";
            Transform socket = defender.WeaponSocket;
            SpriteRenderer rifle = socket.Find("Wood-stock rifle").GetComponent<SpriteRenderer>();
            SpriteRenderer body = defender.transform.Find("Body").GetComponent<SpriteRenderer>();
            Assert.That(rifle.enabled && rifle.gameObject.activeInHierarchy, Is.True);
            Assert.That(rifle.sortingOrder, Is.GreaterThan(body.sortingOrder));
            Vector3 shoulder = defender.transform.Find("Body/NearUpperArm").position;
            Vector3 stock = RiflePixel(new Vector2(42f, 185f));
            Assert.That(stock.x - shoulder.x, Is.InRange(0.005f, 0.13f), defender.name + " butt stock");
            Assert.That(stock.y - shoulder.y, Is.InRange(-0.08f, 0.05f), defender.name + " butt stock height");
            AssertHand("GripHand", new Vector2(339f, 231f));
            AssertHand("SupportHand", new Vector2(754f, 135f));

            Vector3 RiflePixel(Vector2 topLeftPixel)
            {
                Sprite weapon = rifle.sprite;
                Vector2 pixel = new Vector2(topLeftPixel.x, weapon.rect.height - topLeftPixel.y);
                return rifle.transform.TransformPoint((pixel - weapon.pivot) / weapon.pixelsPerUnit);
            }

            void AssertHand(string name, Vector2 topLeftPixel)
            {
                Transform hand = socket.Find(name);
                var art = hand.GetComponent<SpriteRenderer>();
                Assert.That(art.enabled && art.gameObject.activeInHierarchy, Is.True);
                Assert.That(art.sortingOrder, Is.GreaterThan(rifle.sortingOrder));
                Assert.That(AssetDatabase.GetAssetPath(art.sprite), Is.EqualTo(assetDirectory + name + ".png"));
                Vector3 contact = RiflePixel(topLeftPixel);
                Assert.That(Vector3.Distance(hand.position, contact), Is.LessThan(0.001f), defender.name + " " + name);
            }
        }

        [UnityTest]
        public IEnumerator BarbedWire_FromLegacySave_ChargesOnceAndRestoresUpgradeBeforePlay()
        {
            AssertBarricadeAppearance(upgraded: false);
            Assert.That(_wave.TryBuyBarbedWire(), Is.False, "A fresh wallet cannot afford the upgrade.");
            Assert.That(Balance, Is.Zero);

            yield return UnloadScene();
            File.WriteAllText(Path.Combine(_saveDirectory, "progress.json"),
                "{\"_version\":1,\"_walletBalance\":205,\"_currentWave\":1,\"_clearedRoomIds\":[]}");
            yield return LoadScene();
            Assert.That(HasBarbedWire, Is.False);
            AssertBarricadeAppearance(upgraded: false);
            int baseHealth = Barricade.MaxHealth;
            Assert.That(BarricadeHealth, Is.EqualTo(baseHealth));

            WriteField(_wave, "_barbedWireCost", 0);
            Assert.That(_wave.TryBuyBarbedWire(), Is.False);
            WriteField(_wave, "_barbedWireCost", 100);
            WriteField(_wave, "_barbedWireHealthBonus", 0);
            Assert.That(_wave.TryBuyBarbedWire(), Is.False);
            WriteField(_wave, "_barbedWireHealthBonus", 25);
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(_wave.TryBuyBarbedWire(), Is.False);
            Assert.That(Balance, Is.EqualTo(205));
            AssertBarricadeAppearance(upgraded: false);

            Barricade.TakeDamage(int.MaxValue);
            yield return WaitFor(() => State == WaveState.Defeat, "The destroyed barricade should end the attempt.");
            Assert.That(_wave.TryBuyBarbedWire(), Is.True);
            Assert.That(HasBarbedWire, Is.True);
            AssertBarricadeAppearance(upgraded: true);
            Assert.That(Barricade.MaxHealth, Is.EqualTo(baseHealth + 25));
            Assert.That(BarricadeHealth, Is.Zero, "A purchase after defeat should leave health at zero until retry.");
            Assert.That(_wave.TryBuyBarbedWire(), Is.False, "The remaining coins could pay a second fee.");
            Assert.That(Balance, Is.EqualTo(105));
            Assert.That(_wave.StatusText, Does.Contain("Barbed Wire installed"));
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(BarricadeHealth, Is.EqualTo(baseHealth + 25));

            yield return UnloadScene();
            yield return LoadScene();
            Assert.That(State, Is.EqualTo(WaveState.Ready));
            Assert.That(Balance, Is.EqualTo(105));
            Assert.That(HasBarbedWire, Is.True);
            AssertBarricadeAppearance(upgraded: true);
            Assert.That(BarricadeHealth, Is.EqualTo(baseHealth + 25));
            Assert.That(_wave.TryBuyBarbedWire(), Is.False);

            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => Enemies.Count == 1, "The first enemy should spawn.");
            object enemy = Enemies[0];
            yield return WaitFor(() => Health(enemy) < 40, "The defender should still hit an approaching enemy.");
            Assert.That(Movement(enemy).HasArrived, Is.False);
            AssertAim(ReadField<Transform>(_combat, "_defenderAimPivot"),
                TorsoPosition(enemy, ReadField<Vector2>(_combat, "_enemyAimOffset")));
        }

        private void AssertBarricadeAppearance(bool upgraded)
        {
            const string assetDirectory = "Assets/Features/Shelter/Art/Barricade/";
            var barricade = (Component)Barricade;
            string field = upgraded ? "_upgradedBarricadeVisual" : "_baseBarricadeVisual";
            string asset = upgraded ? "Upgrade01.png" : "Base.png";
            SpriteRenderer expected = ReadField<SpriteRenderer>(_wave, field);
            Assert.That(expected.sprite, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(expected.sprite), Is.EqualTo(assetDirectory + asset));
            if (upgraded)
            {
                Assert.That(AssetDatabase.AssetPathToGUID(assetDirectory + asset),
                    Is.EqualTo("cbed783cf5a148a980acf3ff3beaed6c"),
                    "The first upgrade comes from the second tile on the top row.");
            }
            Assert.That(expected.transform.parent, Is.SameAs(barricade.transform));
            Assert.That(expected.GetComponent<Collider2D>(), Is.Null);
            Assert.That(expected.GetComponent<Collider>(), Is.Null);
            Assert.That(expected.gameObject.activeInHierarchy, Is.True);
            Assert.That(expected.transform.localScale.x, Is.EqualTo(expected.transform.localScale.y));
            foreach (SpriteRenderer renderer in barricade.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy,
                    Is.EqualTo(renderer == expected), renderer.name);
            }

            var hero = ReadField<Heroes.Hero02Presentation>(_combat, "_defenderPresentation");
            var pivot = hero.AimPivot;
            var stop = ReadField<Component>(_combat, "_zombieTemplate").transform;
            Vector3 target = stop.TransformPoint(ReadField<Vector2>(_combat, "_enemyVisualAimOffset"));
            Bounds artBounds = expected.bounds;
            Assert.That(artBounds.min.y, Is.InRange(stop.position.y - 0.1f, stop.position.y),
                "Only the sprite's transparent padding should sit below the street.");
            Assert.That(artBounds.min.x, Is.GreaterThan(pivot.position.x));
            Assert.That(artBounds.max.x, Is.LessThan(target.x));
            Assert.That(ClosestShotClearance(expected, pivot.position, target), Is.GreaterThan(0.02f),
                "The closest shot should clear the colored outline and the solid top tab.");
        }

        [UnityTest]
        public IEnumerator SuppliedFightArt_ShowsStrikeAfterArrivalAndKeepsDeathVisualOutOfCombat()
        {
            var hero = ReadField<Heroes.Hero02Presentation>(_combat, "_defenderPresentation");
            SpriteRenderer body = hero.transform.Find("Body").GetComponent<SpriteRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(body.sprite),
                Is.EqualTo("Assets/Features/Heroes/Hero02/Art/RigLayers/FiringStanceBody.png"));
            var shelter = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>())
                .Single(renderer => renderer.sprite != null && renderer.sprite.name == "ShelterCutaway");
            Assert.That(shelter.enabled, Is.True);
            Assert.That(AssetDatabase.GetAssetPath(shelter.sprite),
                Is.EqualTo("Assets/Features/Shelter/Art/ShelterCutaway.png"));
            var muzzle = ReadField<Transform>(_combat, "_weaponMuzzle");
            var rifle = muzzle.parent.GetComponent<SpriteRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(rifle.sprite),
                Is.EqualTo("Assets/Features/Weapons/StarterRifle/StarterRifle.png"));
            var flash = ReadField<SpriteRenderer>(_combat, "_muzzleFlash");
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
            Assert.That(walker.sprite.name, Is.EqualTo("Walker01"));
            Assert.That(walker.flipX, Is.True);
            Assert.That(hero.transform.position.y - movement.transform.position.y, Is.InRange(0.42f, 0.45f));
            float heroHeight = VisibleSpriteHeight(body);
            Assert.That(heroHeight, Is.InRange(1.07f, 1.09f));
            Assert.That(VisibleSpriteHeight(walker) / heroHeight, Is.InRange(0.92f, 0.97f));
            Assert.That(VisibleSpriteHeight(ReadField<SpriteRenderer>(_wave, "_baseBarricadeVisual")) / heroHeight,
                Is.InRange(0.95f, 1.00f));
            Assert.That(VisibleSpriteHeight(ReadField<SpriteRenderer>(_wave, "_upgradedBarricadeVisual")) / heroHeight,
                Is.InRange(0.95f, 1.00f));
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
            Assert.That(clone.activeInHierarchy, Is.True, "The death pose remains visible after the coin reward.");
            Assert.That(flash.enabled, Is.True);
            var visualPivot = hero.AimPivot;
            Vector2 expectedAim = movement.transform.TransformPoint(ReadField<Vector2>(_combat, "_enemyVisualAimOffset"));
            Vector2 shotDirection = (expectedAim - (Vector2)visualPivot.position).normalized;
            Assert.That(Vector2.Dot(flash.transform.right, shotDirection), Is.GreaterThan(0.999f));
            Assert.That(Vector2.Dot(((Vector2)(flash.transform.position - visualPivot.position)).normalized,
                shotDirection), Is.GreaterThan(0.999f), "The flash should start along the weapon's aim ray.");

            yield return WaitFor(() => State == WaveState.Victory, "The final death animation should not delay victory.");
            Assert.That(_wave.TryStartWave(), Is.True);
            Assert.That(clone == null || !clone.activeSelf, Is.True, "A new attempt should hide old death visuals immediately.");
            Assert.That(flash.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator StarterRifle_PlaysFlashEmberAndSmokeAfterTheFinalShot()
        {
            const string assetDirectory = "Assets/Features/Weapons/StarterRifle/MuzzleFire/";
            var flash = ReadField<SpriteRenderer>(_combat, "_muzzleFlash");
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
                for (int x = 0; x < texture.width; x++)
                {
                    for (int y = texture.height - 1; y >= 0; y--)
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
            Assert.That(_wave.TryEmergencyRepair(), Is.True);
            Assert.That(BarricadeHealth, Is.EqualTo(beforeHealth + 25));
            Assert.That(Power, Is.EqualTo(beforeRepair - 20));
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
        public IEnumerator Aiming_AttacksNearestTorsoInThePlane_AndRetargetsOnDeath()
        {
            WriteField(_combat, "_enemyCount", 2);
            WriteField(_combat, "_spawnInterval", 0.15f);
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => Enemies.Count == 2, "Two enemies should spawn.");
            var pivot = ReadField<Transform>(_combat, "_defenderAimPivot");
            var torso = ReadField<Vector2>(_combat, "_enemyAimOffset");
            Quaternion bodyRotation = pivot.parent.rotation;
            object nearer = Enemies[0];
            object farther = Enemies[1];
            Assert.That(Health(nearer), Is.EqualTo(40));
            Assert.That(Health(farther), Is.EqualTo(40));

            // The first zombie is farther horizontally but closer in the XY plane.
            PlaceTorso(nearer, torso, pivot.position + new Vector3(3f, -1f));
            PlaceTorso(farther, torso, pivot.position + new Vector3(2f, 4f));
            yield return WaitFor(() => Health(nearer) < 40, "The closer XY target should take the first shot.");
            AssertAim(pivot, TorsoPosition(nearer, torso));
            Assert.That(Health(farther), Is.EqualTo(40));

            // Reposition the current target while both remain eligible. The aim must track the new height.
            PlaceTorso(nearer, torso, pivot.position + new Vector3(3f, -2f));
            yield return null;
            AssertAim(pivot, TorsoPosition(nearer, torso));

            yield return WaitFor(() => !Enemies.Contains(nearer), "The nearer target should be killed.");
            Assert.That(Enemies.Count, Is.EqualTo(1));
            Assert.That(Enemies[0], Is.SameAs(farther));
            Assert.That(Health(farther), Is.EqualTo(40), "The lethal shot must not hit both targets.");
            Assert.That(Balance, Is.EqualTo(20));
            AssertAim(pivot, TorsoPosition(farther, torso));
            Assert.That(Quaternion.Angle(pivot.parent.rotation, bodyRotation), Is.LessThan(0.01f));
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
            var post = ReadField<Shelter.RoomSlotView[]>(_wave, "_rooms").Single(room => room.SlotId == "front-2");
            Assert.That(post.Rubble, Is.Not.Empty);
            foreach (GameObject rubble in post.Rubble)
            {
                Assert.That(rubble.activeSelf, Is.False);
            }
        }

        private static ZombieMovement Movement(object enemy) => ReadField<ZombieMovement>(enemy, "Movement");
        private static int Health(object enemy) => (int)enemy.GetType().GetProperty("Health").GetValue(enemy);

        private static Vector3 TorsoPosition(object enemy, Vector2 offset)
            => Movement(enemy).transform.TransformPoint(offset);

        private static void PlaceTorso(object enemy, Vector2 offset, Vector3 position)
        {
            var movement = (Behaviour)Movement(enemy);
            movement.enabled = false;
            movement.transform.position += position - TorsoPosition(enemy, offset);
        }

        private static void AssertAim(Transform pivot, Vector3 target)
        {
            Vector2 direction = ((Vector2)(target - pivot.position)).normalized;
            Assert.That(Vector2.Dot(direction, (Vector2)pivot.right), Is.GreaterThan(0.99999f));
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
