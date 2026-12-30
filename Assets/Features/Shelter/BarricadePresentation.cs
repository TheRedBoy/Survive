using System;
using UnityEngine;

namespace Survive.Shelter
{
    public sealed class BarricadePresentation : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual;
        [SerializeField] private Sprite[] _tiers;
        [SerializeField] private LineRenderer _cable;
        [SerializeField] private Transform _drum;
        [SerializeField] private Transform _shackle;
        [SerializeField, Tooltip("Rear cable attachment in source pixels from each sprite's bottom left.")]
        private Vector2[] _shacklePixels =
        {
            new Vector2(28, 91), new Vector2(54, 83), new Vector2(55, 86),
            new Vector2(87, 161), new Vector2(86, 158)
        };
        [SerializeField, Min(1)] private int _baseTier = 1;
        [SerializeField, Min(1)] private int _wireTier = 2;

        public SpriteRenderer Visual => _visual;

        public void ShowUpgrade(bool wire) => SetTier(wire ? _wireTier : _baseTier);

        public void SetTier(int tierIndex)
        {
            if (tierIndex < 1 || tierIndex > _tiers.Length)
                throw new ArgumentOutOfRangeException(nameof(tierIndex));

            int index = tierIndex - 1;
            var sprite = _tiers[index];
            _visual.sprite = sprite;
            _shackle.position = _visual.transform.TransformPoint(
                (_shacklePixels[index] - sprite.pivot) / sprite.pixelsPerUnit);
            _cable.SetPosition(0, _drum.position);
            _cable.SetPosition(1, _shackle.position);
        }
    }
}
