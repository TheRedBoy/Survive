using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    // Only the right part of the approved atlas is scenery. Keep Mina in frame
    // on tablets and retain the skyline when cropping for wide phones.
    [ExecuteAlways, RequireComponent(typeof(RawImage))]
    public sealed class MenuBackdrop : MonoBehaviour
    {
        private void OnEnable() => Fit();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Fit();
        }

        private void Fit()
        {
            var art = GetComponent<RawImage>();
            if (!art || !art.texture) return;
            Rect bounds = art.rectTransform.rect;
            if (bounds.height <= 0 || bounds.width <= 0) return;
            float sourceWidth = art.texture.width - 566;
            float aspect = bounds.width / bounds.height;
            float width = Mathf.Min(sourceWidth, art.texture.height * aspect);
            float height = width / aspect;
            art.uvRect = new Rect((566 + (sourceWidth - width) * .53f) / art.texture.width,
                (1 - height / art.texture.height) * .94f, width / art.texture.width, height / art.texture.height);
        }
    }
}
