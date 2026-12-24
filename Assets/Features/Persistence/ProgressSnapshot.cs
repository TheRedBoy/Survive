using System;
using System.Collections.Generic;
using System.Linq;

namespace Survive.Persistence
{
    public sealed class ProgressSnapshot
    {
        public const int CurrentVersion = 1;

        public int Version => CurrentVersion;
        public int WalletBalance { get; }
        public int CurrentWave { get; }
        public IReadOnlyList<string> ClearedRoomIds { get; }
        public bool HasBarbedWire { get; }
        public bool HasHiredFloor2Defender { get; }
        public bool IsFloor2DefenderAssigned { get; }

        public ProgressSnapshot(int walletBalance, int currentWave, IEnumerable<string> clearedRoomIds,
            bool hasBarbedWire = false, bool hasHiredFloor2Defender = false,
            bool isFloor2DefenderAssigned = false)
        {
            if (walletBalance < 0)
                throw new ArgumentOutOfRangeException(nameof(walletBalance));
            if (currentWave < 1)
                throw new ArgumentOutOfRangeException(nameof(currentWave));

            string[] roomIds = (clearedRoomIds ?? throw new ArgumentNullException(nameof(clearedRoomIds))).ToArray();

            var seenRoomIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string roomId in roomIds)
            {
                if (string.IsNullOrWhiteSpace(roomId) || !seenRoomIds.Add(roomId))
                    throw new ArgumentException("Room IDs must be unique and nonblank.", nameof(clearedRoomIds));
            }

            WalletBalance = walletBalance;
            CurrentWave = currentWave;
            ClearedRoomIds = Array.AsReadOnly(roomIds);
            HasBarbedWire = hasBarbedWire;
            HasHiredFloor2Defender = hasHiredFloor2Defender;
            IsFloor2DefenderAssigned = isFloor2DefenderAssigned;
        }
    }
}
