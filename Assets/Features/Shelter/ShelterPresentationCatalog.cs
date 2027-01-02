using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Shelter Presentation Catalog")]
    public sealed class ShelterPresentationCatalog : ScriptableObject
    {
        [SerializeField] private ShelterDefinition _shelter;
        [SerializeField] private GameObject _shell;
        [SerializeField] private GameObject _fallbackDefender;
        [SerializeField] private AudioMixerGroup _sfxMixerGroup;
        [SerializeField] private HeroEntry[] _heroes = Array.Empty<HeroEntry>();
        [SerializeField] private RoomEntry[] _rooms = Array.Empty<RoomEntry>();
        [SerializeField] private WeaponPresentation[] _weapons = Array.Empty<WeaponPresentation>();
        [SerializeField] private BarricadeEntry[] _barricades = Array.Empty<BarricadeEntry>();

        public ShelterDefinition Shelter => _shelter;
        public GameObject Shell => _shell;
        public AudioMixerGroup SfxMixerGroup => _sfxMixerGroup;

        public GameObject DefenderPrefab(string heroId) => HeroPrefab(heroId) ?? _fallbackDefender;

        public GameObject HeroPrefab(string heroId)
        {
            foreach (var hero in _heroes)
                if (hero.Definition != null && hero.Definition.Id == heroId)
                    return hero.Prefab;
            return null;
        }

        public GameObject RoomInterior(string blueprintId) => FindRoom(blueprintId)?.Interior;
        public Sprite RoomIcon(string blueprintId) => FindRoom(blueprintId)?.Icon;

        public (Sprite Sprite, Vector2 ShacklePixels, float[] StrikePixels) BarricadeVisual(int tierIndex)
        {
            // An upgrade can change stats without replacing the previous artwork.
            BarricadeEntry visual = null;
            int index = 0;
            foreach (var tier in _shelter.BarricadeChain())
            {
                foreach (var entry in _barricades)
                {
                    if (entry.Tier == tier && entry.Sprite != null)
                    {
                        visual = entry;
                        break;
                    }
                }

                if (++index == tierIndex)
                {
                    if (visual == null)
                        throw new InvalidOperationException($"Missing barricade artwork for {tier.name}.");
                    return (visual.Sprite, visual.ShacklePixels, visual.StrikePixels);
                }
            }
            throw new ArgumentOutOfRangeException(nameof(tierIndex));
        }

        public WeaponPresentation FindWeaponPresentation(string weaponId, string weaponClass = null)
        {
            if (!string.IsNullOrEmpty(weaponId))
            {
                foreach (var entry in _weapons)
                    if (entry?.Weapon != null && entry.Weapon.Id == weaponId)
                        return entry;
            }

            if (!string.IsNullOrEmpty(weaponClass))
            {
                foreach (var entry in _weapons)
                    if (entry?.Weapon != null && entry.Weapon.WeaponClass == weaponClass)
                        return entry;
            }

            return null;
        }

        private RoomEntry FindRoom(string blueprintId)
        {
            foreach (var room in _rooms)
                if (room.Definition != null && room.Definition.Id == blueprintId)
                    return room;
            return null;
        }

        [Serializable]
        private sealed class BarricadeEntry
        {
            public BarricadeTier Tier = null;
            public Sprite Sprite = null;
            [Tooltip("Rear cable attachment in source pixels from the sprite's bottom left.")]
            public Vector2 ShacklePixels = Vector2.zero;
            [Tooltip("Front edge X in source pixels from the left, in attack slot order.")]
            public float[] StrikePixels = Array.Empty<float>();
        }

        [Serializable]
        private sealed class HeroEntry
        {
            public HeroDefinition Definition = null;
            public GameObject Prefab = null;
        }

        [Serializable]
        private sealed class RoomEntry
        {
            public RoomBlueprintDefinition Definition = null;
            public GameObject Interior = null;
            public Sprite Icon = null;
        }
    }
}
