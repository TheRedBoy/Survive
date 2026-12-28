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

    public sealed partial class ProgressSnapshot
    {
        public const int CurrentVersion = 2;
        public int Version => CurrentVersion;
        public int WalletBalance { get; }
        public int CurrentWave { get; }
        public string ShelterId { get; }
        public IReadOnlyList<SlotSnapshot> Slots { get; }
        public IReadOnlyList<string> HeroIds { get; }
        public IReadOnlyList<string> BlueprintIds { get; }
        public IReadOnlyList<string> UpgradeIds { get; }
        public IReadOnlyList<string> UnknownRoomIds { get; }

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
            if (string.IsNullOrWhiteSpace(ShelterId) || Slots.Any(slot => slot == null ||
                string.IsNullOrWhiteSpace(slot.Id) || InvalidOptionalId(slot.Blueprint) ||
                InvalidOptionalId(slot.Specialist) || InvalidOptionalId(slot.Defender)) ||
                Slots.Select(slot => slot.Id).Distinct().Count() != Slots.Count ||
                UnknownRoomIds.Intersect(LegacyRooms.Values).Any())
                throw new ArgumentException("Invalid shelter or slot IDs.");
        }

        private static bool InvalidOptionalId(string id) => id != null && string.IsNullOrWhiteSpace(id);

        private static IReadOnlyList<string> CopyIds(IEnumerable<string> ids)
        {
            var copy = ids.ToArray();
            if (copy.Any(string.IsNullOrWhiteSpace) || copy.Distinct().Count() != copy.Length)
                throw new ArgumentException("IDs must be unique and nonblank.");
            return Array.AsReadOnly(copy);
        }
    }
}
