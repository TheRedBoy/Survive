using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    // Only the right part of the approved atlas is scenery.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RawImage))]
    public sealed class MenuBackdrop : MonoBehaviour
    {
        private static readonly int MenuTime = Shader.PropertyToID("_MenuTime");
        private static readonly int Hands = Shader.PropertyToID("_MinaHands");

        [SerializeField] private RectTransform _leftFade;
        [SerializeField] private RectTransform _paper;

        private RawImage _image;
        private Material _original;

        internal Material RuntimeMaterial { get; private set; }

        private void OnEnable()
        {
            _image = GetComponent<RawImage>();
            Fit();
            if (!Application.IsPlaying(gameObject)) return;

            _original = _image.material;
            RuntimeMaterial = new Material(_original);
            RuntimeMaterial.SetFloat(MenuTime, Time.unscaledTime);
            // Mina's OnEnable may already have run before the material existed.
            RuntimeMaterial.SetVector(Hands, new Vector4(0f, 0f, 0f, 1f));
            _image.material = RuntimeMaterial;
        }

        private void Update()
        {
            if (RuntimeMaterial) RuntimeMaterial.SetFloat(MenuTime, Time.unscaledTime);
        }

        private void OnDisable()
        {
            if (!RuntimeMaterial) return;
            if (_image && _image.material == RuntimeMaterial) _image.material = _original;
            Destroy(RuntimeMaterial);
            RuntimeMaterial = null;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Fit();
        }

        private void Fit()
        {
            if (!_image || !_image.texture) return;
            var art = _image.rectTransform;
            if (!(art.parent is RectTransform parent)) return;
            Rect bounds = parent.rect;
            if (bounds.height <= 0 || bounds.width <= 0) return;

            const float sceneryStart = 566;
            var atlas = _image.texture;
            float sourceWidth = atlas.width - sceneryStart;
            float availableWidth = bounds.width * (art.anchorMax.x - art.anchorMin.x);
            float fullWidth = bounds.height * sourceWidth / atlas.height;
            float excess = Mathf.Max(0, availableWidth - fullWidth);

            // Changing the artwork offset can trigger another dimensions callback.
            if (art.sizeDelta.x != -excess)
            {
                art.sizeDelta = new Vector2(-excess, art.sizeDelta.y);
                art.anchoredPosition = new Vector2(excess * (1 - art.pivot.x), art.anchoredPosition.y);
            }
            if (_leftFade && _leftFade.anchoredPosition.x != excess)
                _leftFade.anchoredPosition = new Vector2(excess, _leftFade.anchoredPosition.y);
            if (_paper && _paper.sizeDelta.x != excess)
                _paper.offsetMax = new Vector2(excess, _paper.offsetMax.y);

            float width = Mathf.Min(sourceWidth, atlas.height * availableWidth / bounds.height);
            _image.uvRect = new Rect((sceneryStart + (sourceWidth - width) * .53f) / atlas.width,
                0, width / atlas.width, 1);
        }
    }
}
