using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Survive.Menus
{
    public sealed class KajDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
    {
        public KajDesk Desk;
        public string Hero;

        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            if (e.button != PointerEventData.InputButton.Left) return;

            var delta = e.position - e.pressPosition;
            var scroll = GetComponentInParent<ScrollRect>();
            if (scroll && scroll.isActiveAndEnabled && scroll.vertical &&
                Mathf.Abs(delta.y) > Mathf.Abs(delta.x) && scroll.content.rect.height > scroll.viewport.rect.height)
            {
                // Let uGUI deliver the rest of this gesture directly to the list.
                e.pointerDrag = scroll.gameObject;
                scroll.OnInitializePotentialDrag(e);
                scroll.OnBeginDrag(e);
                return;
            }

            if (Hero != null) Desk.BeginMove(this, e);
        }

        public void OnDrag(PointerEventData e) => Desk.Drag(this, e);
        public void OnEndDrag(PointerEventData e) => Desk.Drop(this, e);
        public void OnCancel(BaseEventData e) => Desk.CancelMove(this);

        private void OnDisable()
        {
            if (Desk) Desk.CancelMove(this);
        }
    }
}
