using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Shelter.Tests
{
    public sealed class ShelterPresentationCatalogTests
    {
        private const string Kaj = "Assets/Features/Shelter/Kaj/";
        private const string Rules = Kaj + "KajStreetReliefBase.asset";
        private const string Catalog = Kaj + "KajPresentation.asset";
        private const string Defender = "Assets/Features/Heroes/Hero02/Prefabs/Hero02Defender.prefab";

        [Test]
        public void MainMenuReadsRulesWithoutLoadingGameplayPresentation()
        {
            var menu = AssetDatabase.GetDependencies("Assets/Features/Menus/Scenes/MainMenu.unity");
            Assert.That(menu, Does.Contain(Rules));
            Assert.That(menu, Does.Not.Contain(Catalog));
            Assert.That(menu, Does.Not.Contain(Defender));
            Assert.IsEmpty(menu.Where(p => p == Kaj + "KajShell.prefab" || p.EndsWith("/KajDesk.prefab")
                || (p.StartsWith("Assets/Features/Heroes/") || p.StartsWith("Assets/Features/Enemies/") ||
                    p.StartsWith("Assets/Features/Weapons/")) && !p.EndsWith(".cs") && !p.EndsWith(".asset")));
            Assert.IsEmpty(menu.Where(p => p.Contains("/Shelter/Kaj/Art/") || p.Contains("/Heroes/Arash/")));

            Assert.That(AssetDatabase.GetDependencies("Assets/Scenes/ShelterDefense.unity"), Does.Contain(Catalog));
            Assert.That(AssetDatabase.GetDependencies("Assets/Features/Shelter/Design/Scenes/KajDesign.unity"),
                Does.Contain(Catalog));
            var dependencies = AssetDatabase.GetDependencies(Rules);
            Assert.That(dependencies.Where(path => !path.EndsWith(".cs") && !path.EndsWith(".asset")), Is.Empty);
        }

        [Test]
        public void KajCatalogKeepsBothDefendersAndDoesNotSubstituteForUnknownHeroes()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShelterPresentationCatalog>(Catalog);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Defender);
            Assert.That(prefab, Is.Not.Null);
            Assert.AreEqual(Kaj + "KajShell.prefab", AssetDatabase.GetAssetPath(catalog.Shell));
            Assert.AreEqual(4, catalog.Shell.GetComponent<ShelterShellView>().Rooms.Length);
            Assert.That(catalog.Shelter, Is.EqualTo(AssetDatabase.LoadAssetAtPath<ShelterDefinition>(Rules)));
            Assert.That(AssetDatabase.GetAssetPath(catalog.HeroPrefab("starter")),
                Is.EqualTo("Assets/Features/Heroes/Arash/Arash.prefab"));
            Assert.That(catalog.DefenderPrefab("missing"), Is.EqualTo(prefab));
            Assert.That(AssetDatabase.GetAssetPath(catalog.HeroPrefab("defender-02")),
                Is.EqualTo("Assets/Features/Heroes/Rahman/Rahman.prefab"));
            var rahman = AssetDatabase.LoadAssetAtPath<HeroDefinition>("Assets/Features/Heroes/Hero02/Defender02.asset");
            Assert.AreEqual("shotgun", rahman.WeaponRole);
            Assert.That(catalog.HeroPrefab("missing"), Is.Null);
        }

        [Test]
        public void KajRulesCarryPersianNamesAndInitialBlueprintGrants()
        {
            var rules = AssetDatabase.LoadAssetAtPath<ShelterDefinition>(Rules).CreateRules();
            Assert.AreEqual("مینا", rules.Heroes.Single(h => h.Id == "mina").DisplayName);
            Assert.AreEqual("آرش", rules.Heroes.Single(h => h.Id == "starter").DisplayName);
            Assert.AreEqual("عمو رحمان", rules.Heroes.Single(h => h.Id == "defender-02").DisplayName);
            foreach (var hero in rules.Heroes)
                Assert.That(hero.DisplayName, Does.Match("[آ-ی]"), hero.Id);
            foreach (var room in rules.Blueprints)
                Assert.That(room.DisplayName, Does.Match("[آ-ی]"), room.Id);
            var start = rules.CreateStartingSnapshot(0);
            Assert.That(start.BlueprintIds, Is.EquivalentTo(
                rules.Blueprints.Where(plan => plan.UnlockedByDefault).Select(plan => plan.Id)));
            Assert.IsTrue(new CampaignValidator(rules).IsValid(start));
        }
    }
}
