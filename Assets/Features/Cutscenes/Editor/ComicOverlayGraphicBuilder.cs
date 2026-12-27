using System.Collections.Generic;
using UnityEngine;

namespace Survive.Cutscenes
{
    // Work in top-left page pixels until the final texture upload.
    public static class ComicOverlayGraphicBuilder
    {
        private const int Padding = 10;
        private const int Density = 2;
        private static readonly Color32 Ink = new Color32(30, 27, 24, 255);

        public static Texture2D Caption()
        {
            const int width = 257;
            const int height = 44;
            const float radius = 3;
            var path = new List<Vector2>();
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner == 0 || corner == 3 ? width - radius : radius,
                    corner < 2 ? height - radius : radius);
                for (int i = 0; i <= 12; i++)
                {
                    float angle = (90 * corner + 7.5f * i) * Mathf.Deg2Rad;
                    path.Add(center + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                }
            }
            return Rasterize(path, width, height, true);
        }

        public static Texture2D Bubble(bool mina)
        {
            return mina
                ? Bubble(258, 100, 2.62f, 30, 43, new Vector2(253, 104))
                : Bubble(274, 100, 2.58f, 137, 150, new Vector2(4, 104));
        }

        public static Texture2D Bubble(int width, int height, float exponent,
            float startDegrees, float endDegrees, Vector2 tip)
        {
            if (tip.x < 0 || tip.x > width || tip.y < 0)
                throw new System.ArgumentOutOfRangeException(nameof(tip));
            var path = new List<Vector2>();
            var radii = new Vector2(width * .5f, height * .5f);
            float SignedPower(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 2f / exponent);

            for (int i = 0; i <= 320; i++)
            {
                float angle = Mathf.Lerp(endDegrees, startDegrees + 360, i / 320f) * Mathf.Deg2Rad;
                var unit = new Vector2(SignedPower(Mathf.Cos(angle)), SignedPower(Mathf.Sin(angle)));
                path.Add(radii + Vector2.Scale(radii, unit));
            }

            Vector2 a = path[path.Count - 1];
            Vector2 b = path[0];
            Vector2 midpoint = (a + b) * .5f;
            AddCurve(path, a, Vector2.Lerp(a, tip, .52f) + .16f * (midpoint - a), tip);
            AddCurve(path, tip, Vector2.Lerp(tip, b, .48f) + .16f * (midpoint - b), b);
            return Rasterize(path, width, Mathf.Max(height, Mathf.CeilToInt(tip.y)), false);
        }

        public static Texture2D Starburst(int width, int height, Vector2 tipDirection, int pointCount)
        {
            if (width <= 0) throw new System.ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new System.ArgumentOutOfRangeException(nameof(height));
            if (tipDirection == Vector2.zero) throw new System.ArgumentOutOfRangeException(nameof(tipDirection));
            if (pointCount < 3) throw new System.ArgumentOutOfRangeException(nameof(pointCount));

            // Reserve a strip on the speaker side so only the leading spike reaches that edge.
            const float reserve = .18f;
            var halfSize = new Vector2(width, height) * .5f;
            float edge = Mathf.Max(Mathf.Abs(tipDirection.x / halfSize.x), Mathf.Abs(tipDirection.y / halfSize.y));
            Vector2 offset = tipDirection * ((1 + reserve) / edge);
            Vector2 tip = Vector2.Max(Vector2.zero, Vector2.Min(halfSize * 2, halfSize + offset));
            Vector2 center = tip - offset;
            Vector2 radii = Vector2.Min(center, halfSize * 2 - center);
            var path = new List<Vector2>(pointCount * 2) { tip };
            float start = Mathf.Atan2(tipDirection.y / radii.y, tipDirection.x / radii.x);

            for (int i = 1; i < pointCount * 2; i++)
            {
                float angle = start + i * Mathf.PI / pointCount;
                var ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                // Intersect a rounded rectangle (x^4 + y^4 = 1) to keep the text area wide.
                Vector2 squared = Vector2.Scale(ray, ray);
                float radius = 1f / Mathf.Sqrt(squared.magnitude);
                float scale = i % 2 == 0 ? .96f + .04f * Mathf.Sin(i * 2f) : .78f;
                path.Add(center + Vector2.Scale(radii, ray) * (radius * scale));
            }
            return Rasterize(path, width, height, false);
        }

