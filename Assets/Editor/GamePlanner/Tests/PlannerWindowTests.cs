using System.Linq;
using NUnit.Framework;
using Survive.Shelter;
using Survive.Waves;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Survive.Editor.Planner.Tests
{
    public sealed class PlannerWindowTests
    {
        [Test]
        public void DraftUsesSharedCopiesAndCannotLeakEditsIntoGameplay()
        {
            using var draft = new PlannerDraft();
            draft.Load();
            var original = AssetDatabase.LoadAssetAtPath<WaveCampaign>(PlannerDraft.Path);
            var walker = draft.Campaign.ForWave(1).Groups[0].Enemy;
            Assert.That(draft.Enemies, Does.Contain(walker));
            Assert.AreNotSame(original.ForWave(1).Groups[0].Enemy, walker);
            Assert.IsNull(draft.Error());
            Assert.IsFalse(draft.IsModified());
            using var data = new SerializedObject(walker);
            data.FindProperty("_health").intValue = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(draft.IsModified());
            Assert.IsNotNull(draft.Error());
            Assert.Throws<System.InvalidOperationException>(() => draft.Save());
            Assert.IsNull(original.ValidationError());
        }

        [Test]
        public void SavingNewContentReplacesTemporaryReferencesWithPersistentAssets()
        {
            string guid = AssetDatabase.CreateFolder("Assets", "PlannerTest" + System.Guid.NewGuid().ToString("N"));
            string folder = AssetDatabase.GUIDToAssetPath(guid);
            Assert.IsNotEmpty(folder);
            string path = folder + "/Campaign.asset";
            try
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<WaveCampaign>(), path);
                string gunPath = folder + "/TestGun.asset";
                Assert.IsTrue(AssetDatabase.CopyAsset("Assets/Features/Weapons/AssaultRifle/AssaultRifle_AK.asset", gunPath));
                var sourceGun = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(gunPath);
                using var draft = new PlannerDraft();
                draft.Load(path, folder);
                var gun = draft.Guns.Single(g => g.name == sourceGun.name);
                int cost = sourceGun.Cost;
                using var gunStats = new SerializedObject(gun);
                gunStats.FindProperty("_cost").intValue = cost + 1;
                gunStats.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual(cost, sourceGun.Cost);
                var enemy = draft.Add<Survive.Enemies.EnemyDefinition>();
                using var stats = new SerializedObject(enemy);
                stats.FindProperty("_id").stringValue = "example-test";
                stats.FindProperty("_displayName").stringValue = "Test";
                stats.FindProperty("_health").intValue = 73;
                stats.ApplyModifiedPropertiesWithoutUndo();
                var wave = draft.Add<WaveDefinition>();
                using var groups = new SerializedObject(wave);
                GamePlannerWindow.AppendGroup(groups, enemy);
                groups.ApplyModifiedPropertiesWithoutUndo();
                using var data = new SerializedObject(draft.Campaign);
                var waves = data.FindProperty("_waves");
                waves.arraySize = 1;
                waves.GetArrayElementAtIndex(0).objectReferenceValue = wave;
                data.ApplyModifiedPropertiesWithoutUndo();
                draft.Save(folder);
                Assert.AreEqual(cost + 1, sourceGun.Cost);
                Assert.IsFalse(draft.IsModified());
                var saved = AssetDatabase.LoadAssetAtPath<WaveCampaign>(path).ForWave(1);
                Assert.IsTrue(AssetDatabase.Contains(saved));
                Assert.IsTrue(AssetDatabase.Contains(saved.Groups[0].Enemy));
                Assert.AreEqual(73, saved.Groups[0].Enemy.Health);
                Assert.AreSame(enemy, wave.Groups[0].Enemy);
                Assert.IsFalse(draft.HasExternalChanges());
                using var external = new SerializedObject(saved.Groups[0].Enemy);
                external.FindProperty("_health").intValue = 91;
                external.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<System.InvalidOperationException>(() => draft.Save(folder));
                Assert.AreEqual(91, saved.Groups[0].Enemy.Health);
            }
            finally { AssetDatabase.DeleteAsset(folder); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator GunsTabEditsBurstRateAndStatsInDraftUntilReverted()
        {
            var window = ScriptableObject.CreateInstance<GamePlannerWindow>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/PlannerImportedGun.asset");
            try
            {
                window.ShowUtility();
                var root = window.rootVisualElement;
                if (root.childCount == 0) window.CreateGUI();
                Button Find(string title) => root.Query<Button>().ToList().Single(b => b.text == title);
                void Press(Button button)
                {
                    using var submit = NavigationSubmitEvent.GetPooled();
                    submit.target = button;
                    button.SendEvent(submit);
                }

                Press(Find("Guns"));
                var items = root.Query<Button>(className: "planner-item").ToList();
                Assert.AreEqual(AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets" }).Length, items.Count);
                var source = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(
                    "Assets/Features/Weapons/AssaultRifle/AssaultRifle_AK.asset");
                Press(items.Single(item => item.tooltip == source.name));
                float interval = source.FireInterval;
                var rounds = root.Q<IntegerField>("_burstCount");
                var spacing = root.Q<FloatField>("_intraBurstInterval");
                var cooldown = root.Q<FloatField>("_fireInterval");
                var rate = root.Q<Label>("_fireRate");
                rounds.value = 0;
                Assert.IsFalse(Find("Save").enabledSelf);
                rounds.value = 1;
                spacing.value = -.1f;
                Assert.IsFalse(Find("Save").enabledSelf);
                spacing.value = .25f;
                cooldown.value = 0;
                Assert.IsFalse(Find("Save").enabledSelf);
                Assert.IsFalse(root.Q<Button>(className: "primary").enabledSelf);
                cooldown.value = .5f;
                Assert.That(rate.text, Does.StartWith("2 rounds/s"));
                rounds.value = 3;
                Assert.That(rate.text, Does.StartWith("3 rounds/s"));
                spacing.value = .125f;
                Assert.That(rate.text, Does.StartWith("4 rounds/s"));
                rounds.value = 2;
                root.Q<IntegerField>("_cost").value = 43;
                root.Q<IntegerField>("_damagePerShot").value = 19;
                root.Q<FloatField>("_accuracy").value = 12.5f;
                root.Q<IntegerField>("_damagePerSecond").value = 3;
                root.Q<IntegerField>("_durationSeconds").value = 4;
                root.Q<Toggle>("_enabled").value = !source.Enabled;
                Assert.IsTrue(Find("Save").enabledSelf);
                Assert.IsTrue(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path));
                // Let the real projectChanged notification refresh the open window.
                for (int i = 0; i < 30 && root.Query<Button>(className: "planner-item").ToList().Count == items.Count; i++)
                    yield return null;
                Assert.AreEqual(items.Count + 1, root.Query<Button>(className: "planner-item").ToList().Count);
                Assert.IsTrue(window.hasUnsavedChanges);
                Press(Find("Waves"));
                Press(Find("Guns"));
                Assert.AreEqual(2, root.Q<IntegerField>("_burstCount").value);
                Assert.AreEqual(.125f, root.Q<FloatField>("_intraBurstInterval").value);
                Assert.AreEqual(.5f, root.Q<FloatField>("_fireInterval").value);
                Assert.That(root.Q<Label>("_fireRate").text, Does.StartWith($"{3.2:0.##} rounds/s"));
                Assert.AreEqual(43, root.Q<IntegerField>("_cost").value);
                Assert.AreEqual(19, root.Q<IntegerField>("_damagePerShot").value);
                Assert.AreEqual(12.5f, root.Q<FloatField>("_accuracy").value);
                Assert.AreEqual(3, root.Q<IntegerField>("_damagePerSecond").value);
                Assert.AreEqual(4, root.Q<IntegerField>("_durationSeconds").value);
                Assert.AreEqual(!source.Enabled, root.Q<Toggle>("_enabled").value);
                Assert.AreEqual(interval, source.FireInterval);
                window.DiscardChanges();
                Assert.AreEqual(source.Enabled, root.Q<Toggle>("_enabled").value);
                Assert.AreEqual(source.BurstCount, root.Q<IntegerField>("_burstCount").value);
                Assert.AreEqual(source.IntraBurstInterval, root.Q<FloatField>("_intraBurstInterval").value);
                Assert.AreEqual(interval, root.Q<FloatField>("_fireInterval").value);
                Assert.IsFalse(window.hasUnsavedChanges);
            }
            finally
            {
                if (window.hasUnsavedChanges) window.DiscardChanges();
                window.Close();
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void UVLightEditsStayInDraftAndBlockSavingAndTestingUntilValid()
        {
            var window = ScriptableObject.CreateInstance<GamePlannerWindow>();
            try
            {
                window.ShowUtility();
                var root = window.rootVisualElement;
                if (root.childCount == 0) window.CreateGUI();
                Button Find(string title) => root.Query<Button>().ToList().Single(b => b.text == title);
                void Press(string title)
                {
                    var button = Find(title);
                    using var submit = NavigationSubmitEvent.GetPooled();
                    submit.target = button;
                    button.SendEvent(submit);
                }

                Press("UV Light");
                Assert.IsNull(root.Q(className: "planner-item"));
                var source = AssetDatabase.LoadAssetAtPath<WaveCampaign>(PlannerDraft.Path);
                int cost = source.UvPowerCost;
                float radius = source.UvRadius;
                float cooldown = source.UvCooldown;
                root.Q<IntegerField>("_uvPowerCost").value = cost + 1;
                root.Q<IntegerField>("_uvDamagePerSecond").value = 18;
                root.Q<FloatField>("_uvDuration").value = 2.5f;
                CheckValidation("_uvSlowPercent", 101, 47.5f);
                CheckValidation("_uvRadius", .09f, .1f);
                CheckValidation("_uvCooldown", -.1f, 0f);
                root.Q<FloatField>("_uvRadius").value = radius + .5f;
                root.Q<FloatField>("_uvCooldown").value = cooldown + 1.5f;
                Press("Waves");
                Press("UV Light");
                Assert.AreEqual(18, root.Q<IntegerField>("_uvDamagePerSecond").value);
                Assert.AreEqual(47.5f, root.Q<FloatField>("_uvSlowPercent").value);
                Assert.AreEqual(2.5f, root.Q<FloatField>("_uvDuration").value);
                Assert.AreEqual(radius + .5f, root.Q<FloatField>("_uvRadius").value);
                Assert.AreEqual(cooldown + 1.5f, root.Q<FloatField>("_uvCooldown").value);
                Assert.AreEqual(cost + 1, root.Q<IntegerField>("_uvPowerCost").value);
                Assert.AreEqual(cost, source.UvPowerCost);
                Assert.AreEqual(radius, source.UvRadius);
                Assert.AreEqual(cooldown, source.UvCooldown);
                window.DiscardChanges();
                Assert.AreEqual(cost, root.Q<IntegerField>("_uvPowerCost").value);
                Assert.AreEqual(radius, root.Q<FloatField>("_uvRadius").value);
                Assert.AreEqual(cooldown, root.Q<FloatField>("_uvCooldown").value);
                Assert.IsFalse(window.hasUnsavedChanges);

                void CheckValidation(string name, float invalid, float valid)
                {
                    var field = root.Q<FloatField>(name);
                    field.value = invalid;
                    Assert.IsTrue(window.hasUnsavedChanges);
                    Assert.That(root.Q<Label>(className: "planner-status").text, Does.Contain("UV Light"));
                    Assert.IsFalse(Find("Save").enabledSelf, name);
                    Assert.IsFalse(root.Q<Button>(className: "primary").enabledSelf, name);
                    field.value = valid;
                    Assert.IsTrue(Find("Save").enabledSelf, name);
                    Assert.IsTrue(root.Q<Button>(className: "primary").enabledSelf, name);
                }
            }
            finally
            {
                if (window.hasUnsavedChanges) window.DiscardChanges();
                window.Close();
            }
        }

        [Test]
        public void AddAndDuplicateStayInSelectedNightAndNewNightStartsWithOneWave()
        {
            var window = ScriptableObject.CreateInstance<GamePlannerWindow>();
            try
            {
                window.ShowUtility();
                var root = window.rootVisualElement;
                if (root.childCount == 0) window.CreateGUI();
                Press("Waves");
                int nights = root.Query(className: "planner-item").ToList().Count;
                int waves = root.Query(className: "wave-tab").ToList().Count;
                Press("+ New wave");
                Assert.AreEqual(waves + 1, root.Query(className: "wave-tab").ToList().Count);
                Press("Duplicate");
                Assert.AreEqual(waves + 2, root.Query(className: "wave-tab").ToList().Count);
                Assert.IsTrue(root.Q<Button>(className: "night-test").enabledSelf);
                Press("+  New night");
                Assert.AreEqual(nights + 1, root.Query(className: "planner-item").ToList().Count);
                Assert.AreEqual(1, root.Query(className: "wave-tab").ToList().Count);
                window.DiscardChanges();
                Assert.AreEqual(nights, root.Query(className: "planner-item").ToList().Count);

                void Press(string title)
                {
                    var button = root.Query<Button>().ToList().Single(b => b.text == title);
                    using var submit = NavigationSubmitEvent.GetPooled();
                    submit.target = button;
                    button.SendEvent(submit);
                }
            }
            finally
            {
                if (window.hasUnsavedChanges) window.DiscardChanges();
                window.Close();
            }
        }

        [Test]
        public void WindowEditsZombieThenPreviewsDraftWaveAndReverts()
        {
            var window = ScriptableObject.CreateInstance<GamePlannerWindow>();
            try
            {
                window.ShowUtility();
                var root = window.rootVisualElement;
                if (root.childCount == 0) window.CreateGUI();
                var field = root.Q<IntegerField>();
                int initial = field.value;
                field.value = initial + 2;
                Assert.IsTrue(window.hasUnsavedChanges);
                Assert.That(root.Q<Label>(className: "item-info").text, Is.EqualTo($"{initial + 2} HP"));
                window.DiscardChanges();
                Assert.That(root.Q<IntegerField>().value, Is.EqualTo(initial));
                Assert.IsFalse(window.hasUnsavedChanges);
                var roster = root.Query<Button>(className: "planner-item").ToList().Select(b => b.tooltip).ToArray();
                Assert.That(roster, Does.Contain("Infected Dog"));
                foreach (var name in roster)
                {
                    var item = root.Query<Button>(className: "planner-item").ToList().Single(b => b.tooltip == name);
                    using var click = NavigationSubmitEvent.GetPooled();
                    click.target = item;
                    item.SendEvent(click);
                    Assert.AreEqual(name, root.Q(className: "zombie-details").Q<TextField>().value);
                    var model = root.Q<Image>(className: "zombie-image").sprite;
                    Assert.IsNotNull(model);
                    if (name == "Infected Dog") Assert.AreEqual("InfectedDog", model.name);
                }
                var waves = root.Query<Button>().ToList().Single(b => b.text == "Waves");
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = waves;
                waves.SendEvent(submit);
                Assert.IsNotNull(root.Q(className: "spawn-track"));
                CollectionAssert.IsSubsetOf(roster, root.Q<DropdownField>().choices);
                Assert.IsTrue(root.Query<Button>().ToList().Any(b => b.text == "Test Wave 01"));
            }
            finally
            {
                if (window.hasUnsavedChanges) window.DiscardChanges();
                window.Close();
            }
        }
    }
}
