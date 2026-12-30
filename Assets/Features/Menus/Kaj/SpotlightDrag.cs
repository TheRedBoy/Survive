using UnityEngine;
using UnityEngine.EventSystems;

namespace Survive.Menus
{
    public sealed class SpotlightDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal NightCommands Commands { get; set; }
        private int? _pointer;

        public void OnBeginDrag(PointerEventData e)
        {
            if (_pointer.HasValue || e.button != PointerEventData.InputButton.Left) return;
            e.eligibleForClick = false;
            _pointer = e.pointerId;
            Commands.StartDrag();
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_pointer == e.pointerId) Commands.Drag(e.position, false);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_pointer != e.pointerId) return;
            _pointer = null;
            Commands.Drag(e.position, true);
        }

        private void OnDisable() => _pointer = null;
    }
}
