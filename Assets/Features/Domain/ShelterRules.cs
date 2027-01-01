using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Domain;
using Survive.Persistence;

namespace Survive.Shelter
{
    // A snapshot of authored rules, free of Unity object lifetimes.
    public sealed class ShelterRules
    {
        public string Id { get; }
        public IReadOnlyList<SlotRules> Slots { get; }
        public IReadOnlyList<BlueprintRules> Blueprints { get; }
        internal IEnumerable<string> DefaultBlueprintIds =>
            Blueprints.Where(b => b.UnlockedByDefault).Select(b => b.Id);
        public IReadOnlyList<HeroRules> Heroes { get; }
        public IReadOnlyList<string> UpgradeIds { get; }
        public IReadOnlyList<BarricadeTierRules> BarricadeTiers { get; }

        public ShelterRules(string id, SlotRules[] slots, BlueprintRules[] blueprints, HeroRules[] heroes,
            string[] upgradeIds, BarricadeTierRules[] barricadeTiers = null)
        {
            Id = id;
            Slots = Array.AsReadOnly((SlotRules[])slots.Clone());
            Blueprints = Array.AsReadOnly((BlueprintRules[])blueprints.Clone());
            Heroes = Array.AsReadOnly((HeroRules[])heroes.Clone());
            BarricadeTiers = Array.AsReadOnly(barricadeTiers?.ToArray() ?? Array.Empty<BarricadeTierRules>());
            if (BarricadeTiers.Count == 0)
            {
                UpgradeIds = Array.AsReadOnly((string[])upgradeIds.Clone());
                return;
            }

            if (BarricadeTiers.Any(t => t == null) || BarricadeTiers[0].Cost != 0 ||
                BarricadeTiers.Select(t => t.Id).Distinct().Count() != BarricadeTiers.Count)
                throw new ArgumentException("Expected unique barricade tiers starting with a free base.", nameof(barricadeTiers));

            for (int i = 1; i < BarricadeTiers.Count; i++)
                if (BarricadeTiers[i].Cost == 0 || BarricadeTiers[i].HealthBonus <= BarricadeTiers[i - 1].HealthBonus)
                    throw new ArgumentException("Each barricade upgrade must cost supplies and increase maximum HP.", nameof(barricadeTiers));

            UpgradeIds = Array.AsReadOnly(upgradeIds.Where(id => id != BarricadeTiers[0].Id)
                .Union(BarricadeTiers.Skip(1).Select(t => t.Id)).ToArray());
        }

        public ProgressSnapshot CreateStartingSnapshot(int balance)
        {
            var slots = Slots.Select(s => new SlotSnapshot(s.Id, s.StartingBlueprint != null,
                s.StartingBlueprint, s.StartingSpecialist, s.StartingDefender));
            var roster = Slots.SelectMany(s => new[] { s.StartingSpecialist, s.StartingDefender })
                .Where(id => id != null);
            return new ProgressSnapshot(balance, 1, Id, slots, roster, DefaultBlueprintIds,
                Array.Empty<string>(), Array.Empty<string>());
        }

        // Compatibility for the original, asset-independent RunProgression constructors.
        public static ShelterRules Kaj(int floor2ClearCost = 60) => new ShelterRules("kaj-relief-base",
            new[]
            {
                new SlotRules("front-1", true, 0, 1, true, "command", "mina", "starter", floorNumber: 1),
                new SlotRules("front-2", true, floor2ClearCost, 2, false, null, null, null, floorNumber: 2),
                new SlotRules("front-3", true, 60, 3, false, null, null, null, floorNumber: 3),
                new SlotRules("front-4", true, 60, 4, false, null, null, null, floorNumber: 4)
            },
            new[]
            {
                new BlueprintRules("command", 0, 0),
                new BlueprintRules("workshop", 40, 20),
                new BlueprintRules("armory", 40, 20)
            },
            new[] { new HeroRules("mina", 0), new HeroRules("starter", 0), new HeroRules("defender-02", 50) },
            new[] { "barbed-wire-01" });
    }

    public sealed class BarricadeTierRules
    {
        public string Id { get; }
        public int Cost { get; }
        // Total extra health over the starting barricade.
        public int HealthBonus { get; }

        public BarricadeTierRules(string id, int cost, int healthBonus)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing barricade ID.", nameof(id));
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            if (healthBonus < 0) throw new ArgumentOutOfRangeException(nameof(healthBonus));
            Id = id;
            Cost = cost;
            HealthBonus = healthBonus;
        }
    }

    public sealed class SlotRules
    {
        public string Id { get; }
        public bool HasBalcony { get; }
        public int FloorNumber { get; }
        public bool CombatPostReady { get; }
        public int ClearCost { get; }
        public int UnlockWave { get; }
        public bool IsFixed { get; }
        public string StartingBlueprint { get; }
        public string StartingSpecialist { get; }
        public string StartingDefender { get; }

        public SlotRules(string id, bool hasBalcony, int clearCost, int unlockWave,
            bool isFixed, string startingBlueprint, string startingSpecialist, string startingDefender,
            bool combatPostReady = true, int floorNumber = 0)
        {
            Id = id;
            HasBalcony = hasBalcony;
            FloorNumber = floorNumber;
            CombatPostReady = combatPostReady;
            ClearCost = clearCost;
            UnlockWave = unlockWave;
            IsFixed = isFixed;
            StartingBlueprint = startingBlueprint;
            StartingSpecialist = startingSpecialist;
            StartingDefender = startingDefender;
        }
    }

    public sealed class BlueprintRules
    {
        public string Id { get; }
        public int BuildCost { get; }
        public int RetrofitCost { get; }
        public bool UnlockedByDefault { get; }
        public string DisplayName { get; }

        public BlueprintRules(string id, int buildCost, int retrofitCost,
            bool unlockedByDefault = true, string displayName = null)
        {
            Id = id;
            BuildCost = buildCost;
            RetrofitCost = retrofitCost;
            UnlockedByDefault = unlockedByDefault;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
        }
    }

    public sealed class HeroRules
    {
        public string Id { get; }
        public int HireCost { get; }
        public string DisplayName { get; }
        public int MaxEndurance { get; }
        public float TransitSecondsPerFloor { get; }
        public string WeaponRole { get; }
        public string SignaturePassive { get; }
        public string RoomSpecialty { get; }
        public WeaponProfile DefaultWeapon { get; }

        public HeroRules(
            string id,
            int hireCost,
            string displayName = null,
            int maxEndurance = 100,
            float transitSecondsPerFloor = TacticalDefender.DefaultTransitSecondsPerFloor,
            string weaponRole = "",
            string signaturePassive = "",
            string roomSpecialty = "",
            WeaponProfile defaultWeapon = null)
        {
            Id = id;
            HireCost = hireCost;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
            MaxEndurance = Math.Max(1, maxEndurance);
            TransitSecondsPerFloor = Math.Max(TacticalDefender.MinimumTransitSecondsPerFloor, transitSecondsPerFloor);
            WeaponRole = weaponRole ?? string.Empty;
            SignaturePassive = signaturePassive ?? string.Empty;
            RoomSpecialty = roomSpecialty ?? string.Empty;
            DefaultWeapon = defaultWeapon;
        }
    }
}
