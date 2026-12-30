using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Persistence;

namespace Survive.Shelter
{
    public sealed class ShelterState
    {
        internal ShelterState(ShelterRules rules, ProgressSnapshot saved)
        {
            if (!new CampaignValidator(rules).IsValid(saved))
                throw new ArgumentException("Save does not match the shelter layout.", nameof(saved));

            Rules = rules;
            var slots = new List<ShelterRoomSlotState>();
            foreach (SlotRules definition in rules.Slots)
            {
                SlotSnapshot slot = saved.Slots.Single(s => s.Id == definition.Id);
                slots.Add(new ShelterRoomSlotState(this, definition, slot));
            }

            Slots = slots.AsReadOnly();

            // A saved post can depend on the clearance of a later room on the same floor.
            foreach (var room in slots)
            {
                if (room.DefenderId == null || room.CanAssignDefender)
                    continue;

                room.DefenderId = null;
                ReleasedDefenderOnLoad = true;
            }
        }

        public bool ReleasedDefenderOnLoad { get; }
        public ShelterRules Rules { get; }
        public IReadOnlyList<ShelterRoomSlotState> Slots { get; }

        // Show the player the earliest unlockable obstruction, regardless of slot order.
        internal ShelterRoomSlotState FirstBlockedRoom(ShelterRoomSlotState post)
        {
            ShelterRoomSlotState first = null;
            for (int i = 0; i < Slots.Count; i++)
            {
                var room = Slots[i];
                if (!room.IsCleared && room.SharesFloorWith(post) &&
                    (first == null || room.Definition.UnlockWave < first.Definition.UnlockWave))
                    first = room;
            }
            return first;
        }

        internal bool ClearingOpensBalcony(ShelterRoomSlotState target)
        {
            bool hasBalcony = false;
            foreach (var room in Slots)
            {
                if (!room.SharesFloorWith(target)) continue;
                if (room != target && !room.IsCleared) return false;
                hasBalcony |= room.Definition.HasBalcony;
            }
            return hasBalcony;
        }

        public ShelterRoomSlotState GetSlot(string id)
        {
            for (int i = 0; i < Slots.Count; i++)
            {
                if (Slots[i].Definition.Id == id)
                    return Slots[i];
            }

            return null;
        }
    }
}
