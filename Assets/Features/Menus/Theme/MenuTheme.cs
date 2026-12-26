using UnityEngine;

namespace Survive.Menus
{
    [CreateAssetMenu(menuName = "Survive/Menu Theme")]
    public sealed class MenuTheme : ScriptableObject
    {
        [SerializeField] private Color _primary = new Color32(163, 35, 25, 255);
        [SerializeField] private Color _normal = Color.clear;
        [SerializeField] private Color _ink = new Color32(245, 228, 188, 255);
        [SerializeField] private Font _font;
        [SerializeField] private Sprite _logo;
        [SerializeField] private Material _brush;
        [SerializeField] private Texture2D _titleTexture;
        [SerializeField] private Material _titleMaterial;
        [Tooltip("Title bounds in pixels from the top left of the texture.")]
        [SerializeField] private Rect _titleRegion = new Rect(161, 21, 336, 220);

        public Color Primary => _primary;
        public Color Normal => _normal;
        public Color Ink => _ink;
        public Font Font => _font;
        public Sprite Logo => _logo;
        public Material Brush => _brush;
        public Texture2D TitleTexture => _titleTexture;
        public Material TitleMaterial => _titleMaterial;
        public Rect TitleRegion => _titleRegion;

#if UNITY_EDITOR
        public void FillDefaults(Font font, Sprite logo, Material brush, Texture2D titleTexture, Material titleMaterial)
        {
            if (!_font) _font = font;
            if (!_logo) _logo = logo;
            if (!_brush) _brush = brush;
            if (!_titleTexture) _titleTexture = titleTexture;
            if (!_titleMaterial) _titleMaterial = titleMaterial;
        }
#endif
    }
}
