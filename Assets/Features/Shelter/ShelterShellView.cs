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

        public Bounds Bounds => _silhouette.bounds;
        public RoomSlotView[] Rooms => _rooms;

        public void SignalCommand() => _commander?.TriggerCommandCall();
    }
}
