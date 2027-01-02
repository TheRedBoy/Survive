using UnityEngine;

namespace Survive.Shelter
{
    public sealed class BarricadePresentation : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual;
        [SerializeField] private ShelterPresentationCatalog _catalog;
        [SerializeField] private LineRenderer _cable;
        [SerializeField] private Transform _drum;
        [SerializeField] private Transform _shackle;
        private float[] _strikePixels;

        public SpriteRenderer Visual => _visual;

        public void SetTier(int tierIndex)
        {
            var (sprite, shacklePixels, strikePixels) = _catalog.BarricadeVisual(tierIndex);
            _strikePixels = strikePixels;
            _visual.sprite = sprite;
            _shackle.position = _visual.transform.TransformPoint(
                (shacklePixels - sprite.pivot) / sprite.pixelsPerUnit);
            _cable.SetPosition(0, _drum.position);
            _cable.SetPosition(1, _shackle.position);
        }

        public float? StrikeX(int slot)
        {
            if (_strikePixels == null || slot < 0 || slot >= _strikePixels.Length)
                return null;

            var sprite = _visual.sprite;
            float x = (_strikePixels[slot] - sprite.pivot.x) / sprite.pixelsPerUnit;
            return _visual.transform.TransformPoint(x, 0f, 0f).x;
        }
    }
}
