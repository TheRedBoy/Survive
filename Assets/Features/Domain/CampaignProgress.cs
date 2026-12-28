using System.Collections.Generic;
using System.Linq;
using Survive.Persistence;
using Survive.Supplies;

namespace Survive.Shelter
{
    public sealed class HeroRoster
    {
        private readonly HashSet<string> _members;

        internal HeroRoster(IEnumerable<string> members) => _members = new HashSet<string>(members);

        public bool Contains(string id) => _members.Contains(id);
        internal IEnumerable<string> Ids => _members;
        internal void Recruit(string id) => _members.Add(id);
    }

    public sealed class BlueprintProgress
    {
        private readonly IReadOnlyList<BlueprintRules> _catalog;
        private readonly List<string> _unlocked;

        internal BlueprintProgress(IReadOnlyList<string> saved, ShelterRules rules)
        {
            _catalog = rules.Blueprints;
            _unlocked = saved.Union(rules.DefaultBlueprintIds).ToList();
            Unlocked = _unlocked.AsReadOnly();
        }

        public IReadOnlyList<string> Unlocked { get; }
        public bool IsUnlocked(string id) => _unlocked.Contains(id);

        public bool TryUnlock(string id)
        {
            if (IsUnlocked(id) || !_catalog.Any(blueprint => blueprint.Id == id))
                return false;

            _unlocked.Add(id);
            return true;
        }
    }

    public sealed class CampaignProgress
    {
        private readonly IReadOnlyList<string> _unknownRoomIds;
        private readonly HashSet<string> _upgrades;

        public CampaignProgress(ProgressSnapshot saved, ShelterRules rules)
        {
            Wallet = new SupplyWallet(saved.WalletBalance);
            Roster = new HeroRoster(saved.HeroIds);
            Blueprints = new BlueprintProgress(saved.BlueprintIds, rules);
            Shelter = new ShelterState(rules, saved);
            _upgrades = new HashSet<string>(saved.UpgradeIds);
            _unknownRoomIds = saved.UnknownRoomIds;
        }

        internal SupplyWallet Wallet { get; }
        public HeroRoster Roster { get; }
        public BlueprintProgress Blueprints { get; }
        public ShelterState Shelter { get; }
        public bool HasUpgrade(string id) => _upgrades.Contains(id);
        internal void AddUpgrade(string id) => _upgrades.Add(id);

        internal ProgressSnapshot Snapshot(int currentWave) =>
            new ProgressSnapshot(Wallet.Balance, currentWave, Shelter.Rules.Id,
                Shelter.Slots.Select(slot => slot.Snapshot()), Roster.Ids, Blueprints.Unlocked,
                _upgrades, _unknownRoomIds);
    }
}
