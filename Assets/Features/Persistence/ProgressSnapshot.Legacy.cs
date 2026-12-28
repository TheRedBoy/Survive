using System;
using System.Collections.Generic;
using System.Linq;

namespace Survive.Persistence
{
    public sealed partial class ProgressSnapshot
    {
        private const string Kaj = "kaj-relief-base";
        private const string Wire = "barbed-wire-01";
        private const string SecondDefender = "defender-02";
        private static readonly string[] StartingBlueprints = { "command", "workshop", "armory" };
        private static readonly Dictionary<string, string> LegacyRooms = new Dictionary<string, string>
        {
            ["front-2"] = "floor-2",
            ["front-3"] = "floor-3",
            ["front-4"] = "floor-4"
        };

        public IReadOnlyList<string> ClearedRoomIds => Array.AsReadOnly(
            Slots.Where(s => s.Cleared && LegacyRooms.ContainsKey(s.Id)).Select(s => LegacyRooms[s.Id])
                .Concat(UnknownRoomIds).ToArray());
        public bool HasBarbedWire => UpgradeIds.Contains(Wire);
        public bool HasHiredFloor2Defender => HeroIds.Contains(SecondDefender);
        public bool IsFloor2DefenderAssigned => Slots.Any(s => s.Id == "front-2" && s.Defender == SecondDefender);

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
                    new SlotSnapshot("front-2", rooms.Contains(LegacyRooms["front-2"]),
                        defender: assigned && rooms.Contains(LegacyRooms["front-2"]) ? SecondDefender : null),
                    new SlotSnapshot("front-3", rooms.Contains(LegacyRooms["front-3"])),
                    new SlotSnapshot("front-4", rooms.Contains(LegacyRooms["front-4"]))
                },
                hired ? new[] { "mina", "starter", SecondDefender } : new[] { "mina", "starter" },
                StartingBlueprints, wire ? new[] { Wire } : Array.Empty<string>(), rooms.Except(LegacyRooms.Values))
        {
        }
    }
}
