using UnityEngine;

namespace Survive.Shelter
{
    [DisallowMultipleComponent]
    public sealed class RoomSlotView : MonoBehaviour
    {
        [SerializeField] private string _slotId;
        [SerializeField] private GameObject[] _rubble;
        public string SlotId => _slotId;
        public GameObject[] Rubble => _rubble;

        public void Refresh(ShelterRoomSlotState state)
        {
            foreach (GameObject piece in _rubble)
                piece.SetActive(!state.IsCleared);
        }
    }
}
