using System.Linq;
using Survive.Supplies;

namespace Survive.Shelter
{
    // RunProgression gates these day transactions while combat is active.
    public sealed class ShelterOperations
    {
        private readonly SupplyWallet _wallet;
        private readonly ShelterState _shelter;
        private readonly HeroRoster _roster;
        private readonly BlueprintProgress _blueprints;

        public ShelterOperations(CampaignProgress campaign)
        {
            _wallet = campaign.Wallet;
            _shelter = campaign.Shelter;
            _roster = campaign.Roster;
            _blueprints = campaign.Blueprints;
        }

        public bool TryClearRoom(string slotId, int currentWave)
        {
            var slot = _shelter.GetSlot(slotId);
            if (slot == null || slot.IsCleared || currentWave < slot.Definition.UnlockWave ||
                !_wallet.TrySpend(slot.Definition.ClearCost))
                return false;

            slot.Clear();
            return true;
        }

        public bool TryHire(string heroId)
        {
            var hero = _shelter.Rules.Heroes.FirstOrDefault(h => h.Id == heroId);
            return hero != null && TryHire(heroId, hero.HireCost);
        }

        internal bool TryHire(string heroId, int cost)
        {
            if (_roster.Contains(heroId) || cost <= 0 || !_wallet.TrySpend(cost))
                return false;

            _roster.Recruit(heroId);
            return true;
        }

        public bool TryBuild(string slotId, string blueprintId) =>
            TryInstall(slotId, blueprintId, RoomStatus.Empty);

        public bool TryRetrofit(string slotId, string blueprintId) =>
            TryInstall(slotId, blueprintId, RoomStatus.Built);

        private bool TryInstall(string slotId, string blueprintId, RoomStatus required)
        {
            var slot = _shelter.GetSlot(slotId);
            if (slot == null || slot.Definition.IsFixed || slot.Status != required ||
                !_blueprints.IsUnlocked(blueprintId) || _shelter.Slots.Any(s => s.BlueprintId == blueprintId))
                return false;

            var blueprint = _shelter.Rules.Blueprints.FirstOrDefault(b => b.Id == blueprintId);
            if (blueprint == null || !_wallet.TrySpend(required == RoomStatus.Empty
                    ? blueprint.BuildCost : blueprint.RetrofitCost))
                return false;

            slot.BlueprintId = blueprintId;
            return true;
        }

        public bool TryDismantle(string slotId)
        {
            var slot = _shelter.GetSlot(slotId);
            if (slot == null || slot.Definition.IsFixed || slot.Status != RoomStatus.Built)
                return false;

            slot.SpecialistId = null;
            slot.BlueprintId = null;
            return true;
        }

        public bool TryAssignDefender(string slotId, string heroId, bool reassign = false) =>
            TryAssign(slotId, heroId, false, reassign);

        public bool TryAssignSpecialist(string slotId, string heroId, bool reassign = false) =>
            TryAssign(slotId, heroId, true, reassign);

        public bool CanPlaceDefender(string slotId, string heroId) =>
            TryResolvePlacement(slotId, heroId, out _, out _);

        public bool TryPlaceDefender(string slotId, string heroId)
        {
            if (!TryResolvePlacement(slotId, heroId, out var target, out var source))
                return false;

            // Only another balcony can receive the outgoing defender.
            if (source != null)
            {
                if (source.DefenderId == heroId)
                    source.DefenderId = target.DefenderId;
                else
                    source.SpecialistId = null;
            }
            target.DefenderId = heroId;
            return true;
        }

        private bool TryResolvePlacement(string slotId, string heroId,
            out ShelterRoomSlotState target, out ShelterRoomSlotState source)
        {
            target = _shelter.GetSlot(slotId);
            source = null;
            if (target == null || !target.CanAssignDefender || target.DefenderId == heroId || !_roster.Contains(heroId))
                return false;

            source = FindAssignment(heroId);
            return source == null || !source.Definition.IsFixed || source.SpecialistId != heroId;
        }

        internal bool IsAssigned(string heroId) => FindAssignment(heroId) != null;

        private ShelterRoomSlotState FindAssignment(string heroId)
        {
            for (int i = 0; i < _shelter.Slots.Count; i++)
            {
                var slot = _shelter.Slots[i];
                if (slot.DefenderId == heroId || slot.SpecialistId == heroId)
                    return slot;
            }
            return null;
        }

        private bool TryAssign(string slotId, string heroId, bool specialist, bool reassign)
        {
            var target = _shelter.GetSlot(slotId);
            if (target == null || !_roster.Contains(heroId))
                return false;

            if (specialist
                ? target.Definition.IsFixed || target.Status != RoomStatus.Built || target.SpecialistId != null
                : !target.CanAssignDefender || target.DefenderId != null)
                return false;

            var source = FindAssignment(heroId);
            if (source != null)
            {
                if (!reassign || (source.Definition.IsFixed && source.SpecialistId == heroId))
                    return false;

                if (source.DefenderId == heroId)
                    source.DefenderId = null;
                else
                    source.SpecialistId = null;
            }

            if (specialist)
                target.SpecialistId = heroId;
            else
                target.DefenderId = heroId;

            return true;
        }
    }
}
