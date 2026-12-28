using UnityEngine;
using UnityEngine.EventSystems;

namespace Survive.Menus
{
    public sealed class KajDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public KajDesk Desk;
        public string Hero;
        public void OnBeginDrag(PointerEventData e)
        {
            if (Hero == null) return;
            e.eligibleForClick = false;
            Desk.BeginMove(Hero);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e) => Desk.Drag(e.position);
        public void OnEndDrag(PointerEventData e) => Desk.Drop(e.position);
    }
}
