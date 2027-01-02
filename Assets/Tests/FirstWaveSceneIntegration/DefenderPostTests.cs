#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Survive.Persistence;
using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Tests.FirstWaveSceneIntegration
{
    public sealed class DefenderPostTests
    {
        private const string ScenePath = "Assets/Scenes/ShelterDefense.unity";
        private string _previousOverride;
        private int? _previousPassThrough;
        private int? _previousHealthBars;
        private string _directory;
        private Scene _scene;
        private FirstWaveController _wave;
        private FirstWaveCombat _combat;
        private SpriteRenderer _groundFlash;
        private SpriteRenderer _upstairsFlash;
        private Transform _upstairsMuzzle;

        [SetUp]
        public void SetUp()
        {
            const string key = GameplaySettings.ZombiePassThroughKey;
            _previousPassThrough = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
            PlayerPrefs.DeleteKey(key);
            const string bars = GameplaySettings.HealthBarsKey;
            _previousHealthBars = PlayerPrefs.HasKey(bars) ? PlayerPrefs.GetInt(bars) : (int?)null;
            _previousOverride = FirstWaveController.SaveDirectoryOverride;
            _directory = Path.Combine(Application.temporaryCachePath, "SurvivePosts-" + Guid.NewGuid());
            FirstWaveController.SaveDirectoryOverride = _directory;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);

            FirstWaveController.SaveDirectoryOverride = _previousOverride;
            const string key = GameplaySettings.ZombiePassThroughKey;
            if (_previousPassThrough.HasValue) PlayerPrefs.SetInt(key, _previousPassThrough.Value);
            else PlayerPrefs.DeleteKey(key);
            if (_previousHealthBars.HasValue) PlayerPrefs.SetInt(GameplaySettings.HealthBarsKey, _previousHealthBars.Value);
            else PlayerPrefs.DeleteKey(GameplaySettings.HealthBarsKey);
            PlayerPrefs.Save();
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator SwapHidesBothRigsInStairwellAndVictorySavesDayFormation()
        {
            SavePosts("starter", "defender-02");
            yield return LoadScene();
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_waveTwoEnemyCount").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var first = _combat.Posts[0];
            var second = _combat.Posts[1];
            var starter = first.Hero;
            Assert.IsTrue(_wave.TryStartWave());
            int charge = _wave.CurrentPower;
            Assert.IsFalse(_combat.TryMove(0, 2));
            Assert.IsTrue(_combat.TryMove(0, 1));
            Assert.AreEqual(charge, _wave.CurrentPower);
            Assert.AreSame(starter, second.Hero);
            Assert.IsTrue(first.InTransit && second.InTransit);
            Assert.IsFalse(_combat.CanSelect(1));
            yield return WaitFor(() => !first.AimPivot.gameObject.activeInHierarchy &&
                !second.AimPivot.gameObject.activeInHierarchy);
            Assert.IsFalse(_groundFlash.enabled || _upstairsFlash.enabled);
            Assert.AreEqual(1, _combat.LivingEnemyCount);
            yield return WaitFor(() => _wave.State == WaveState.Victory);
            Assert.AreEqual("starter", first.DefenderId);
            Assert.AreEqual("defender-02", second.DefenderId);
            Assert.AreEqual(ProgressLoadStatus.Loaded, new ProgressStore(_directory).Load(out var saved));
            Assert.AreEqual(3, saved.CurrentWave);
            Assert.AreEqual("starter", saved.Slots.Single(s => s.Id == "front-1").Defender);
            Assert.AreEqual("defender-02", saved.Slots.Single(s => s.Id == "front-2").Defender);
        }

        [UnityTest]
        public IEnumerator DefeatMidSwapFlushesRewardsWithDayAssignments()
        {
            SavePosts("starter", "defender-02");
            yield return LoadScene();
            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => _wave.Balance == 20);
            Assert.IsTrue(_combat.TryMove(1, 0));
            Assert.IsTrue(_combat.Posts[0].InTransit);
            _combat.Barricade.TakeDamage(_combat.Barricade.MaxHealth);
            yield return WaitFor(() => _wave.State == WaveState.Defeat);
            Assert.AreEqual("starter", _combat.Posts[0].DefenderId);
            Assert.AreEqual("defender-02", _combat.Posts[1].DefenderId);
            Assert.AreEqual(ProgressLoadStatus.Loaded, new ProgressStore(_directory).Load(out var saved));
            Assert.AreEqual(2, saved.CurrentWave);
            Assert.AreEqual(20, saved.WalletBalance);
            Assert.AreEqual("starter", saved.Slots.Single(s => s.Id == "front-1").Defender);
            Assert.AreEqual("defender-02", saved.Slots.Single(s => s.Id == "front-2").Defender);
        }

        [UnityTest]
        public IEnumerator StarterReassignedUpstairs_DoesNotFireFromGroundFloor()
        {
            SavePosts(null, "starter");
            yield return LoadScene();

            Assert.That(_combat.Posts.Single(p => p.SlotId == "front-1").DefenderId, Is.Null);
            Assert.That(_combat.Posts.Single(p => p.SlotId == "front-2").DefenderId, Is.EqualTo("starter"));
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => _upstairsFlash.enabled);

            Assert.That(_groundFlash.enabled, Is.False);
            Assert.That(_combat.LivingEnemyCount, Is.EqualTo(1), "Only one of the two lethal hits was delivered.");
            Assert.That(_wave.Balance, Is.Zero);
            // The flash stays at the shot while the rifle recovers from recoil.
            Assert.That(Vector3.Distance(_upstairsFlash.transform.position, _upstairsMuzzle.position),
                Is.LessThan(0.046f));
            Assert.That(Quaternion.Angle(_upstairsFlash.transform.rotation, _upstairsMuzzle.rotation),
                Is.LessThan(0.01f));
            Assert.That(_upstairsFlash.transform.right.y, Is.LessThan(0f));
            yield return WaitFor(() => !_upstairsFlash.enabled);
        }

        [UnityTest]
        public IEnumerator ArashHoldsUpstairsAimThroughSmokeBetweenKillsAndAtVictory()
        {
            SavePosts(null, null, clearUpperBalconies: true, fourth: "starter");
            yield return VerifyUpstairsKills();
        }

        [UnityTest]
        public IEnumerator SecondDefenderHoldsUpstairsAimThroughSmokeBetweenKillsAndAtVictory()
        {
            SavePosts(null, "defender-02");
            yield return VerifyUpstairsKills();
        }

        private IEnumerator VerifyUpstairsKills()
        {
            yield return LoadScene();
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_waveTwoEnemyCount").intValue = 2;
            settings.FindProperty("_enemyHealth").intValue = 10;
            settings.FindProperty("_spawnInterval").floatValue = .5f;
            settings.FindProperty("_defenderAttackInterval").floatValue = .2f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var post = _combat.Posts.Single(p => p.Occupied);
            var camera = _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>()).Single();
            var rahman = post.Hero as Heroes.RahmanDefenderPresentation;
            if (post.DefenderId == "defender-02")
            {
                Assert.IsNotNull(rahman);
                // The closest target nearly matches the shotgun's lowered carry angle.
                // Keep the shot distinct from idle so lost aim is visible through smoke.
                settings.FindProperty("_spawnX").floatValue = _combat.AttackSlots[0].position.x + 1.6f;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            var slide = rahman ? rahman.GetComponent<Heroes.RahmanRig>().ForendSlide : null;
            float slideRest = slide ? slide.localPosition.x : 0f;
            Quaternion idle = post.Hero.Muzzle.rotation;
            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = 120;
                Assert.IsTrue(_wave.TryStartWave());
                foreach (var state in new[] { WaveState.Active, WaveState.Victory })
                {
                    yield return WaitFor(() => post.Flash.enabled);
                    Assert.AreEqual(0, _combat.LivingEnemyCount);
                    Quaternion shot = post.Flash.transform.rotation;
                    Assert.Less(post.Flash.transform.right.y, 0f);
                    Assert.Greater(Quaternion.Angle(idle, shot), 5f);
                    if (state == WaveState.Victory) yield return Capture(camera, $"FinalShot-{post.SlotId}");
                    bool sawSmoke = false;
                    yield return WaitFor(() =>
                    {
                        if (!post.Flash.enabled) return true;
                        sawSmoke |= post.Flash.sprite.name == "Smoke";
                        Assert.Less(Quaternion.Angle(shot, post.Hero.Muzzle.rotation), .1f,
                            $"{post.DefenderId} lost aim during {post.Flash.sprite.name} ({state}).");
                        return false;
                    });
                    Assert.IsTrue(sawSmoke);
                    Assert.AreEqual(state, _wave.State);
                    // Both defenders breathe through a small arc at rest.
                    Assert.Less(Quaternion.Angle(idle, post.Hero.Muzzle.rotation), 1.5f);
                    if (slide && state == WaveState.Victory)
                    {
                        // Returning to idle after the last kill must let the action cycle.
                        yield return WaitFor(() => slideRest - slide.localPosition.x > .04f);
                        yield return WaitFor(() => Mathf.Abs(slideRest - slide.localPosition.x) < .0001f);
                    }
                }
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator VacantPost_CannotAttack()
        {
            SavePosts(null, null);
            yield return LoadScene();
            Assert.IsFalse(_wave.TryStartWave());
            // Exercise the combat component separately even though the campaign blocks an unstaffed start.
            _combat.BeginWave(_wave.CurrentWave);
            yield return WaitFor(() =>
            {
                Assert.That(_groundFlash.enabled || _upstairsFlash.enabled, Is.False);
                return _combat.Barricade.CurrentHealth < _combat.Barricade.MaxHealth;
            });
            Assert.That(_wave.Balance, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AssignedDefender_RestoresCorrectPostAfterReload()
        {
            SavePosts("defender-02", "starter");
            yield return LoadScene();
            yield return SceneManager.UnloadSceneAsync(_scene);
            yield return LoadScene();

            // Rahman (36) + Arash (10) = 46 so both defenders fire and combine for the kill.
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_enemyHealth").intValue = 46;
            settings.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(_combat.Posts.Single(p => p.SlotId == "front-1").DefenderId, Is.EqualTo("defender-02"));
            Assert.That(_combat.Posts.Single(p => p.SlotId == "front-2").DefenderId, Is.EqualTo("starter"));
            Assert.That(_wave.TryStartWave(), Is.True);
            yield return WaitFor(() => _groundFlash.enabled && _upstairsFlash.enabled);
            Assert.That(_upstairsFlash.transform.position.y, Is.GreaterThan(_groundFlash.transform.position.y));
            Assert.That(_combat.LivingEnemyCount, Is.Zero);
            Assert.That(_wave.Balance, Is.EqualTo(20));
        }

        [UnityTest]
        public IEnumerator OlderUpperPostAssignmentRemainsStaffedWithoutRewritingSave()
        {
            SavePosts("starter", null, "defender-02");
            var store = new ProgressStore(_directory);
            byte[] original = File.ReadAllBytes(store.SavePath);
            yield return LoadScene();
            Assert.That(_wave.StatusText, Does.Not.Contain("returned to roster"));
            Assert.IsTrue(_wave.HasHiredFloor2Defender);
            Assert.IsTrue(_wave.HasUsableBalcony("front-3"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.SavePath));
            Assert.IsFalse(_wave.TryAssignFloor2Defender());
            Assert.AreEqual("defender-02", _combat.Posts.Single(p => p.SlotId == "front-3").DefenderId);
            Assert.AreEqual(ProgressLoadStatus.Loaded, store.Load(out var saved));
            Assert.AreEqual("defender-02", saved.Slots.Single(s => s.Id == "front-3").Defender);
        }

        [UnityTest]
        public IEnumerator AllFourPostsCanFireAtTheBarricadeDuringOneWave()
        {
            SavePosts("starter", "defender-02", clearUpperBalconies: true);
            yield return LoadScene();
            CollectionAssert.AreEquivalent(new[] { "front-1", "front-2", "front-3", "front-4" },
                _combat.Posts.Select(p => p.SlotId));
            using var controller = new SerializedObject(_wave);
            var catalog = (Shelter.ShelterPresentationCatalog)controller.FindProperty("_presentation").objectReferenceValue;
            // Fill the two additional posts with test recruits without adding them to the campaign roster.
            foreach (var post in _combat.Posts.Where(p => !p.Occupied))
            {
                Assert.IsTrue(_wave.HasUsableBalcony(post.SlotId));
                string id = "test-" + post.SlotId;
                typeof(DefenderPost).GetMethod("Assign", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(post, new object[] { id, catalog.DefenderPrefab(id) });
                Assert.IsInstanceOf<Heroes.Hero02Presentation>(post.Hero);
            }

            var starter = _combat.Posts.Single(p => p.DefenderId == "starter");
            Assert.AreEqual("ArashDefenderPresentation", starter.Hero.GetType().Name);
            using var settings = new SerializedObject(_combat);
            // Arash (10) + Rahman (36) + 2 fallback recruits (10 + 10) = 66.
            settings.FindProperty("_enemyHealth").intValue = 66;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => _combat.Posts.All(p => p.Flash.enabled));
            Assert.AreEqual(0, _combat.LivingEnemyCount);
            Assert.AreEqual(20, _wave.Balance);
            Assert.That(Vector3.Distance(starter.Flash.transform.position, starter.Hero.Muzzle.position),
                Is.LessThan(0.046f));
            Assert.Less(_combat.Posts.Single(p => p.SlotId == "front-4").Flash.transform.right.y, -0.7f);
            yield return WaitFor(() =>
            {
                bool visible = false;
                foreach (var post in _combat.Posts)
                {
                    if (!post.Flash.enabled) continue;
                    visible = true;
                    Assert.Less(Quaternion.Angle(post.Flash.transform.rotation, post.Hero.Muzzle.rotation),
                        .1f, $"{post.DefenderId} lost the shot direction at {post.SlotId}.");
                }
                return !visible;
            });
        }

        [UnityTest]
        public IEnumerator UnstaffedSaveCanRestoreItsStartingPostAndPersistBeforeLaunch()
        {
            SavePosts(null, null);
            yield return LoadScene();
            Assert.IsFalse(_wave.CanStartWave);
            Assert.IsTrue(_wave.TryRestoreStartingDefender());
            Assert.IsTrue(_wave.CanStartWave);
            Assert.IsFalse(_wave.TryRestoreStartingDefender());
            Assert.AreEqual(ProgressLoadStatus.Loaded, new ProgressStore(_directory).Load(out var restored));
            Assert.AreEqual(_combat.Posts.Single(p => p.SlotId == "front-1").DefenderId, restored.Slots.Single(s => s.Id == "front-1").Defender);
            Assert.IsTrue(_wave.TryStartWave());
            _combat.Stop();
        }

        [UnityTest]
        public IEnumerator BarricadeTiersKeepStreetScaleCableAndWalkerClearance()
        {
            yield return LoadScene();
            var gate = _combat.Barricade.GetComponent<Shelter.BarricadePresentation>();
            var cable = gate.GetComponentInChildren<LineRenderer>();
            var drum = _wave.Shell.transform.Find("Winch drum");
            var shackle = gate.transform.Find("Shackle");
            Assert.AreEqual(2, cable.positionCount);
            Assert.IsTrue(cable.useWorldSpace);
            float[] widths = { .714f, .946f, 1.441f, 1.263f, 1.2f };
            for (int tier = widths.Length; tier >= 1; tier--)
            {
                gate.SetTier(tier);
                var art = gate.Visual;
                var bounds = art.bounds;
                var source = art.sprite.rect;
                Assert.That(bounds.size.x, Is.EqualTo(widths[tier - 1]).Within(.005f));
                Assert.That(bounds.size.y, Is.InRange(1.45f, 1.60f));
                Assert.That(bounds.size.x / bounds.size.y, Is.EqualTo(source.width / source.height).Within(.001f));
                Assert.That(bounds.min.y, Is.EqualTo(_combat.AttackSlots[0].position.y).Within(.001f));
                foreach (var slot in _combat.AttackSlots)
                    Assert.That(slot.position.x - bounds.max.x, Is.InRange(.50f, .75f));
                Assert.That(cable.GetPosition(0), Is.EqualTo(drum.position));
                Assert.That(cable.GetPosition(1), Is.EqualTo(shackle.position));
                Assert.That(shackle.position.x - bounds.min.x, Is.InRange(.08f, .30f));
            }

            using var settings = new SerializedObject(_combat);
            // Keep all three Walkers alive through Arash's opening 3-round burst (30 dmg) during the 30s cooldown.
            settings.FindProperty("_enemyHealth").intValue = 40;
            settings.FindProperty("_enemyCount").intValue = 3;
            settings.FindProperty("_spawnInterval").floatValue = .08f;
            settings.FindProperty("_spawnX").floatValue = 2.5f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => _combat.GetComponentsInChildren<Enemies.ZombieMovement>()
                .Count(m => m.HasArrived) == 3);
            var walkers = _combat.GetComponentsInChildren<Enemies.ZombieMovement>();
            foreach (var slot in _combat.AttackSlots)
                Assert.AreEqual(1, walkers.Count(w => Vector2.Distance(w.transform.position, slot.position) < .001f));
            var camera = _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>()).Single();
            yield return Capture(camera, "Barricade");
        }

        [UnityTest]
        public IEnumerator WalkerHandsMeetEachKajBarricadeOnTheDamageTickWithoutMovingTheAttackSlots()
        {
            yield return LoadScene();
            var barricade = _combat.Barricade;
            var gate = barricade.GetComponent<Shelter.BarricadePresentation>();
            var authored = _combat.Campaign;
            var campaign = ScriptableObject.CreateInstance<WaveCampaign>();
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            float previousDelta = Time.captureDeltaTime;
            var pixels = new Texture2D(2, 2);
            try
            {
                // Use a single Walker group, independent of the current campaign roster.
                using var groups = new SerializedObject(wave);
                var spawns = groups.FindProperty("_groups");
                spawns.arraySize = 1;
                var spawn = spawns.GetArrayElementAtIndex(0);
                spawn.FindPropertyRelative("_enemy").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Enemies.EnemyDefinition>("Assets/Features/Enemies/Walker/Walker.asset");
                spawn.FindPropertyRelative("_count").intValue = 3;
                spawn.FindPropertyRelative("_speedOverride").floatValue = 2.3f;
                spawn.FindPropertyRelative("_interval").floatValue = 0f;
                groups.ApplyModifiedPropertiesWithoutUndo();
                using var waves = new SerializedObject(campaign);
                var definitions = waves.FindProperty("_waves");
                definitions.arraySize = 1;
                definitions.GetArrayElementAtIndex(0).objectReferenceValue = wave;
                waves.ApplyModifiedPropertiesWithoutUndo();

                using var settings = new SerializedObject(_combat);
                settings.FindProperty("_campaign").objectReferenceValue = campaign;
                settings.FindProperty("_defenderEnabled").boolValue = false;
                settings.FindProperty("_enemyAttackInterval").floatValue = .75f;
                int damage = settings.FindProperty("_enemyDamage").intValue;
                settings.ApplyModifiedPropertiesWithoutUndo();

                // From the center spawn all three slots are within one movement tick.
                Time.captureFramerate = 8;
                Assert.IsTrue(_wave.TryStartWave());
                yield return WaitFor(() => _combat.LivingEnemyCount == 3);
                var walkers = _combat.GetComponentsInChildren<Enemies.WalkerPresentation>();
                for (int tier = 1; tier <= 5; tier++)
                {
                    gate.SetTier(tier);
                    var sprite = gate.Visual.sprite;
                    Assert.IsTrue(pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))));
                    int health = barricade.CurrentHealth;
                    yield return WaitFor(() => barricade.CurrentHealth < health);
                    Assert.AreEqual(health - 3 * damage, barricade.CurrentHealth);

                    for (int slot = 0; slot < _combat.AttackSlots.Count; slot++)
                    {
                        Vector3 stop = _combat.AttackSlots[slot].position;
                        var walker = walkers.Single(w => Vector3.Distance(w.transform.position, stop) < .001f);
                        var visual = walker.Visual;
                        Assert.AreEqual("walker_attack_05", visual.sprite.name);
                        Assert.IsTrue(visual.flipX);
                        // The leading fingertip is at (586, 217) from the PNG's top left.
                        Vector2 hand = new Vector2(586, visual.sprite.rect.height - 217) - visual.sprite.pivot;
                        hand.x = -hand.x;
                        Vector3 worldHand = visual.transform.TransformPoint(hand / visual.sprite.pixelsPerUnit);
                        string context = $"Tier {tier}, slot {slot}";
                        Assert.That(worldHand.x, Is.EqualTo(gate.StrikeX(slot)).Within(.001f), context);
                        Assert.That(visual.transform.position.y, Is.EqualTo(stop.y).Within(.001f), context);

                        Vector2 contact = gate.Visual.transform.InverseTransformPoint(worldHand);
                        contact = contact * sprite.pixelsPerUnit + sprite.pivot;
                        int row = Mathf.RoundToInt(contact.y);
                        int edge = pixels.width - 1;
                        while (edge >= 0 && pixels.GetPixel(edge, row).a < .5f)
                            edge--;
                        Assert.That(contact.x, Is.EqualTo(edge).Within(8f), context);
                    }
                }
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
                _combat.Stop();
                using var settings = new SerializedObject(_combat);
                settings.FindProperty("_campaign").objectReferenceValue = authored;
                settings.ApplyModifiedPropertiesWithoutUndo();
                UnityEngine.Object.Destroy(campaign);
                UnityEngine.Object.Destroy(wave);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        [UnityTest]
        public IEnumerator ShotgunKnockbackPushesAttackerBackDelaysStrikeAndClampsToSpawnX()
        {
            SavePosts("defender-02", null);
            yield return LoadScene();

            var post = _combat.Posts.Single(p => p.SlotId == "front-1");
            float slotX = _combat.AttackSlots[0].position.x;
            float spawnX = slotX + 1.0f;
            using (var settings = new SerializedObject(_combat))
            {
                settings.FindProperty("_spawnX").floatValue = spawnX;
                settings.FindProperty("_waveTwoEnemyCount").intValue = 1;
                settings.FindProperty("_enemyHealth").intValue = 100;
                settings.FindProperty("_defenderEnabled").boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() =>
                _combat.GetComponentsInChildren<Enemies.ZombieMovement>().Any(m => m.HasArrived));
            var walker = _combat.GetComponentsInChildren<Enemies.ZombieMovement>().Single();
            float arrivedX = walker.transform.position.x;

            using (var settings = new SerializedObject(_combat))
            {
                settings.FindProperty("_defenderEnabled").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            yield return WaitFor(() => post.Flash.enabled);
            Assert.That(walker.transform.position.x - arrivedX, Is.EqualTo(0.45f).Within(0.02f));
            Assert.That(walker.HasArrived, Is.False);

            // Clamping check: knockback never pushes past _spawnX.
            walker.ApplyKnockback(5f, spawnX);
            Assert.That(walker.transform.position.x, Is.EqualTo(spawnX).Within(0.001f));
            Assert.That(walker.HasArrived, Is.False);
        }

        [UnityTest]
        public IEnumerator PassThroughOffKeepsRunnerBehindSlowWalkerUntilTheBarricade()
        {
            GameplaySettings.ZombiePassThrough = false;
            yield return LoadScene();
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_defenderEnabled").boolValue = false;
            settings.FindProperty("_enemyCount").intValue = 2;
            settings.FindProperty("_spawnInterval").floatValue = 0f;
            float spawnX = _combat.AttackSlots.Max(a => a.position.x) + 4f;
            settings.FindProperty("_spawnX").floatValue = spawnX;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => _combat.LivingEnemyCount == 2);
            var walkers = _combat.GetComponentsInChildren<Enemies.ZombieMovement>();
            var speed = typeof(Enemies.ZombieMovement).GetProperty(nameof(Enemies.ZombieMovement.MoveSpeed));
            speed.SetValue(walkers[0], 1.5f);
            speed.SetValue(walkers[1], 8f);
            yield return WaitFor(() => walkers[0].transform.position.x < spawnX - 1.5f);
            Assert.IsFalse(walkers[0].HasArrived);
            Assert.GreaterOrEqual(walkers[1].transform.position.x - walkers[0].transform.position.x, .739f);
            yield return WaitFor(() => walkers.All(w => w.HasArrived));
        }

        [UnityTest]
        public IEnumerator PassThroughOffReservesThreeSlotsAndPromotesTheFirstWaitingWalker()
        {
            Assert.IsTrue(GameplaySettings.ZombiePassThrough);
            GameplaySettings.ZombiePassThrough = false;
            Assert.AreEqual(0, PlayerPrefs.GetInt(GameplaySettings.ZombiePassThroughKey, -1));
            yield return LoadScene();
            using var settings = new SerializedObject(_combat);
            float rear = _combat.AttackSlots.Max(a => a.position.x);
            settings.FindProperty("_defenderEnabled").boolValue = false;
            settings.FindProperty("_enemyCount").intValue = 5;
            settings.FindProperty("_enemyHealth").intValue = 1;
            settings.FindProperty("_spawnInterval").floatValue = 0f;
            settings.FindProperty("_spawnX").floatValue = rear + 2f;
            settings.FindProperty("_enemyAttackInterval").floatValue = 30f;
            int damage = settings.FindProperty("_enemyDamage").intValue;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(_wave.TryStartWave());
            GameplaySettings.ZombiePassThrough = true; // Applies on the next start.
            yield return WaitFor(() => _combat.LivingEnemyCount == 5);
            var walkers = _combat.GetComponentsInChildren<Enemies.ZombieMovement>();
            yield return WaitFor(() => walkers.All(w => w.HasArrived));
            yield return null;

            var gate = _combat.Barricade;
            Assert.AreEqual(3 * damage, gate.MaxHealth - gate.CurrentHealth);
            Assert.That(walkers[3].transform.position.x, Is.EqualTo(rear + .74f).Within(.001f));
            Assert.That(walkers[4].transform.position.x, Is.EqualTo(rear + 1.48f).Within(.001f));

            settings.FindProperty("_defenderEnabled").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            yield return WaitFor(() => _combat.LivingEnemyCount == 4);
            settings.FindProperty("_defenderEnabled").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var vacancy = walkers.Take(3).Single(w => !w.enabled).transform.position;
            yield return WaitFor(() => walkers[3].HasArrived && walkers[4].HasArrived);
            yield return null;
            Assert.That(Vector2.Distance(walkers[3].transform.position, vacancy), Is.LessThan(.001f));
            Assert.That(walkers[4].transform.position.x, Is.EqualTo(rear + .74f).Within(.001f));
            Assert.AreEqual(4 * damage, gate.MaxHealth - gate.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator TenWalkersShareThreeAnchorsAndEachDamageTheBarricade()
        {
            GameplaySettings.ShowHealthBars = true;
            yield return LoadScene();
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_defenderEnabled").boolValue = false;
            settings.FindProperty("_enemyCount").intValue = 10;
            settings.FindProperty("_spawnInterval").floatValue = 0f;
            settings.FindProperty("_spawnX").floatValue = _combat.AttackSlots.Max(a => a.position.x) + 1f;
            // Count only the first strike, even if the anchors are reached on different frames.
            settings.FindProperty("_enemyAttackInterval").floatValue = 30f;
            int damage = settings.FindProperty("_enemyDamage").intValue;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => _combat.LivingEnemyCount == 10);
            var walkers = _combat.GetComponentsInChildren<Enemies.ZombieMovement>();
            yield return WaitFor(() => walkers.All(w => w.HasArrived));
            yield return null; // Combat applies strikes in LateUpdate after movement.

            var gate = _combat.Barricade;
            Assert.AreEqual(10 * damage, gate.MaxHealth - gate.CurrentHealth);
            CollectionAssert.AreEqual(new[] { 4, 3, 3 }, _combat.AttackSlots.Select(anchor =>
                walkers.Count(w => Vector2.Distance(w.transform.position, anchor.position) < .001f)));

            var bars = walkers.Select(w => w.transform.Find("Health bar")).ToArray();
            Assert.AreEqual(10, bars.Count(bar => bar.gameObject.activeInHierarchy));
            var tracks = bars.Select(bar => bar.Find("Track").GetComponent<SpriteRenderer>().bounds)
                .OrderBy(bounds => bounds.min.y).ToArray();
            for (int i = 1; i < tracks.Length; i++)
                Assert.Greater(tracks[i].min.y, tracks[i - 1].max.y);

            var highest = bars.OrderByDescending(bar => bar.localPosition.y).First();
            float baseHeight = bars.Min(bar => bar.localPosition.y);
            highest.parent.GetComponent<Enemies.ZombieMovement>().ApplyKnockback(1f, highest.position.x + 2f);
            yield return null;
            Assert.That(highest.localPosition.y, Is.EqualTo(baseHeight).Within(.001f));
        }

        [UnityTest]
        public IEnumerator LivePostAndCommanderRespondToFourAttackers()
        {
            yield return VerifyLane(false);
        }

        [UnityTest]
        public IEnumerator FourthFloorCanReachTheFrontRow()
        {
            SavePosts(null, null, clearUpperBalconies: true, fourth: "starter");
            yield return VerifyLane(true);
        }

        private IEnumerator VerifyLane(bool upper)
        {
            yield return LoadScene();
            var post = _combat.Posts.Single(p => p.Occupied);
            var camera = _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>()).Single();
            var commander = _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Heroes.CommanderPresentation>())
                .Single().GetComponent<SpriteRenderer>();
            Assert.IsFalse(_wave.TryEmergencyRepair());
            StringAssert.StartsWith("mina_command_idle", commander.sprite.name);
            if (!upper) yield return Capture(camera, "Shelter");
            using var settings = new SerializedObject(_combat);
            settings.FindProperty("_enemyHealth").intValue = 50;
            settings.FindProperty("_enemyCount").intValue = 4;
            settings.FindProperty("_waveTwoEnemyCount").intValue = 4;
            settings.FindProperty("_spawnInterval").floatValue = .08f;
            settings.FindProperty("_spawnX").floatValue = _combat.AttackSlots.Max(a => a.position.x) + 1.5f;
            settings.FindProperty("_defenderAttackInterval").floatValue = .45f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(_wave.TryStartWave());
            yield return WaitFor(() => _combat.GetComponentsInChildren<Enemies.ZombieMovement>()
                .Count(m => m.HasArrived) == 4 && post.Flash.enabled);
            var walkers = _combat.GetComponentsInChildren<Enemies.ZombieMovement>();
            var positions = walkers.ToDictionary(w => w, w => w.transform.position);
            foreach (var target in _combat.AttackSlots)
            {
                Assert.IsTrue(walkers.Any(w => Vector2.Distance(w.transform.position, target.position) < .001f));
                var aim = (Vector2)target.position + _combat.AimOffset;
                Assert.That(Vector2.Distance(post.ShotOrigin, aim), Is.LessThanOrEqualTo(_combat.Range),
                    $"The occupied post must reach the {target.name} attacker.");
            }
            Assert.IsTrue(_wave.TryEmergencyRepair());
            Assert.AreEqual("mina_command_radio_01", commander.sprite.name);
            if (upper)
                Assert.That(post.Flash.transform.right.y, Is.InRange(-.9f, -.75f));
            yield return Capture(camera, upper ? "Floor4" : "Repair");
            yield return WaitFor(() => _combat.LivingEnemyCount == 3);
            yield return new WaitForSeconds(.35f);
            yield return Capture(camera, upper ? "UpperDeath" : "Death");
            foreach (var survivor in walkers.Where(w => w && w.enabled))
            {
                Assert.IsTrue(survivor.HasArrived);
                Assert.AreEqual(positions[survivor], survivor.transform.position);
            }
        }

        private static IEnumerator Capture(Camera camera, string label)
        {
            var directory = Environment.GetEnvironmentVariable("SURVIVE_CAPTURE_PATH");
            if (string.IsNullOrEmpty(directory)) yield break;
            Directory.CreateDirectory(directory);
            foreach (int width in new[] { 1280, 1600 })
            {
                var old = camera.targetTexture;
                var active = RenderTexture.active;
                var rt = RenderTexture.GetTemporary(width, 720, 24);
                var pixels = new Texture2D(width, 720, TextureFormat.RGB24, false);
                try
                {
                    camera.targetTexture = rt;
                    // KajFraming updates the camera for the render target's aspect in Update.
                    yield return null;
                    camera.Render();
                    RenderTexture.active = rt;
                    pixels.ReadPixels(new Rect(0, 0, width, 720), 0, 0);
                    File.WriteAllBytes(Path.Combine(directory, $"{label}-{width}.png"), pixels.EncodeToPNG());
                }
                finally
                {
                    camera.targetTexture = old;
                    RenderTexture.active = active;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.Destroy(pixels);
                }
            }
        }

        private void SavePosts(string ground, string upstairs, string third = null, bool clearUpperBalconies = false, string fourth = null)
        {
            var slots = new[]
            {
                new SlotSnapshot("front-1", true, "command", "mina", ground),
                new SlotSnapshot("front-2", true, defender: upstairs),
                new SlotSnapshot("front-3", third != null || clearUpperBalconies, defender: third),
                new SlotSnapshot("front-4", clearUpperBalconies, defender: fourth)
            };
            new ProgressStore(_directory).Save(new ProgressSnapshot(0, clearUpperBalconies ? 4 : 2, "kaj-relief-base", slots,
                new[] { "mina", "starter", "defender-02" }, new[] { "command", "workshop", "armory" },
                Array.Empty<string>(), Array.Empty<string>()));
        }

        private IEnumerator LoadScene()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            var roots = _scene.GetRootGameObjects();
            _combat = roots.SelectMany(root => root.GetComponentsInChildren<FirstWaveCombat>()).Single();
            _wave = roots.SelectMany(root => root.GetComponentsInChildren<FirstWaveController>()).Single();
            using var timing = new SerializedObject(_wave);
            timing.FindProperty("_waveWarningSeconds").floatValue = 0;
            timing.ApplyModifiedPropertiesWithoutUndo();

            using var settings = new SerializedObject(_combat);
            _groundFlash = _combat.Posts.Single(p => p.SlotId == "front-1").Flash;
            var upstairs = _combat.Posts.Single(p => p.SlotId == "front-2");
            _upstairsFlash = upstairs.Flash;
            _upstairsMuzzle = upstairs.Hero?.Muzzle;
            foreach (var post in _combat.Posts)
                Assert.AreEqual(post.DefenderId != null, post.Hero?.Muzzle.gameObject.activeInHierarchy ?? false);

            Assert.AreEqual(3, _combat.AttackSlots.Count);
            float dps = settings.FindProperty("_enemyDamage").intValue / settings.FindProperty("_enemyAttackInterval").floatValue;
            Assert.That(dps, Is.InRange(4.5f, 5f));

            // Spawn within both ranges. Each occupied post can deliver one hit before the next spawn.
            settings.FindProperty("_spawnX").floatValue = _combat.AttackSlots[0].position.x;
            settings.FindProperty("_enemyHealth").intValue = 20;
            settings.FindProperty("_defenderAttackInterval").floatValue = 30f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!ready())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Post combat timed out.");
                yield return null;
            }
        }
    }
}
#endif
