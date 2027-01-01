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

        public SpriteRenderer Visual => _visual;

        public void SetTier(int tierIndex)
        {
            var (sprite, shacklePixels) = _catalog.BarricadeVisual(tierIndex);
            _visual.sprite = sprite;
            _shackle.position = _visual.transform.TransformPoint(
                (shacklePixels - sprite.pivot) / sprite.pixelsPerUnit);
            _cable.SetPosition(0, _drum.position);
            _cable.SetPosition(1, _shackle.position);
        }
    }
}
