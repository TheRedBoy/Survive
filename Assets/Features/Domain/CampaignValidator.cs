using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Persistence;

namespace Survive.Shelter
{
    public sealed class CampaignValidator
    {
        private readonly ShelterRules _rules;
        private readonly Dictionary<string, SlotRules> _slots;
        private readonly HashSet<string> _startingHeroes;

        public CampaignValidator(ShelterRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _slots = rules.Slots.ToDictionary(slot => slot.Id);
            _startingHeroes = new HashSet<string>(rules.Slots
                .SelectMany(slot => new[] { slot.StartingSpecialist, slot.StartingDefender })
                .Where(id => id != null));
        }

        public bool IsValid(ProgressSnapshot saved)
        {
            // Catalog additions need not have been unlocked in an earlier save.
            if (saved == null || saved.ShelterId != _rules.Id || saved.Slots.Count != _slots.Count ||
                !_startingHeroes.IsSubsetOf(saved.HeroIds) ||
                saved.HeroIds.Except(_rules.Heroes.Select(hero => hero.Id)).Any() ||
                saved.BlueprintIds.Except(_rules.Blueprints.Select(room => room.Id)).Any() ||
                saved.UpgradeIds.Except(_rules.UpgradeIds).Any())
                return false;

            // Saved upgrades are unordered. Every purchased tier must include its predecessor.
            var tiers = _rules.BarricadeTiers;
            for (int i = 2; i < tiers.Count; i++)
                if (saved.UpgradeIds.Contains(tiers[i].Id) && !saved.UpgradeIds.Contains(tiers[i - 1].Id))
                    return false;

            var available = new HashSet<string>(saved.HeroIds);
            var unbuilt = new HashSet<string>(saved.BlueprintIds);
            foreach (var slot in saved.Slots)
            {
                if (!_slots.TryGetValue(slot.Id, out var rule) ||
                    (rule.StartingBlueprint != null && (!slot.Cleared || !saved.BlueprintIds.Contains(rule.StartingBlueprint))) ||
                    (rule.IsFixed && (slot.Blueprint != rule.StartingBlueprint || slot.Specialist != rule.StartingSpecialist)) ||
                    (!slot.Cleared && (slot.Blueprint != null || slot.Defender != null)) ||
                    (slot.Blueprint != null && !unbuilt.Remove(slot.Blueprint)) ||
                    (slot.Specialist != null && (slot.Blueprint == null || !available.Remove(slot.Specialist))) ||
                    (slot.Defender != null && (!rule.HasBalcony || !available.Remove(slot.Defender))))
                    return false;
            }
            return true;
        }

        // Compare validated progress with the authored initial layout, independent of slot order.
        public bool HasProgress(ProgressSnapshot saved)
        {
            if (saved.CurrentWave > 1 || saved.WalletBalance > 0 || saved.UpgradeIds.Count > 0 ||
                saved.UnknownRoomIds.Count > 0 || saved.HeroIds.Count > _startingHeroes.Count ||
                saved.BlueprintIds.Except(_rules.DefaultBlueprintIds).Any())
                return true;

            foreach (var slot in saved.Slots)
            {
                var rule = _slots[slot.Id];
                if (slot.Cleared != (rule.StartingBlueprint != null) || slot.Blueprint != rule.StartingBlueprint ||
                    slot.Specialist != rule.StartingSpecialist || slot.Defender != rule.StartingDefender)
                    return true;
            }
            return false;
        }
    }
}
