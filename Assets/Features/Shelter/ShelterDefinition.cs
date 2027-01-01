using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Shelter")]
    public sealed class ShelterDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField, Min(1)] private int _chapter = 1;
        [SerializeField] private RoomSlotDefinition[] _slots;
        [SerializeField] private RoomBlueprintDefinition[] _blueprints;
        [SerializeField] private HeroDefinition[] _heroes;
        [SerializeField] private string[] _upgradeIds = Array.Empty<string>();
        [SerializeField] private BarricadeTier _barricadeRoot;

        public string Id => _id;
        public int Chapter => _chapter;
        public BarricadeTier BarricadeRoot => _barricadeRoot;
        public IReadOnlyList<HeroDefinition> Heroes => _heroes ?? Array.Empty<HeroDefinition>();

        public HeroDefinition FindHero(string id)
        {
            if (string.IsNullOrEmpty(id) || _heroes == null)
                return null;
            foreach (var hero in _heroes)
                if (hero != null && hero.Id == id)
                    return hero;
            return null;
        }

        public ShelterRules CreateRules() => new ShelterRules(_id,
            Array.ConvertAll(_slots, slot => slot.CreateRules()),
            Array.ConvertAll(_blueprints, room => new BlueprintRules(room.Id, room.BuildCost, room.RetrofitCost,
                room.UnlockedByDefault, room.DisplayName)),
            Array.ConvertAll(_heroes, hero => new HeroRules(
                hero.Id,
                hero.HireCost,
                hero.DisplayName,
                hero.MaxEndurance,
                hero.TransitSecondsPerFloor,
                hero.WeaponRole,
                hero.SignaturePassive,
                hero.RoomSpecialty,
                hero.DefaultWeapon != null ? hero.DefaultWeapon.CreateProfile() : null)),
            _upgradeIds, BarricadeChain().Select(tier =>
                new BarricadeTierRules(tier.Id, tier.Cost, tier.HealthBonus)).ToArray());

        internal IEnumerable<BarricadeTier> BarricadeChain()
        {
            var visited = new HashSet<BarricadeTier>();
            for (var tier = BarricadeRoot; tier != null; tier = tier.Next)
            {
                if (!visited.Add(tier))
                    throw new InvalidOperationException($"Cycle in barricade tiers at {tier.name}.");
                yield return tier;
            }
        }

        [Serializable]
        private sealed class RoomSlotDefinition
        {
            [SerializeField] private string _id = "";
            [Tooltip("All rooms sharing a positive floor number must be clear for balcony access. Zero keeps a room independent.")]
            [SerializeField, Min(0)] private int _floorNumber = 0;
            [SerializeField] private bool _hasBalcony = true;
            [SerializeField] private bool _combatPostReady = false;
            [SerializeField, Min(0)] private int _clearCost = 60;
            [SerializeField, Min(1)] private int _unlockWave = 1;
            [SerializeField] private bool _fixed = false;
            [SerializeField] private RoomBlueprintDefinition _startingBlueprint = null;
            [SerializeField] private HeroDefinition _startingSpecialist = null;
            [SerializeField] private HeroDefinition _startingDefender = null;

            public SlotRules CreateRules() => new SlotRules(_id, _hasBalcony, _clearCost, _unlockWave,
                _fixed, _startingBlueprint?.Id, _startingSpecialist?.Id, _startingDefender?.Id, _combatPostReady,
                _floorNumber);
        }
    }
}
