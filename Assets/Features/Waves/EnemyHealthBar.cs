using UnityEngine;

namespace Survive.Waves
{
    internal sealed class EnemyHealthBar
    {
        // Clear the tallest strike pose and fit between the two closest barricade rows.
        private const float HeightAboveFeet = 1.22f;
        private const float HeadOffsetX = -.16f;
        private const float Width = .39f;
        private const float Height = .07f;
        private const float Border = .013f;
        // Each layer spans the three barricade anchors, from -.08 to +.12.
        private const float LayerSpacing = .20f + Height + Border;
        private const float InnerWidth = Width - 2 * Border;
        private const float HoldSeconds = .1f;
        private const float DrainSeconds = .16f;

        private readonly int _maximum;
        private readonly Transform _root;
        private readonly Transform _fill;
        private readonly SpriteRenderer _trail;
        private int _row = -1;
        private float _remaining = 1f;
        private float _trailStart;
        private float _drainAt;
        private bool _draining;

        public Vector3 Position => _root.position;

        public EnemyHealthBar(Transform enemy, Sprite square, int maximum)
        {
            _maximum = maximum;
            _root = new GameObject("Health bar").transform;
            _root.SetParent(enemy, false);
            SetRow(0);
            var track = Layer("Track", new Color32(33, 22, 30, 255), 52);
            track.transform.localScale = new Vector3(Width, Height, 1);
            _trail = Layer("Damage", new Color32(255, 190, 113, 255), 53);
            _trail.enabled = false;
            _fill = Layer("Fill", new Color32(241, 61, 76, 255), 54).transform;
            Resize(_fill, 1f);

            SpriteRenderer Layer(string name, Color32 color, int order)
            {
                var layer = new GameObject(name).AddComponent<SpriteRenderer>();
                layer.transform.SetParent(_root, false);
                layer.sprite = square;
                layer.color = color;
                layer.sortingOrder = order;
                return layer;
            }
        }

        public void SetHealth(int health)
        {
            if (health <= 0)
            {
                _root.gameObject.SetActive(false);
                return;
            }

            _trailStart = _draining ? _trail.transform.localScale.x / InnerWidth : _remaining;
            _remaining = (float)health / _maximum;
            Resize(_fill, _remaining);
            Resize(_trail.transform, _trailStart);
            _trail.enabled = _draining = true;
            _drainAt = Time.time + HoldSeconds;
        }

        private void SetRow(int row)
        {
            if (_row == row) return;
            _row = row;
            _root.localPosition = new Vector3(HeadOffsetX, HeightAboveFeet + row * LayerSpacing, 0f);
        }

        public void UpdateVisuals(int row)
        {
            SetRow(row);
            if (!_draining || Time.time <= _drainAt) return;
            float progress = (Time.time - _drainAt) / DrainSeconds;
            if (progress >= 1f)
                _trail.enabled = _draining = false;
            else
                Resize(_trail.transform, Mathf.Lerp(_trailStart, _remaining, progress));
        }

        private static void Resize(Transform strip, float fraction)
        {
            float width = InnerWidth * fraction;
            strip.localScale = new Vector3(width, Height - 2 * Border, 1);
            strip.localPosition = Vector3.right * ((width - InnerWidth) * .5f);
        }
    }
}
