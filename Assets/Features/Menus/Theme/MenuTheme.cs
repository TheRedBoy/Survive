using TMPro;
using UnityEngine;

namespace Survive.Menus
{
    [CreateAssetMenu(menuName = "Survive/Menu Theme")]
    public sealed class MenuTheme : ScriptableObject
    {
        [SerializeField] private Color _primary = new Color32(163, 35, 25, 255);
        [SerializeField] private Color _normal = Color.clear;
        [SerializeField] private Color _ink = new Color32(245, 228, 188, 255);
        [SerializeField] private TMP_FontAsset _persianFont;
        [SerializeField] private TMP_FontAsset _versionFont;
        [SerializeField] private Sprite _logo;
        [SerializeField] private Material _brush;
        [SerializeField] private Texture2D _titleTexture;
        [SerializeField] private Material _titleMaterial;
        [Tooltip("Title bounds in pixels from the top left of the texture.")]
        [SerializeField] private Rect _titleRegion = new Rect(161, 21, 336, 220);

        public Color Primary => _primary;
        public Color Normal => _normal;
        public Color Ink => _ink;
        public TMP_FontAsset PersianFont => _persianFont;
        public TMP_FontAsset VersionFont => _versionFont;
        public Sprite Logo => _logo;
        public Material Brush => _brush;
        public Texture2D TitleTexture => _titleTexture;
        public Material TitleMaterial => _titleMaterial;
        public Rect TitleRegion => _titleRegion;

#if UNITY_EDITOR
        public void FillDefaults(TMP_FontAsset persianFont, TMP_FontAsset versionFont, Sprite logo,
            Material brush, Texture2D titleTexture, Material titleMaterial)
        {
            if (!_persianFont) _persianFont = persianFont;
            if (!_versionFont) _versionFont = versionFont;
            if (!_logo) _logo = logo;
            if (!_brush) _brush = brush;
            if (!_titleTexture) _titleTexture = titleTexture;
            if (!_titleMaterial) _titleMaterial = titleMaterial;
        }
#endif
    }
}
