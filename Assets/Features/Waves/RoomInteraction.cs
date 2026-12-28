using UnityEngine;

namespace Survive.Waves
{
    internal static class RoomInteraction
    {
        public static bool IsRoomTap(Camera camera, Transform origin, Rect area, Vector2 screenPosition)
        {
            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane roomPlane = new Plane(origin.forward, origin.position);
            return roomPlane.Raycast(ray, out float distance)
                && area.Contains(origin.InverseTransformPoint(ray.GetPoint(distance)));
        }

        public static void ReadRoomTap(FirstWaveController wave)
        {
            int touchCount = Input.touchCount;
            for (int i = 0; i < touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && wave.TryClearRoomAt(touch.position))
                {
                    return;
                }
            }

            if (touchCount == 0 && Input.GetMouseButtonDown(0))
            {
                wave.TryClearRoomAt(Input.mousePosition);
            }
        }
    }
}
