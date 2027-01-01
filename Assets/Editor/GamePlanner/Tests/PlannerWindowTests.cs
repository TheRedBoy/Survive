using System.Linq;
using NUnit.Framework;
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
                using var draft = new PlannerDraft();
                draft.Load(path, folder);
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
