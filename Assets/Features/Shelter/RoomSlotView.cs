using UnityEngine;

namespace Survive.Shelter
{
    [DisallowMultipleComponent]
    public sealed class RoomSlotView : MonoBehaviour
    {
        [SerializeField] private string _slotId;
        [SerializeField] private GameObject[] _rubble;
        [SerializeField] private Transform _postAnchor;
        [SerializeField] private SpriteRenderer _flash;
        [SerializeField] private Rect _bounds;
        public SpriteRenderer Flash => _flash;
        public Transform PostAnchor => _postAnchor;
        public Rect LocalBounds => _bounds;
        public Rect WorldBounds
        {
            get
            {
                Vector2 min = transform.TransformPoint(_bounds.min);
                Vector2 max = transform.TransformPoint(_bounds.max);
                return new Rect(min, max - min);
            }
        }

        public string SlotId => _slotId;
        public GameObject[] Rubble => _rubble;

        public void Refresh(ShelterRoomSlotState state)
        {
            foreach (GameObject piece in _rubble)
                piece.SetActive(!state.IsCleared);
        }
    }
}
