using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Survive.Waves
{
    internal sealed class DamageNumbers
    {
        private const float Lifetime = .68f;
        private const float MergeSeconds = .34f;
        private readonly Label[] _pool = new Label[12];
        private readonly GameObject _root;
        private readonly Material _material;

        public DamageNumbers(Scene scene)
        {
            // Hits outlive the walker, including the last kill before victory.
            _root = new GameObject("Damage numbers");
            SceneManager.MoveGameObjectToScene(_root, scene);
            _material = new Material(TMP_Settings.defaultFontAsset.material);
            _material.EnableKeyword("OUTLINE_ON");
            _material.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(38, 19, 20, 255));
            _material.SetFloat(ShaderUtilities.ID_OutlineWidth, .32f);
        }

        public void Show(Vector3 origin, int amount, int spotlightTarget)
        {
            int slot = -1;
            int oldest = 0;
            int nearby = 0;
            foreach (var label in _pool)
            {
                if (label == null || !label.Active) continue;
                if (spotlightTarget != 0 && label.Target == spotlightTarget && label.Age < MergeSeconds)
                {
                    label.Add(amount);
                    return;
                }
                if (Mathf.Abs(label.Origin.x - origin.x) < .6f) nearby++;
            }

            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] == null || !_pool[i].Active)
                {
                    slot = i;
                    break;
                }
                if (_pool[i].Age > _pool[oldest].Age) oldest = i;
            }

            if (slot < 0) slot = oldest;
            var hit = _pool[slot] ??= new Label(_root.transform, _material);
            float side = nearby % 2 == 0 ? 1f : -1f;
            // Fan a burst left, right, then above the earlier shot as it rises.
            origin.x += side * .14f;
            origin.y += .21f + nearby / 2 * .40f;
            hit.Start(origin, side, amount, spotlightTarget);
        }

        public void Animate()
        {
            foreach (var label in _pool)
                if (label != null && label.Active) label.Animate();
        }

        public void Clear()
        {
            foreach (var label in _pool) label?.Hide();
        }

        public void Dispose()
        {
            Object.Destroy(_root);
            Object.Destroy(_material);
        }

        private sealed class Label
        {
            private readonly TextMeshPro _text;
            private float _start;
            private float _side;
            private int _amount;

            public Vector3 Origin { get; private set; }
            public int Target { get; private set; }
            public float Age => Time.time - _start;
            public bool Active => _text.gameObject.activeSelf;

            public Label(Transform root, Material material)
            {
                _text = new GameObject("Damage number").AddComponent<TextMeshPro>();
                _text.transform.SetParent(root, false);
                _text.fontSharedMaterial = material;
                _text.fontSize = 3.2f;
                _text.fontStyle = FontStyles.Bold;
                _text.color = new Color32(255, 239, 196, 255);
                _text.alignment = TextAlignmentOptions.CenterGeoAligned;
                _text.rectTransform.sizeDelta = new Vector2(3, 1);
                _text.sortingOrder = 55;
            }

            public void Start(Vector3 origin, float side, int amount, int target)
            {
                _start = Time.time;
                _side = side;
                Origin = origin;
                Target = target;
                _amount = 0;
                _text.gameObject.SetActive(true);
                Add(amount);
                Animate();
            }

            public void Add(int amount)
            {
                _amount += amount;
                _text.SetText("{0}", _amount);
            }

            public void Animate()
            {
                float t = Age / Lifetime;
                if (t >= 1f)
                {
                    Hide();
                    return;
                }

                float rise = t * (2f - t);
                _text.transform.position = Origin + new Vector3((_side * .09f - .12f) * rise, .53f * rise, 0);
                float scale = t < .13f ? Mathf.SmoothStep(.74f, 1.15f, t / .13f)
                    : Mathf.SmoothStep(1.15f, 1f, (t - .13f) / .2f);
                _text.transform.localScale = Vector3.one * scale;
                _text.alpha = Mathf.SmoothStep(1, 0, (t - .55f) / .45f);
            }

            public void Hide() => _text.gameObject.SetActive(false);
        }
    }
}
