using Survive.Heroes;
using UnityEngine;

namespace Survive.Shelter
{
    [DisallowMultipleComponent]
    public sealed class ShelterShellView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _silhouette;
        [SerializeField] private RoomSlotView[] _rooms;
        [SerializeField, Min(0), Tooltip("Width of the right-hand balcony within a front slot, in shell units.")]
        private float _balconyWidth;
        [SerializeField] private CommanderPresentation _commander;
        [SerializeField] private ShelterBackdrop _backdrop;
        [SerializeField, Tooltip("Center of the projector lens in shell coordinates.")]
        private Vector2 _spotlightLamp;
        [SerializeField, Min(.01f), Tooltip("Diameter of the illuminated glass in shell units.")]
        private float _spotlightDiameter = .24f;

        public Vector3 SpotlightLamp => transform.TransformPoint(_spotlightLamp);
        public float SpotlightDiameter => transform.TransformVector(Vector3.up * _spotlightDiameter).magnitude;
        public ShelterBackdrop Backdrop => _backdrop;

        public Bounds Bounds => _silhouette.bounds;
        public RoomSlotView[] Rooms => _rooms;

        public RoomSlotView RoomFor(string slotId)
        {
            foreach (var room in _rooms)
                if (room.SlotId == slotId) return room;
            throw new System.InvalidOperationException($"Missing room view for {slotId} on {name}");
        }

        public Rect BalconyBounds(RoomSlotView room)
        {
            var bounds = room.WorldBounds;
            bounds.xMin = Mathf.Max(bounds.xMin, bounds.xMax - _balconyWidth * transform.lossyScale.x);
            return bounds;
        }

        public void SignalCommand() => _commander?.TriggerCommandCall();
    }
}
