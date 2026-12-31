using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    // Keep the illustration bright on the left, fading into the title background.
    public sealed class DayBanner : RawImage
    {
        [SerializeField] private bool _fadeBothEnds;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            if (_fadeBothEnds)
            {
                AddColumn(0, 0);
                AddColumn(.18f, 1);
                AddColumn(.72f, 1);
                AddColumn(1, 0);
                return;
            }
            AddColumn(0, 1);
            AddColumn(.32f, 1);
            AddColumn(.51f, .27f);
            AddColumn(1, .1f);

            void AddColumn(float t, float opacity)
            {
                var tint = color;
                tint.a *= opacity;
                float x = Mathf.Lerp(rect.xMin, rect.xMax, t);
                float u = Mathf.Lerp(uvRect.xMin, uvRect.xMax, t);
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector2(x, rect.yMin), tint, new Vector2(u, uvRect.yMin));
                mesh.AddVert(new Vector2(x, rect.yMax), tint, new Vector2(u, uvRect.yMax));
                if (i == 0) return;
                mesh.AddTriangle(i - 2, i - 1, i);
                mesh.AddTriangle(i, i - 1, i + 1);
            }
        }
    }
}
