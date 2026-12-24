using UnityEngine;

namespace Survive.Menus
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastArea;
        private Vector2 _lastSize;

        private void Awake() => _rect = (RectTransform)transform;

        private void OnEnable() => Update();

        private void Update()
        {
            Rect area = Screen.safeArea;
            var size = new Vector2(Screen.width, Screen.height);
            if (area.width <= 0 || area.height <= 0 || size.x <= 0 || size.y <= 0) return;
            if (area == _lastArea && size == _lastSize) return;

            _lastArea = area;
            _lastSize = size;
            _rect.anchorMin = area.min / size;
            _rect.anchorMax = area.max / size;
            _rect.offsetMin = _rect.offsetMax = Vector2.zero;
        }
    }
}
