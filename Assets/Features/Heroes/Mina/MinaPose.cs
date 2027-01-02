using System.Collections.Generic;
using UnityEngine;

namespace Survive.Heroes
{
    public sealed class MinaPose
    {
        // Source pixels, measured down from the top of the 512px illustration.
        // Follow the transparent channel between the antenna, face and sleeve.
        private static readonly Vector2[] Seam =
        {
            new(305, 0), new(305, 95), new(291, 113), new(288, 135),
            new(291, 144), new(295, 155), new(294, 167), new(297, 185),
            new(297, 209), new(297, 290), new(297, 512)
        };

        private readonly Vector2[] _pixels;
        private readonly bool[] _arm;
        private readonly Vector3[] _vertices;
        private readonly Vector2 _pivot;
        private readonly float _scale;
        public Mesh Mesh { get; }

        public MinaPose(Sprite source)
        {
            _scale = 512f / source.rect.height;
            _pivot = source.pivot * _scale;
            _scale *= source.pixelsPerUnit;
            var points = source.vertices;
            var uv = source.uv;
            var indices = source.triangles;
            var pixels = new List<Vector2>();
            var arms = new List<bool>();
            var coordinates = new List<Vector2>();
            var triangles = new List<int>();
            var polygon = new List<Vector4>(8);
            var buffer = new List<Vector4>(8);
            var sleeve = new List<Vector4>(8);

            // Clip the imported triangles, interpolating their packed UVs even for rotated atlases.
            for (int i = 0; i < indices.Length; i += 3)
            {
                for (int row = 1; row < Seam.Length; row++)
                {
                    Vector2 top = Seam[row - 1], bottom = Seam[row];
                    polygon.Clear();
                    for (int j = 0; j < 3; j++)
                    {
                        int k = indices[i + j];
                        Vector2 p = points[k] * _scale + _pivot;
                        polygon.Add(new Vector4(p.x, 512f - p.y, uv[k].x, uv[k].y));
                    }
                    Clip(polygon, buffer, Vector2.up, top.y);
                    Clip(buffer, polygon, Vector2.down, -bottom.y);
                    if (polygon.Count < 3) continue;

                    var normal = new Vector2(bottom.y - top.y, top.x - bottom.x);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Clip(polygon, buffer, side * normal, side * Vector2.Dot(normal, top));
                        // Keep both ends of the moving sleeve aligned with the stationary jacket.
                        if (side < 0 && top.y >= 144 && bottom.y <= 209)
                        {
                            Clip(buffer, sleeve, Vector2.left, -284);
                            Append(sleeve, false);
                            Clip(buffer, sleeve, Vector2.right, 284);
                            Append(sleeve, false);
                        }
                        else Append(buffer, side > 0);
                    }
                }
            }

            void Append(List<Vector4> section, bool arm)
            {
                int start = pixels.Count;
                foreach (var v in section)
                {
                    pixels.Add(new Vector2(v.x, v.y));
                    coordinates.Add(new Vector2(v.z, v.w));
                    arms.Add(arm);
                }
                for (int j = 2; j < section.Count; j++)
                {
                    triangles.Add(start);
                    triangles.Add(start + j - 1);
                    triangles.Add(start + j);
                }
            }

            _pixels = pixels.ToArray();
            _arm = arms.ToArray();
            _vertices = new Vector3[_pixels.Length];
            var colors = new Color32[_pixels.Length];
            System.Array.Fill(colors, new Color32(255, 255, 255, 255));
            Mesh = new Mesh { name = "Mina radio pose" };
            Mesh.MarkDynamic();
            Sample(1, 0, 0);
            Mesh.SetUVs(0, coordinates);
            Mesh.colors32 = colors;
            Mesh.SetTriangles(triangles, 0);
        }

        private static void Clip(List<Vector4> input, List<Vector4> output, Vector2 normal, float offset)
        {
            output.Clear();
            if (input.Count == 0) return;
            Vector4 a = input[input.Count - 1];
            float da = Vector2.Dot(normal, a) - offset;
            foreach (Vector4 b in input)
            {
                float db = Vector2.Dot(normal, b) - offset;
                if (da * db < 0f)
                    output.Add(Vector4.LerpUnclamped(a, b, da / (da - db)));
                if (db >= 0f) output.Add(b);
                a = b;
                da = db;
            }
        }

        public void Sample(float lift, float breath, float nod)
        {
            float relaxed = 1f - Mathf.Clamp01(lift);
            float angle = relaxed * 46f * Mathf.Deg2Rad;
            // Wrist follows the elbow arc. Counter-rotation keeps the grip and antenna upright.
            Vector2 wrist = 30f * new Vector2(Mathf.Sin(angle), 1f - Mathf.Cos(angle));
            float forearmWidth = 1f / Mathf.Cos(angle) - 1f;
            var head = Quaternion.AngleAxis(nod * 3f, Vector3.forward);
            var neck = new Vector2(253, 117);
            for (int i = 0; i < _pixels.Length; i++)
            {
                Vector2 p = _pixels[i];
                float torso = Mathf.InverseLerp(290, 155, p.y);
                Vector2 delta = torso * new Vector2(-5f * relaxed + breath, -3f * breath);
                // Blend across the joined sleeve below the gap between the arm and chest.
                if (_arm[i] || p.y >= 155f)
                {
                    float arm = _arm[i] ? 1f : Mathf.InverseLerp(284, 294, p.x);
                    delta += wrist * (arm * Mathf.InverseLerp(185, 155, p.y));
                    delta.y += 9f * relaxed * arm * Mathf.InverseLerp(209, 185, p.y);

                    // Preserve the width of the forearm as it tilts away from vertical.
                    float forearm = Mathf.InverseLerp(190, 167, p.y) * Mathf.InverseLerp(145, 165, p.y);
                    delta.x += (p.x - 306f) * forearmWidth * forearm * arm;
                }
                else if (p.y < 144)
                {
                    Vector2 relative = p - neck;
                    delta += ((Vector2)(head * relative) - relative) * Mathf.InverseLerp(144, 113, p.y);
                }
                p += delta;
                _vertices[i] = (new Vector2(p.x, 512f - p.y) - _pivot) / _scale;
            }
            Mesh.vertices = _vertices;
        }
    }
}
