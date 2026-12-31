using System.Linq;
using NUnit.Framework;
using Survive.Domain;
using UnityEditor;

namespace Survive.Shelter.Tests
{
    public sealed class HeroWeaponStatsTests
    {
        private const string RulesPath = "Assets/Features/Shelter/Kaj/KajStreetReliefBase.asset";

        [Test]
        public void ChapterOneHeroesAndWeaponsMatchInitialPureDataContract()
        {
            var mina = AssetDatabase.LoadAssetAtPath<HeroDefinition>("Assets/Features/Heroes/Mina/Mina.asset");
            var arash = AssetDatabase.LoadAssetAtPath<HeroDefinition>("Assets/Features/Heroes/Starter/Starter.asset");
            var rahman = AssetDatabase.LoadAssetAtPath<HeroDefinition>("Assets/Features/Heroes/Hero02/Defender02.asset");
            var ak = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Features/Weapons/AssaultRifle/AssaultRifle_AK.asset");
            var shotgun = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Features/Weapons/PumpShotgun/PumpShotgun_Classic.asset");

            Assert.IsNotNull(mina);
            Assert.IsNotNull(arash);
            Assert.IsNotNull(rahman);
            Assert.IsNotNull(ak);
            Assert.IsNotNull(shotgun);

            Assert.AreEqual(80, mina.MaxEndurance);
            Assert.AreEqual(1.5f, mina.TransitSecondsPerFloor, 0.0001f);
            Assert.IsNull(mina.DefaultWeapon);
            Assert.AreEqual("circuit-tuning", mina.SignaturePassive);
            Assert.AreEqual("command", mina.RoomSpecialty);

            Assert.AreEqual(100, arash.MaxEndurance);
            Assert.AreEqual(1.45f, arash.TransitSecondsPerFloor, 0.0001f);
            Assert.AreSame(ak, arash.DefaultWeapon);
            Assert.AreEqual(arash.WeaponRole, ak.WeaponClass);
            Assert.AreEqual("steady-under-fire", arash.SignaturePassive);
            Assert.AreEqual("armory", arash.RoomSpecialty);

            Assert.AreEqual(75, rahman.MaxEndurance);
            Assert.AreEqual(2.0f, rahman.TransitSecondsPerFloor, 0.0001f);
            Assert.AreSame(shotgun, rahman.DefaultWeapon);
            Assert.AreEqual(rahman.WeaponRole, shotgun.WeaponClass);
            Assert.AreEqual("home-turf-grit", rahman.SignaturePassive);
            Assert.AreEqual("workshop", rahman.RoomSpecialty);

            Assert.AreEqual(10, ak.DamagePerShot);
            Assert.AreEqual(3, ak.BurstCount);
            Assert.AreEqual(0.083f, ak.IntraBurstInterval, 0.0001f);
            Assert.AreEqual(1.4f, ak.FireInterval, 0.0001f);
            Assert.AreEqual(30, ak.MagazineSize);
            Assert.AreEqual(1.8f, ak.ReloadSeconds, 0.0001f);
            Assert.AreEqual(6.75f, ak.OptimalRange, 0.0001f);
            Assert.AreEqual(6.75f, ak.MaxRange, 0.0001f);
            Assert.AreEqual(1.0f, ak.MinFalloffMultiplier, 0.0001f);

            Assert.AreEqual(36, shotgun.DamagePerShot);
            Assert.AreEqual(1, shotgun.BurstCount);
            Assert.AreEqual(1.2f, shotgun.FireInterval, 0.0001f);
            Assert.AreEqual(6, shotgun.MagazineSize);
            Assert.AreEqual(2.4f, shotgun.ReloadSeconds, 0.0001f);
            Assert.AreEqual(4.4f, shotgun.OptimalRange, 0.0001f);
            Assert.AreEqual(6.35f, shotgun.MaxRange, 0.0001f);
            Assert.AreEqual(0.3f, shotgun.MinFalloffMultiplier, 0.0001f);
            Assert.AreEqual(0.45f, shotgun.Knockback, 0.0001f);

            var rules = AssetDatabase.LoadAssetAtPath<ShelterDefinition>(RulesPath).CreateRules();
            var arashRule = rules.Heroes.Single(h => h.Id == "starter");
            Assert.AreEqual(100, arashRule.MaxEndurance);
            Assert.AreEqual(1.45f, arashRule.TransitSecondsPerFloor, 0.0001f);
            Assert.IsNotNull(arashRule.DefaultWeapon);
            Assert.AreEqual("ak-service", arashRule.DefaultWeapon.Id);
            Assert.IsNull(rules.Heroes.Single(h => h.Id == "mina").DefaultWeapon);
        }

        [Test]
        public void AllAuthoredHeroesAndWeaponsRespectInvariantsAndStayPureData()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:HeroDefinition"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(path);
                Assert.GreaterOrEqual(hero.MaxEndurance, 1, path);
                Assert.GreaterOrEqual(hero.TransitSecondsPerFloor, TacticalDefender.MinimumTransitSecondsPerFloor, path);
                if (hero.DefaultWeapon != null)
                    Assert.AreEqual(hero.WeaponRole, hero.DefaultWeapon.WeaponClass, path);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
                Assert.GreaterOrEqual(weapon.MaxRange, WeaponProfile.MinimumBarricadeReach, path);
                Assert.GreaterOrEqual(weapon.MaxRange, weapon.OptimalRange, path);
                string[] deps = AssetDatabase.GetDependencies(path);
                Assert.IsEmpty(deps.Where(d => !d.EndsWith(".cs") && !d.EndsWith(".asset")), path);
            }

            string[] ruleDeps = AssetDatabase.GetDependencies(RulesPath);
            Assert.IsEmpty(ruleDeps.Where(d => !d.EndsWith(".cs") && !d.EndsWith(".asset")));
        }
    }
}
