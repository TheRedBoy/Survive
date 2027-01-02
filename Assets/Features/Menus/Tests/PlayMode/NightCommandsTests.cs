#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Survive.Enemies;
using Survive.Heroes;
using Survive.Persistence;
using Survive.Waves;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Menus.Tests
{
    public sealed class NightCommandsTests
    {
        private IsolatedShelterSave _save;
        private KajDesk _desk;
        private FirstWaveController _game;
        private NightCommands _commands;
        private int? _previousBars;
        private int? _previousNumbers;
        private FirstWaveCombat Combat => _game.Combat;
        private Vector2 Defender => Combat.Posts[0].ShotOrigin;

        [UnitySetUp]
        public IEnumerator Open()
        {
            _previousBars = ReadSetting(GameplaySettings.HealthBarsKey);
            _previousNumbers = ReadSetting(GameplaySettings.DamageNumbersKey);
            _save = new IsolatedShelterSave();
            _save.Store.Save(new ProgressSnapshot(120, 1, new[] { "floor-2" }));
            yield return SceneManager.LoadSceneAsync("ShelterDefense");
            yield return null;
            _desk = Object.FindObjectOfType<KajDesk>();
            _game = _desk.Game;
            // Command tests issue orders immediately. WaveAnnouncementTests covers the live delay.
            using var timing = new SerializedObject(_game);
            timing.FindProperty("_waveWarningSeconds").floatValue = 0;
            timing.ApplyModifiedPropertiesWithoutUndo();
            _commands = _desk.GetComponent<NightCommands>();
            Assert.IsNotNull(_commands);
            var canvas = _desk.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _desk.World;
            canvas.planeDistance = 1;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.timeScale = 1;
            RestoreSetting(GameplaySettings.HealthBarsKey, _previousBars);
            RestoreSetting(GameplaySettings.DamageNumbersKey, _previousNumbers);
            PlayerPrefs.Save();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            _save.Dispose();
        }

        private static int? ReadSetting(string key) =>
            PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;

        private static void RestoreSetting(string key, int? previous)
        {
            if (previous.HasValue) PlayerPrefs.SetInt(key, previous.Value);
            else PlayerPrefs.DeleteKey(key);
        }

        private void StartWave(int count, float spawn, int health)
        {
            using var config = new SerializedObject(Combat);
            config.FindProperty("_enemyCount").intValue = count;
            config.FindProperty("_spawnInterval").floatValue = .24f;
            config.FindProperty("_spawnX").floatValue = spawn;
            config.FindProperty("_enemyHealth").intValue = health;
            config.ApplyModifiedPropertiesWithoutUndo();
            _desk.Launch.Button.onClick.Invoke();
            Assert.AreEqual(WaveState.Active, _game.State);
        }

        private void TapWorld(Vector2 position)
        {
            Canvas.ForceUpdateCanvases();
            _desk.World.Render();
            var e = new PointerEventData(EventSystem.current) { position = _desk.World.WorldToScreenPoint(position) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            var street = GameObject.Find("Street input").GetComponent<UnityEngine.UI.Image>();
            Assert.IsTrue(street.raycastTarget && street.Raycast(e.position, _desk.World));
            Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint(street.rectTransform, e.position, _desk.World));
            // uGUI rejects all displays when the batch Editor has no active Game view.
            if (Display.activeEditorGameViewTarget == _desk.World.targetDisplay)
                Assert.IsNotEmpty(hits, $"Display {Display.RelativeMouseAt(e.position)}, target {Display.activeEditorGameViewTarget}");
            var surface = hits.Count == 0 ? street.gameObject : hits[0].gameObject;
            var target = ExecuteEvents.ExecuteHierarchy(surface, e, ExecuteEvents.pointerClickHandler);
            Assert.AreSame(_commands.gameObject, target, surface.name);
        }

        [UnityTest]
        public IEnumerator WalkerHealthUsesSpawnHealthAndHidesOnTheLethalShot()
        {
            GameplaySettings.ShowHealthBars = true;
            GameplaySettings.ShowDamageNumbers = false;
            using var config = new SerializedObject(Combat);
            config.FindProperty("_defenderEnabled").boolValue = false;
            config.FindProperty("_defenderDamage").intValue = 10;
            config.ApplyModifiedPropertiesWithoutUndo();
            StartWave(1, 4, 37);
            yield return null;

            var walker = Combat.GetComponentInChildren<ZombieMovement>();
            var bar = walker.transform.Find("Health bar");
            Assert.IsTrue(bar.gameObject.activeInHierarchy);
            var fill = bar.Find("Fill").GetComponent<SpriteRenderer>();
            var trail = bar.Find("Damage").GetComponent<SpriteRenderer>();
            var full = fill.bounds;
            Assert.That(full.size.x, Is.InRange(.33f, .4f));
            Assert.Greater(full.min.y, walker.transform.position.y + 1.11f);
            Assert.IsFalse(trail.enabled);

            config.Update();
            config.FindProperty("_defenderEnabled").boolValue = true;
            config.ApplyModifiedPropertiesWithoutUndo();
            float deadline = Time.time + 8;
            while (!trail.enabled)
            {
                Assert.Less(Time.time, deadline);
                yield return null;
            }
            Assert.Greater(trail.bounds.size.x, fill.bounds.size.x);
            while (trail.enabled || Combat.Posts[0].Weapon.BurstRemaining > 0)
            {
                Assert.Less(Time.time, deadline);
                yield return null;
            }
            Assert.AreEqual(7f / 37, fill.bounds.size.x / full.size.x, .001f);
            Assert.AreEqual(bar.position.x - full.extents.x, fill.bounds.min.x, .001f);
            bool hiddenAtKill = false;
            Combat.EnemyKilled += _ => hiddenAtKill = !bar.gameObject.activeInHierarchy;
            while (Combat.LivingEnemyCount > 0)
            {
                Assert.Less(Time.time, deadline);
                yield return null;
            }
            Assert.IsTrue(hiddenAtKill);
            Assert.IsNull(GameObject.Find("Damage number"));
        }

        [UnityTest]
        public IEnumerator DamageWithoutBarsShowsLethalLossThenFadesInGameTime()
        {
            GameplaySettings.ShowHealthBars = false;
            GameplaySettings.ShowDamageNumbers = true;
            StartWave(1, 4, 3);
            GameplaySettings.ShowHealthBars = true;
            GameplaySettings.ShowDamageNumbers = false;
            float deadline = Time.time + 8;
            while (!GameObject.Find("Damage number"))
            {
                Assert.Less(Time.time, deadline);
                yield return null;
            }

            var walker = Combat.GetComponentInChildren<ZombieMovement>();
            Assert.IsNotNull(walker);
            Assert.IsNull(walker.transform.Find("Health bar"));
            Assert.AreEqual(0, Combat.LivingEnemyCount);
            var hit = GameObject.Find("Damage number").GetComponent<TextMeshPro>();
            Assert.AreEqual("3", hit.text);
            Time.timeScale = 0;
            yield return null;
            Vector3 start = hit.transform.position;
            yield return null;
            Assert.AreEqual(start, hit.transform.position);
            Time.timeScale = 1;
            yield return new WaitForSeconds(.15f);
            Assert.Greater(hit.transform.position.y, start.y);
            yield return new WaitForSeconds(.7f);
            Assert.IsFalse(hit.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator SpotlightCombinesTicksPerWalkerAndRetryClearsNumbers()
        {
            GameplaySettings.ShowDamageNumbers = true;
            using var config = new SerializedObject(Combat);
            config.FindProperty("_defenderEnabled").boolValue = false;
            config.ApplyModifiedPropertiesWithoutUndo();
            StartWave(2, 4, 100);
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(Combat.Abilities.TrySpotlight(4, 1, 1, 2, 5, 0, 10));
            Combat.ApplySpotlightDamage(.1f);
            Combat.ApplySpotlightDamage(.2f);
            var pool = GameObject.Find("Damage numbers");
            var hits = pool.GetComponentsInChildren<TextMeshPro>();
            Assert.AreEqual(2, hits.Length);
            foreach (var hit in hits) Assert.AreEqual("3", hit.text);
            Assert.AreNotEqual(hits[0].transform.position, hits[1].transform.position);
            Combat.Barricade.TakeDamage(int.MaxValue);
            yield return null;
            yield return null;
            StartWave(1, 4, 100);
            Assert.IsEmpty(pool.GetComponentsInChildren<TextMeshPro>());
        }

        [UnityTest]
        public IEnumerator ClearAndBlockedShotsUseTheSameImpactAsCombat()
        {
            StartWave(4, 4.5f, 500);
            yield return new WaitForSeconds(1.25f);
            TapWorld(Defender);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(.4f, Time.timeScale, .001f);
            var ray = GameObject.Find("Sightline").GetComponent<LineRenderer>();
            var marker = GameObject.Find("First impact").GetComponent<LineRenderer>();
            Assert.IsTrue(ray.enabled);
            Assert.Greater(ray.startColor.g, ray.startColor.r);
            Assert.IsFalse(marker.enabled);
            yield return Capture("Clear");
            _commands.Tap(Combat.EnemyAim(3));
            Assert.IsTrue(Combat.Posts[0].ManualTargetId.HasValue);
            Assert.AreEqual(1, Time.timeScale);
            _commands.Tap(Defender);
            yield return new WaitForSecondsRealtime(.21f);
            Assert.IsTrue(Combat.TrySightline(0, out _, out _, out var hit, out bool blocked));
            Assert.IsTrue(blocked);
            Assert.Greater(ray.startColor.r, ray.startColor.g);
            Assert.IsTrue(marker.enabled);
            Assert.AreEqual(hit.ImpactX, marker.GetPosition(2).x + .12f, .08f);
            yield return Capture("Blocked");
            _commands.Tap(Defender);
            Assert.IsFalse(Combat.Posts[0].ManualTargetId.HasValue);
            Assert.AreEqual(1, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator SelectionResetsOnSkyPauseDefeatAndDestroy()
        {
            StartWave(1, 5, 500);
            yield return new WaitForSeconds(.4f);
            for (int step = 0; step < 3; step++)
            {
                _commands.Tap(Defender);
                yield return new WaitForSecondsRealtime(.2f);
                Assert.AreEqual(.4f, Time.timeScale, .001f);
                if (step == 0) _commands.Tap(new Vector2(3, 3));
                if (step == 1) _commands.SendMessage("OnApplicationPause", true);
                if (step == 2) Combat.Barricade.TakeDamage(int.MaxValue);
                yield return null;
                yield return null;
                Assert.AreEqual(1f, Time.timeScale);
            }
            Assert.AreEqual(WaveState.Defeat, _game.State);
            StartWave(1, 6, 500);
            _commands.Tap(Defender);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(.4f, Time.timeScale, .001f);
            Object.Destroy(_commands);
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator InputCanCancelAndMoveALockedDefenderToAnEmptyBalcony()
        {
            StartWave(1, 4, 500);
            yield return new WaitForSeconds(.7f);
            TapWorld(Defender);
            yield return new WaitForSecondsRealtime(.2f);
            GameObject.Find("Cancel command").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(-1, _commands.SelectedFloor);
            TapWorld(Defender);
            TapWorld(Combat.EnemyAim(0));
            int? target = Combat.Posts[0].ManualTargetId;
            Assert.IsTrue(target.HasValue);
            TapWorld(Defender);
            int power = _game.CurrentPower;
            TapWorld(_game.RoomBounds(1).center);
            Assert.AreEqual(power, _game.CurrentPower);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(Combat.Posts[1].InTransit);
            Assert.IsFalse(Combat.Posts[0].Occupied);
            yield return new WaitForSeconds(1.6f);
            Assert.IsFalse(Combat.Posts[1].InTransit);
            Assert.AreEqual(target, Combat.Posts[1].ManualTargetId);
            Assert.AreEqual("starter", _game.Shelter.GetSlot("front-1").DefenderId);
        }

        [UnityTest]
        public IEnumerator VictoryRestoresClock()
        {
            StartWave(1, 5, 1);
            _commands.Tap(Defender);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(.4f, Time.timeScale, .001f);
            float deadline = Time.realtimeSinceStartup + 10;
            while (_game.State == WaveState.Active)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline);
                yield return null;
            }
            yield return null;
            Assert.AreEqual(WaveState.Victory, _game.State);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator StreetLightSlowsApproachingWalkerAndCallsMina([ValueSource(nameof(Modes))] bool drag)
        {
            GameplaySettings.ShowHealthBars = true;
            using var config = new SerializedObject(Combat);
            config.FindProperty("_defenderEnabled").boolValue = false;
            config.ApplyModifiedPropertiesWithoutUndo();
            var campaign = Combat.Campaign;
            // Charge enough for both commands while the first walker approaches the beam.
            const float approach = 6f;
            float targetX = drag ? 4.5f : 1.6f;
            StartWave(4, targetX + approach * campaign.ForWave(1).Groups[0].MoveSpeed, 100);
            yield return new WaitForSeconds(approach);
            var walker = Combat.GetComponentInChildren<ZombieMovement>();
            var fill = walker.transform.Find("Health bar/Fill").GetComponent<SpriteRenderer>();
            float fullWidth = fill.bounds.size.x;
            Vector2 point = walker.transform.position;
            if (!drag)
            {
                Combat.Barricade.TakeDamage(40);
                yield return null;
                _desk.Repair.Button.onClick.Invoke();
                Assert.Greater(_game.RepairRemaining, 0);
                point = walker.transform.position;
            }
            int power = _game.CurrentPower;
            if (drag)
            {
                var input = _desk.Spotlight.Button.GetComponent<SpotlightDrag>();
                var e = new PointerEventData(EventSystem.current) { position = _desk.World.WorldToScreenPoint(point) };
                input.OnBeginDrag(e);
                Assert.IsTrue(_commands.Placing);
                Assert.AreEqual(_desk.Theme.Ink, _desk.Spotlight.Label.color);
                input.OnEndDrag(e);
            }
            else
            {
                _desk.Spotlight.Button.onClick.Invoke();
            }
            Assert.IsFalse(_commands.Placing);
            Assert.AreEqual(power - campaign.UvPowerCost, _game.CurrentPower);
            Assert.IsFalse(_game.CanSpotlight);
            var mina = Object.FindObjectOfType<CommanderPresentation>().GetComponent<SpriteRenderer>();
            StringAssert.StartsWith("mina_command_radio", mina.sprite.name);
            float start = Time.time;
            yield return new WaitForSeconds(.35f);
            float elapsed = Time.time - start;
            float slowedSpeed = walker.MoveSpeed * (1f - campaign.UvSlowPercent / 100f);
            Assert.AreEqual(slowedSpeed, (point.x - walker.transform.position.x) / elapsed, .17f);
            float lostHealth = 100f * (1f - fill.bounds.size.x / fullWidth);
            Assert.Greater(lostHealth, 0f);
            Assert.AreEqual(elapsed * campaign.UvDamagePerSecond, lostHealth, 1.001f);
            Assert.IsFalse(_desk.Spotlight.Button.interactable);
            Assert.AreEqual(_desk.Theme.Muted, _desk.Spotlight.Label.color);
            AssertSpotlight(drag ? point.x : Combat.AttackSlots[0].position.x + _game.SpotlightRadius * .5f);
            if (!drag) yield return Capture("Spotlight");
        }

        private void AssertSpotlight(float center)
        {
            var light = GameObject.Find("Night indicators").GetComponent<MeshRenderer>();
            Assert.IsTrue(light.enabled);
            var beam = light.GetComponent<MeshFilter>().sharedMesh;
            var vertices = beam.vertices;
            var span = GameObject.Find("Street span").GetComponent<LineRenderer>();
            Assert.IsTrue(span.enabled);
            Assert.AreEqual((Color32)_desk.Theme.UvAccent, (Color32)span.startColor);
            var lens = GameObject.Find("UV lens").GetComponent<MeshRenderer>();
            Assert.IsTrue(lens.enabled);
            var colors = beam.colors32;
            Assert.IsTrue(System.Array.Exists(colors, c => c.a > 0 && c.b > c.r && c.r > c.g));
            var lamp = _game.Shell.SpotlightLamp;
            Assert.Less(Vector3.Distance(lamp, lens.transform.position), .001f);
            var axis = (span.GetPosition(1) + span.GetPosition(2)) * .5f - lamp;
            var aperture = (lamp - vertices[0]) * 2f;
            Assert.That(aperture.magnitude, Is.EqualTo(_game.Shell.SpotlightDiameter).Within(.001f));
            Assert.That(Vector3.Dot(aperture, axis.normalized), Is.EqualTo(0f).Within(.001f));
            int opposite = System.Array.FindIndex(vertices, v => Vector3.Distance(v, lamp + aperture * .5f) < .001f);
            Assert.Greater(opposite, 0);
            for (int side = 0; side < 2; side++)
            {
                float x = center + (side == 0 ? -1 : 1) * _game.SpotlightRadius;
                var curb = new Vector3(x, Combat.AttackSlots[0].position.y);
                Assert.Less(Vector3.Distance(curb, span.GetPosition(side + 1)), .001f);
                Assert.Less(Vector3.Distance(curb + Vector3.up * .18f, span.GetPosition(side * 3)), .001f);
                Assert.IsTrue(System.Array.Exists(vertices, v => Vector3.Distance(v, curb) < .001f));
                int first = side * opposite;
                var edge = span.GetPosition(side + 1) - vertices[first];
                for (int i = first + opposite + 1; i < vertices.Length - (opposite + 1); i += opposite + 1)
                    Assert.Less(Vector3.Cross(edge.normalized, vertices[i] - vertices[first]).magnitude, .001f);
            }
        }

        [UnityTest]
        public IEnumerator CancelSpotlightRestoresReadyStyleWithoutSpendingPower()
        {
            StartWave(4, 12, 500);
            Combat.Barricade.TakeDamage(40);
            yield return new WaitForSeconds(3.25f);
            Assert.IsTrue(_desk.Repair.Button.interactable && _desk.Spotlight.Button.interactable);
            yield return Capture("ActionsReady");
            int beforeAim = _game.CurrentPower;
            var stop = Combat.AttackSlots[0].position;
            var input = _desk.Spotlight.Button.GetComponent<SpotlightDrag>();
            var pointer = new PointerEventData(EventSystem.current) { position = _desk.World.WorldToScreenPoint(stop) };
            input.OnBeginDrag(pointer);
            Assert.IsTrue(_commands.Placing);
            Assert.AreEqual(beforeAim, _game.CurrentPower);
            yield return null;
            AssertSpotlight(stop.x);
            var cancel = GameObject.Find("Cancel command").GetComponent<UnityEngine.UI.Button>();
            Assert.IsInstanceOf<PanelPlate>(cancel.targetGraphic);
            yield return Capture("Aiming");
            float far = _desk.World.ViewportToWorldPoint(Vector3.right).x - _game.SpotlightRadius;
            pointer.position = _desk.World.WorldToScreenPoint(new Vector3(far, stop.y));
            input.OnDrag(pointer);
            yield return null;
            AssertSpotlight(far);
            yield return Capture("AimingFar");
            int power = _game.CurrentPower;
            cancel.onClick.Invoke();
            input.OnEndDrag(pointer);
            Assert.IsFalse(_commands.Placing);
            Assert.AreEqual(power, _game.CurrentPower);
            Assert.AreEqual(_desk.Theme.Paper, _desk.Spotlight.Label.color);
            Assert.IsFalse(GameObject.Find("UV lens").GetComponent<MeshRenderer>().enabled);
            Assert.IsFalse(GameObject.Find("Night indicators").GetComponent<MeshRenderer>().enabled);
            Assert.IsFalse(GameObject.Find("Street span").GetComponent<LineRenderer>().enabled);
            Assert.AreEqual(_desk.Theme.UvAccent, _desk.Spotlight.Detail.color);
        }

        private static readonly bool[] Modes = { false, true };

        private IEnumerator Capture(string label)
        {
            string folder = System.Environment.GetEnvironmentVariable("SURVIVE_CAPTURE_PATH");
            if (string.IsNullOrEmpty(folder)) yield break;
            var canvas = _desk.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _desk.World;
            canvas.planeDistance = 1;
            foreach (int width in new[] { 1280, 1600 })
            {
                var rt = RenderTexture.GetTemporary(width, 720, 24);
                try
                {
                    _desk.World.targetTexture = rt;
                    yield return null;
                    yield return null;
                    DesignPreviewUITests.Capture(_desk, rt, label, folder);
                }
                finally
                {
                    _desk.World.targetTexture = null;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
        }
    }
}
#endif
