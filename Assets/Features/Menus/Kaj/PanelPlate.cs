using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PanelPlate : MaskableGraphic
    {
        private Color _top, _bottom, _edge;
        private float _cut, _stroke;

        public void Style(Color top, Color bottom, Color edge, float cut, float stroke)
        {
            raycastTarget = false;
            _top = top;
            _bottom = bottom;
            _edge = edge;
            _cut = cut;
            _stroke = stroke;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect outer = GetPixelAdjustedRect();
            float limit = Mathf.Min(outer.width, outer.height) * .5f;
            if (limit <= 0) return;

            float cut = Mathf.Clamp(_cut, 0, limit);
            float stroke = Mathf.Clamp(_stroke, 0, limit);
            Rect inner = new Rect(outer.x + stroke, outer.y + stroke,
                outer.width - 2 * stroke, outer.height - 2 * stroke);
            // Offset the diagonal by the same perpendicular distance as the straight sides.
            float insetCut = Mathf.Clamp(cut - (2 - Mathf.Sqrt(2)) * stroke, 0, limit - stroke);

            for (int i = 0; i < 8; i++)
            {
                Vector2 point = Corner(inner, insetCut, i);
                float t = Mathf.InverseLerp(inner.yMin, inner.yMax, point.y);
                mesh.AddVert(point, Color.Lerp(_bottom, _top, t) * color, Vector2.zero);
                if (i >= 2) mesh.AddTriangle(0, i - 1, i);
            }

            if (stroke <= 0) return;
            Color highlight = Color.Lerp(_edge, new Color(1, 1, 1, _edge.a), .22f);
            for (int i = 0; i < 8; i++)
            {
                Color tint = (i < 2 ? highlight : _edge) * color;
                mesh.AddVert(Corner(outer, cut, i), tint, Vector2.zero);
                mesh.AddVert(Corner(inner, insetCut, i), tint, Vector2.zero);
            }

            for (int i = 0; i < 8; i++)
            {
                int a = 8 + i * 2;
                int b = 8 + ((i + 1) % 8) * 2;
                mesh.AddTriangle(a, b, b + 1);
                mesh.AddTriangle(a, b + 1, a + 1);
            }
        }

        private static Vector2 Corner(Rect r, float cut, int index) => index switch
        {
            0 => new Vector2(r.xMin + cut, r.yMax),
            1 => new Vector2(r.xMax - cut, r.yMax),
            2 => new Vector2(r.xMax, r.yMax - cut),
            3 => new Vector2(r.xMax, r.yMin + cut),
            4 => new Vector2(r.xMax - cut, r.yMin),
            5 => new Vector2(r.xMin + cut, r.yMin),
            6 => new Vector2(r.xMin, r.yMin + cut),
            _ => new Vector2(r.xMin, r.yMax - cut)
        };
    }
}
