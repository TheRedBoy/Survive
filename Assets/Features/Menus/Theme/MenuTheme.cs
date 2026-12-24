using UnityEngine;

namespace Survive.Menus
{
    [CreateAssetMenu(menuName = "Survive/Menu Theme")]
    public sealed class MenuTheme : ScriptableObject
    {
        [SerializeField] private Color _primary = new Color32(163, 35, 25, 255);
        [SerializeField] private Color _normal = Color.clear;
        [SerializeField] private Color _ink = new Color32(245, 228, 188, 255);

        public Color Primary => _primary;
        public Color Normal => _normal;
        public Color Ink => _ink;
    }
}
