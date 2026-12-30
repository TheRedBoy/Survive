using Survive.Persistence;

namespace Survive.Shelter
{
    public enum RoomStatus { Blocked, Empty, Built }

    public sealed class ShelterRoomSlotState
    {
        private readonly ShelterRoomState _clearance;
        private readonly ShelterState _shelter;

        internal ShelterRoomSlotState(ShelterState shelter, SlotRules definition, SlotSnapshot saved)
        {
            _shelter = shelter;
            Definition = definition;
            _clearance = new ShelterRoomState(saved.Cleared);
            BlueprintId = saved.Blueprint;
            SpecialistId = saved.Specialist;
            DefenderId = saved.Defender;
        }

        public SlotRules Definition { get; }
        public bool IsCleared => _clearance.IsCleared;
        public bool HasUsableBalcony => Definition.HasBalcony && BlockingRoom == null;
        public ShelterRoomSlotState BlockingRoom => _shelter.FirstBlockedRoom(this);
        public bool ClearingOpensBalcony => !IsCleared && _shelter.ClearingOpensBalcony(this);

        internal bool SharesFloorWith(ShelterRoomSlotState other) => this == other ||
            (Definition.FloorNumber > 0 && Definition.FloorNumber == other.Definition.FloorNumber);
        public bool CanAssignDefender => HasUsableBalcony && Definition.CombatPostReady;
        public RoomStatus Status => !IsCleared ? RoomStatus.Blocked :
            BlueprintId == null ? RoomStatus.Empty : RoomStatus.Built;
        public string BlueprintId { get; internal set; }
        public string SpecialistId { get; internal set; }
        public string DefenderId { get; internal set; }

        internal void Clear() => _clearance.TryClear();

        internal SlotSnapshot Snapshot() =>
            new SlotSnapshot(Definition.Id, IsCleared, BlueprintId, SpecialistId, DefenderId);
    }
}
