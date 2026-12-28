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
        [SerializeField, Min(1)] private int _baseTier = 1;
        [SerializeField, Min(1)] private int _wireTier = 2;

        public SpriteRenderer Visual => _visual;

        public void ShowUpgrade(bool wire) => SetTier(wire ? _wireTier : _baseTier);

        public void SetTier(int tierIndex)
        {
            if (tierIndex < 1 || tierIndex > _tiers.Length)
                throw new ArgumentOutOfRangeException(nameof(tierIndex));

            _visual.sprite = _tiers[tierIndex - 1];
            _cable.SetPosition(0, _drum.position);
            _cable.SetPosition(1, _shackle.position);
        }
    }
}
