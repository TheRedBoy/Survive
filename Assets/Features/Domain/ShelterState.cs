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
                var room = new ShelterRoomSlotState(definition, slot);
                if (slot.Defender != null && room.DefenderId == null)
                    ReleasedDefenderOnLoad = true;
                slots.Add(room);
            }

            Slots = slots.AsReadOnly();
        }

        public bool ReleasedDefenderOnLoad { get; }
        public ShelterRules Rules { get; }
        public IReadOnlyList<ShelterRoomSlotState> Slots { get; }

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
