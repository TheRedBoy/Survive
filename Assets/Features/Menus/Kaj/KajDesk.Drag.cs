using UnityEngine;
using UnityEngine.EventSystems;

namespace Survive.Menus
{
    public sealed partial class KajDesk
    {
        private KajDrag _source;
        private int _pointerId;

        internal void BeginMove(KajDrag source, PointerEventData e)
        {
            if (_preview || Fighting || !isActiveAndEnabled) return;
            _source = source;
            _pointerId = e.pointerId;
            _moving = source.Hero;
            Ghost.gameObject.SetActive(true);
            Ghost.text = Fa(HeroName(_moving));
            ShowPreview(true);
            Drag(source, e);
        }

        private bool OwnsMove(KajDrag source, PointerEventData e)
        {
            if (_moving == null) return false;
            if (source == _source && source.Hero == _moving && e.pointerId == _pointerId &&
                e.button == PointerEventData.InputButton.Left && !Fighting && !Input.GetKeyDown(KeyCode.Escape))
                return true;

            ShowPreview(false);
            return false;
        }

        internal void Drag(KajDrag source, PointerEventData e)
        {
            if (!OwnsMove(source, e)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position,
                e.pressEventCamera, out var local);
            Ghost.rectTransform.anchoredPosition = local + Vector2.up * Ghost.rectTransform.rect.height;
        }

        internal void Drop(KajDrag source, PointerEventData e)
        {
            if (!OwnsMove(source, e)) return;
            int floor = FloorAt(e.position, e.pressEventCamera);
            if (floor >= 0 && !TouchCancelled(e.pointerId) &&
                Game.TryAssignHero(Game.Shelter.Slots[floor].Definition.Id, _moving, false))
                _floor = floor;

            ShowPreview(false);
        }

        private static bool TouchCancelled(int pointerId)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.fingerId == pointerId) return touch.phase == TouchPhase.Canceled;
            }
            return false;
        }

        private int FloorAt(Vector2 position, Camera uiCamera)
        {
            if (!World.pixelRect.Contains(position)) return -1;

            // Resolve against the framing visible at release, including mid-glide.
            Vector2 point = World.ScreenToWorldPoint(position);
            for (int i = 0; i < Floors.Length; i++)
            {
                if (point.x >= MarkerX && point.x <= RoomRight && Mathf.Abs(point.y - FloorHeights[i]) <= HalfHeight)
                    return i;
                if (RectTransformUtility.RectangleContainsScreenPoint(
                        (RectTransform)Floors[i].Button.transform, position, uiCamera))
                    return i;
            }
            return -1;
        }

        internal void CancelMove(KajDrag source)
        {
            if (_moving != null && _source == source) ShowPreview(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _moving != null) ShowPreview(false);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _moving != null) ShowPreview(false);
        }

        private void EndMove()
        {
            _source = null;
            _moving = null;
            Ghost.gameObject.SetActive(false);
        }
    }
}
