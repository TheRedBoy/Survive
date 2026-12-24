using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    // Static UI gradients keep labels and studio branding legible over the scene.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenuFade : MaskableGraphic
    {
        [field: SerializeField] public bool Corner { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            int steps = Corner ? 12 : 1;
            for (int y = 0; y <= steps; y++)
            for (int x = 0; x <= steps; x++)
            {
                float u = (float)x / steps;
                float v = (float)y / steps;
                Color tint = color;
                tint.a *= Corner ? Mathf.SmoothStep(1, 0, Mathf.Max(0, new Vector2(1 - u, v).magnitude - .26f) * 1.35f) : 1 - u;
                mesh.AddVert(new Vector3(r.x + u * r.width, r.y + v * r.height), tint, Vector2.zero);
                if (x == 0 || y == 0) continue;
                int i = mesh.currentVertCount - 1;
                mesh.AddTriangle(i - steps - 2, i - 1, i);
                mesh.AddTriangle(i - steps - 2, i, i - steps - 1);
            }
        }
    }
}

