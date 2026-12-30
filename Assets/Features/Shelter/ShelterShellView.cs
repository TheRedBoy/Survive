using Survive.Heroes;
using UnityEngine;

namespace Survive.Shelter
{
    [DisallowMultipleComponent]
    public sealed class ShelterShellView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _silhouette;
        [SerializeField] private RoomSlotView[] _rooms;
        [SerializeField] private CommanderPresentation _commander;
        [SerializeField] private Vector2 _spotlightLamp = new Vector2(-2.92f, 3f);

        public Vector3 SpotlightLamp => transform.TransformPoint(_spotlightLamp);

        public Bounds Bounds => _silhouette.bounds;
        public RoomSlotView[] Rooms => _rooms;

        public void SignalCommand() => _commander?.TriggerCommandCall();
    }
}
