using System;
using Survive.Waves;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Menus
{
    internal sealed class NightOverlay : IDisposable
    {
        private readonly FirstWaveController _game;
        private readonly GameObject _root;
        private readonly Material _material;
        private readonly LineRenderer _ray, _impact, _bracket, _target;
        private readonly MeshRenderer _lens;
        private readonly LineRenderer[] _floors;
        private readonly Mesh _beam;
        private readonly Mesh _glow = new Mesh { name = "UV glow" };
        private readonly MeshRenderer _light;
        private const int Columns = 19;
        private readonly float _lensDiameter;
        private readonly Color32[] _activeColors, _previewColors;
        private bool _preview;
        private const int GroundRow = 8;
        private const int Rows = GroundRow + 2;
        private readonly Vector3[] _vertices = new Vector3[Rows * Columns];
        private readonly Vector3 _lamp;
        private static readonly Color ClearShot = new Color32(80, 255, 164, 255);
        private static readonly Color Blocked = new Color32(255, 60, 53, 255);
        private static readonly Color Gold = new Color32(255, 216, 92, 255);

        public NightOverlay(FirstWaveController game, KajTheme theme)
        {
            _game = game;
            _root = new GameObject("Night indicators");
            _root.transform.SetParent(game.transform, true);
            _material = new Material(Shader.Find("Sprites/Default"));
            _ray = Line("Sightline", ClearShot, .043f, 2);
            _target = Line("Aim", ClearShot, .03f, 16);
            _impact = Line("First impact", Gold, .06f, 4);
            _impact.sortingOrder++;
            _floors = new LineRenderer[game.Combat.Posts.Count];
            for (int i = 0; i < _floors.Length; i++)
            {
                var outline = _floors[i] = Line("Post", ClearShot, .026f, 4);
                Rect r = game.Shell.RoomFor(game.Combat.Posts[i].SlotId).WorldBounds;
                outline.SetPosition(0, r.min);
                outline.SetPosition(1, new Vector2(r.xMin, r.yMax));
                outline.SetPosition(2, r.max);
                outline.SetPosition(3, new Vector2(r.xMax, r.yMin));
            }
            _bracket = Line("Street span", theme.UvAccent, .045f, 4);
            _bracket.loop = false;
            _beam = new Mesh { name = "Spotlight cone" };
            _beam.MarkDynamic();
            _lamp = game.Shell.SpotlightLamp;
            _lensDiameter = game.Shell.SpotlightDiameter;
            _lens = CreateLens(theme);
            // Feather both edges and fade the pool past the curb in a single unlit mesh.
            _activeColors = new Color32[_vertices.Length];
            _previewColors = new Color32[_vertices.Length];
            var triangles = new int[(Columns - 1) * (Rows - 1) * 6];
            int t = 0;
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                int i = row * Columns + col;
                float across = 2f * col / (Columns - 1) - 1f;
                float edge = Mathf.Abs(across);
                float intensity = (1f - .25f * edge * edge) *
                    Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.72f, 1, edge));
                float fade = Mathf.Sqrt(row / (float)GroundRow);
                var tint = Color.Lerp(theme.UvAccent, theme.UvBeam, fade);
                float opacity = row < GroundRow ? Mathf.Lerp(.85f, .22f, fade) :
                    row == GroundRow ? .5f : 0;
                tint.a *= opacity * intensity;
                _activeColors[i] = tint;
                tint.a *= theme.UvPreviewOpacity;
                _previewColors[i] = tint;
                if (row == 0 || col == 0) continue;
                triangles[t++] = i - Columns - 1;
                triangles[t++] = i - 1;
                triangles[t++] = i;
                triangles[t++] = i;
                triangles[t++] = i - Columns;
                triangles[t++] = i - Columns - 1;
            }
            _beam.vertices = _vertices;
            _beam.triangles = triangles;
            _beam.colors32 = _activeColors;
            _root.AddComponent<MeshFilter>().sharedMesh = _beam;
            _light = _root.AddComponent<MeshRenderer>();
            _light.sharedMaterial = _material;
            _light.sortingOrder = 50;
            _light.enabled = false;
        }

        private MeshRenderer CreateLens(KajTheme theme)
        {
            // Bake the bright core and soft halo once, using the cone's unlit material.
            const int segments = 24;
            var vertices = new Vector3[1 + segments * 2];
            var colors = new Color32[vertices.Length];
            var indices = new int[segments * 9];
            colors[0] = Color.white;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * _lensDiameter;
                int a = i + 1, b = (i + 1) % segments + 1;
                vertices[a] = radial * .32f;
                vertices[a + segments] = radial * .85f;
                colors[a] = theme.UvAccent;
                var halo = theme.UvBeam;
                halo.a = 0;
                colors[a + segments] = halo;
                int t = i * 9;
                indices[t++] = 0; indices[t++] = b; indices[t++] = a;
                indices[t++] = a; indices[t++] = b; indices[t++] = b + segments;
                indices[t++] = a; indices[t++] = b + segments; indices[t] = a + segments;
            }
            var lens = new GameObject("UV lens");
            lens.transform.SetParent(_root.transform, false);
            lens.transform.position = _lamp;
            _glow.vertices = vertices;
            _glow.colors32 = colors;
            _glow.triangles = indices;
            lens.AddComponent<MeshFilter>().sharedMesh = _glow;
            var renderer = lens.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = 51;
            renderer.enabled = false;
            return renderer;
        }

        private LineRenderer Line(string name, Color color, float width, int count)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(_root.transform, false);
            line.sharedMaterial = _material;
            line.sortingOrder = 60;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width;
            line.positionCount = count;
            line.loop = count > 2;
            line.enabled = false;
            return line;
        }

        public void ClearCommands()
        {
            if (!_root) return;
            _target.enabled = _impact.enabled = _ray.enabled = false;
            foreach (var floor in _floors) floor.enabled = false;
            if (!_game || _game.Abilities.ActiveRemaining <= 0)
                _lens.enabled = _light.enabled = _bracket.enabled = false;
        }

        public void Draw(int floor, bool placing, float x)
        {
            var ability = _game.Abilities;
            bool illuminated = ability.ActiveRemaining > 0;
            _light.enabled = _lens.enabled = _bracket.enabled = placing || illuminated;
            if (_bracket.enabled)
            {
                if (_preview != placing)
                {
                    _preview = placing;
                    _beam.colors32 = placing ? _previewColors : _activeColors;
                }
                float center = placing ? x : ability.Center;
                float radius = placing ? _game.SpotlightRadius : ability.Radius;
                float ground = _game.Combat.AttackSlots[0].position.y;
                Vector3 left = new Vector3(center - radius, ground);
                Vector3 right = new Vector3(center + radius, ground);
                Vector3 axis = new Vector3(center, ground) - _lamp;
                Vector3 aperture = new Vector3(-axis.y, axis.x).normalized * _lensDiameter;
                Vector3 rim = _lamp - aperture * .5f;
                if (_vertices[GroundRow * Columns] != left || _vertices[GroundRow * Columns + Columns - 1] != right)
                {
                    for (int col = 0; col < Columns; col++)
                    {
                        float u = col / (Columns - 1f);
                        var end = Vector3.Lerp(left, right, u);
                        var start = rim + aperture * u;
                        for (int row = 0; row <= GroundRow; row++)
                            _vertices[row * Columns + col] = Vector3.Lerp(start, end, row / (float)GroundRow);
                        _vertices[(GroundRow + 1) * Columns + col] = end + Vector3.down * (.92f * u * (1 - u));
                    }
                    _beam.vertices = _vertices;
                }
                _bracket.SetPosition(0, left + Vector3.up * .18f);
                _bracket.SetPosition(1, left);
                _bracket.SetPosition(2, right);
                _bracket.SetPosition(3, right + Vector3.up * .18f);
            }

            if (floor < 0) return;
            var combat = _game.Combat;
            for (int i = 0; i < _floors.Length; i++)
            {
                var line = _floors[i];
                line.enabled = i == floor || combat.CanMove(floor, i);
                line.startColor = line.endColor = i == floor ? Gold : new Color(.3f, 1, .7f, .55f);
            }
            bool visible = combat.TrySightline(floor, out var from, out var aim, out var hit, out bool blocked);
            _ray.enabled = _target.enabled = visible;
            _impact.enabled = visible && blocked;
            if (!visible) return;
            _target.startColor = _target.endColor = _ray.startColor = _ray.endColor = blocked ? Blocked : ClearShot;
            _ray.SetPosition(0, from);
            _ray.SetPosition(1, aim);
            Ring(_target, aim, .19f);
            if (blocked) Ring(_impact, new Vector2(hit.ImpactX, hit.ImpactY), .12f);
        }

        private static void Ring(LineRenderer line, Vector2 center, float radius)
        {
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * 2 * Mathf.PI / line.positionCount;
                line.SetPosition(i, center + radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
        }

        public void Dispose()
        {
            Object.Destroy(_glow);
            Object.Destroy(_root);
            Object.Destroy(_beam);
            Object.Destroy(_material);
        }
    }
}