        private static void AddCurve(List<Vector2> path, Vector2 a, Vector2 control, Vector2 b)
        {
            // Both cubic control points coincide in the reference tail.
            for (int i = 1; i <= 32; i++)
            {
                float t = i / 32f;
                float u = 1 - t;
                path.Add(u * u * u * a + 3 * t * u * control + t * t * t * b);
            }
        }

        private static Texture2D Rasterize(List<Vector2> path, int width, int height, bool caption)
        {
            int columns = (width + 2 * Padding) * Density;
            int rows = (height + 2 * Padding) * Density;
            var pixels = new Color32[columns * rows];
            var crossings = new List<float>();
            var distances = new float[columns];
            var shadow = caption ? new Color32(18, 16, 14, 46) : new Color32(20, 18, 15, 26);
            var border = caption ? new Color32(28, 25, 22, 255) : Ink;
            float strokeRadius = caption ? 1.3f : 1.4f;
            int shadowOffset = caption ? 4 - 5 * columns : 3 - 4 * columns;

            for (int row = 0; row < rows; row++)
            {
                float y = (row + .5f) / Density - Padding;
                crossings.Clear();
                for (int x = 0; x < columns; x++) distances[x] = float.PositiveInfinity;
                Vector2 a = path[path.Count - 1];
                foreach (Vector2 b in path)
                {
                    Vector2 edge = b - a;
                    if ((a.y > y) != (b.y > y))
                        crossings.Add(a.x + (y - a.y) * edge.x / edge.y);

                    // Only pixels within two page units of an edge can receive ink.
                    if (y >= Mathf.Min(a.y, b.y) - 2 && y <= Mathf.Max(a.y, b.y) + 2 && edge.sqrMagnitude > 0)
                    {
                        int first = Mathf.FloorToInt((Mathf.Min(a.x, b.x) + Padding - 2) * Density);
                        int last = Mathf.CeilToInt((Mathf.Max(a.x, b.x) + Padding + 2) * Density);
                        for (int x = first; x <= last; x++)
                        {
                            Vector2 delta = new Vector2((x + .5f) / Density - Padding, y) - a;
                            float t = Mathf.Clamp01(Vector2.Dot(delta, edge) / edge.sqrMagnitude);
                            distances[x] = Mathf.Min(distances[x], (delta - t * edge).magnitude);
                        }
                    }
                    a = b;
                }
                crossings.Sort();
                int crossing = 0;
                for (int x = 0; x < columns; x++)
                {
                    float px = (x + .5f) / Density - Padding;
                    int index = (rows - row - 1) * columns + x;
                    while (crossing < crossings.Count && px >= crossings[crossing]) crossing++;
                    if ((crossing & 1) == 1)
                    {
                        pixels[index + shadowOffset] = shadow;
                        pixels[index] = caption ? CaptionFill(px - (width - 7.5f)) : new Color32(253, 252, 249, 255);
                    }
                    float coverage = Mathf.Clamp01(.5f + Density * (strokeRadius - distances[x]));
                    if (coverage <= 0) continue;
                    Color under = pixels[index];
                    float alpha = coverage + under.a * (1 - coverage);
                    Color result = Color.Lerp(under, border, coverage / alpha);
                    result.a = alpha;
                    pixels[index] = result;
                }
            }
            var texture = new Texture2D(columns, rows, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Color32 CaptionFill(float fromDivider)
        {
            var fill = fromDivider < 0 ? new Color32(251, 246, 234, 255) : new Color32(230, 180, 52, 255);
            return Color32.Lerp(fill, Ink, .5f + Density * (.75f - Mathf.Abs(fromDivider)));
        }
    }
}
