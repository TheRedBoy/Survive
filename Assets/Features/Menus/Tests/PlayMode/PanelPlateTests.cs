using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class PanelPlateTests
    {
        private sealed class Capture : BaseMeshEffect
        {
            public Mesh Result;
            public override void ModifyMesh(VertexHelper mesh) => mesh.FillMesh(Result);
        }

        [Test]
        public void PlateKeepsItsChamfersGradientAndBorderAfterResize()
        {
            var root = new GameObject("Drawer", typeof(RectTransform), typeof(PanelPlate));
            var mesh = new Mesh();
            try
            {
                var plate = root.GetComponent<PanelPlate>();
                root.AddComponent<Capture>().Result = mesh;
                plate.Style(Color.red, Color.blue, Color.black, 8, 2);
                plate.color = new Color(1, 1, 1, .5f);
                Assert.That(plate.raycastTarget, Is.False);

                foreach (Vector2 size in new[] { new Vector2(380, 640), new Vector2(172, 56) })
                {
                    plate.rectTransform.sizeDelta = size;
                    plate.Rebuild(CanvasUpdate.PreRender);
                    Assert.That((Vector2)mesh.bounds.size, Is.EqualTo(size));
                    Vector3 corner = size * .5f;
                    CollectionAssert.Contains(mesh.vertices, corner - Vector3.right * 8);
                    CollectionAssert.Contains(mesh.vertices, corner - Vector3.up * 8);
                    CollectionAssert.DoesNotContain(mesh.vertices, corner);

                    float area = 0;
                    var vertices = mesh.vertices;
                    var indices = mesh.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        Vector3 a = vertices[indices[i]];
                        Vector3 b = vertices[indices[i + 1]];
                        Vector3 c = vertices[indices[i + 2]];
                        area += Mathf.Abs(Vector3.Cross(b - a, c - a).z) * .5f;
                    }
                    Assert.That(area, Is.EqualTo(size.x * size.y - 2 * 8 * 8).Within(.1f));
                    var colors = mesh.colors32;
                    Assert.That(colors[0].r, Is.EqualTo(255));
                    Assert.That(colors[4].b, Is.EqualTo(255));
                    Assert.That(colors[0].a, Is.InRange((byte)127, (byte)128));
                    Assert.That(vertices[0].y, Is.EqualTo(corner.y - 2));
                }
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(mesh);
            }
        }
    }
}
