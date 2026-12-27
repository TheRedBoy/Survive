using System;
using System.Collections.Generic;
using System.Linq;

namespace Survive.Persistence
{
    public sealed class SlotSnapshot
    {
        public string Id { get; }
        public bool Cleared { get; }
        public string Blueprint { get; }
        public string Specialist { get; }
        public string Defender { get; }

        public SlotSnapshot(string id, bool cleared, string blueprint = null, string specialist = null,
            string defender = null)
        {
            Id = id;
            Cleared = cleared;
            Blueprint = blueprint;
            Specialist = specialist;
            Defender = defender;
        }
    }

    public sealed class ProgressSnapshot
    {
        public const int CurrentVersion = 2;
        private const string Kaj = "kaj-relief-base";
        private const string Wire = "barbed-wire-01";
        private const string SecondDefender = "defender-02";
        private static readonly string[] StartingBlueprints = { "command", "workshop", "armory" };
        private static readonly string[] LegacyRooms = { "floor-2", "floor-3", "floor-4" };

        public int Version => CurrentVersion;
        public int WalletBalance { get; }
        public int CurrentWave { get; }
        public string ShelterId { get; }
        public IReadOnlyList<SlotSnapshot> Slots { get; }
        public IReadOnlyList<string> HeroIds { get; }
        public IReadOnlyList<string> BlueprintIds { get; }
        public IReadOnlyList<string> UpgradeIds { get; }
        public IReadOnlyList<string> UnknownRoomIds { get; }

        public bool HasProgress => CurrentWave > 1 || WalletBalance > 0 || HeroIds.Count > 2 ||
            UpgradeIds.Count > 0 || UnknownRoomIds.Count > 0 ||
            Slots.Any(slot => slot.Id == "front-1" ? slot.Defender != "starter" : slot.Cleared);

        public IReadOnlyList<string> ClearedRoomIds { get; }
        public bool HasBarbedWire => UpgradeIds.Contains(Wire);
        public bool HasHiredFloor2Defender => HeroIds.Contains(SecondDefender);
        public bool IsFloor2DefenderAssigned => Slots.Any(s => s.Id == "front-2" && s.Defender == SecondDefender);

        public ProgressSnapshot(int walletBalance, int currentWave, string shelterId, IEnumerable<SlotSnapshot> slots,
            IEnumerable<string> heroIds, IEnumerable<string> blueprintIds, IEnumerable<string> upgradeIds,
            IEnumerable<string> unknownRoomIds)
        {
            if (walletBalance < 0)
                throw new ArgumentOutOfRangeException(nameof(walletBalance));
            if (currentWave < 1)
                throw new ArgumentOutOfRangeException(nameof(currentWave));

            WalletBalance = walletBalance;
            CurrentWave = currentWave;
            ShelterId = shelterId;
            Slots = Array.AsReadOnly(slots.ToArray());
            HeroIds = CopyIds(heroIds);
            BlueprintIds = CopyIds(blueprintIds);
            UpgradeIds = CopyIds(upgradeIds);
            UnknownRoomIds = CopyIds(unknownRoomIds);
            ValidateKaj();

            ClearedRoomIds = Array.AsReadOnly(Slots.Where(s => s.Cleared && s.Id != "front-1")
                .Select(s => "floor-" + s.Id[6]).Concat(UnknownRoomIds).ToArray());
        }

        // Compatibility for callers describing purchases directly. Disk migration first
        // normalizes inconsistent flags according to the original RunProgression rules.
        public ProgressSnapshot(int walletBalance, int currentWave, IEnumerable<string> clearedRoomIds,
            bool hasBarbedWire = false, bool hasHiredFloor2Defender = false, bool isFloor2DefenderAssigned = false)
            : this(walletBalance, currentWave, CopyIds(clearedRoomIds), hasBarbedWire,
                hasHiredFloor2Defender || isFloor2DefenderAssigned, isFloor2DefenderAssigned)
        {
        }

        private ProgressSnapshot(int balance, int wave, IReadOnlyList<string> rooms, bool wire, bool hired, bool assigned)
            : this(balance, wave, Kaj, new[]
                {
                    new SlotSnapshot("front-1", true, "command", "mina", "starter"),
                    new SlotSnapshot("front-2", rooms.Contains("floor-2"),
                        defender: assigned && rooms.Contains("floor-2") ? SecondDefender : null),
                    new SlotSnapshot("front-3", rooms.Contains("floor-3")),
                    new SlotSnapshot("front-4", rooms.Contains("floor-4"))
                },
                hired ? new[] { "mina", "starter", SecondDefender } : new[] { "mina", "starter" },
                StartingBlueprints, wire ? new[] { Wire } : Array.Empty<string>(), rooms.Except(LegacyRooms))
        {
        }

        private static IReadOnlyList<string> CopyIds(IEnumerable<string> ids)
        {
            var copy = ids.ToArray();
            if (copy.Any(string.IsNullOrWhiteSpace) || copy.Distinct().Count() != copy.Length)
                throw new ArgumentException("IDs must be unique and nonblank.");
            return Array.AsReadOnly(copy);
        }

        // The menu must resolve references without loading scene assets. These are the
        // only supported campaign IDs and starting grants for the first Kaj release.
        private void ValidateKaj()
        {
            if (ShelterId != Kaj || Slots.Count != 4 || !HeroIds.Contains("mina") || !HeroIds.Contains("starter")
                || HeroIds.Any(id => id != "mina" && id != "starter" && id != SecondDefender)
                || !new HashSet<string>(StartingBlueprints).SetEquals(BlueprintIds)
                || UpgradeIds.Any(id => id != Wire) || UnknownRoomIds.Intersect(LegacyRooms).Any())
                throw new ArgumentException("Unresolvable campaign or missing starting grants.");

            var remaining = new HashSet<string> { "front-1", "front-2", "front-3", "front-4" };
            var available = new HashSet<string>(HeroIds);
            var unbuilt = new HashSet<string>(BlueprintIds);
            foreach (var slot in Slots)
            {
                if (slot == null || !remaining.Remove(slot.Id)
                    || (slot.Id == "front-1" && (slot.Blueprint != "command" || slot.Specialist != "mina"))
                    || (!slot.Cleared && (slot.Blueprint != null || slot.Defender != null))
                    || (slot.Blueprint != null && !unbuilt.Remove(slot.Blueprint))
                    || (slot.Specialist != null && (slot.Blueprint == null || !available.Remove(slot.Specialist)))
                    || (slot.Defender != null && !available.Remove(slot.Defender)))
                    throw new ArgumentException("Invalid room, installation or assignment.");
            }
        }
    }
}
