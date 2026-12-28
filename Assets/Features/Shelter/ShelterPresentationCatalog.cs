using System;
using UnityEngine;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Shelter Presentation Catalog")]
    public sealed class ShelterPresentationCatalog : ScriptableObject
    {
        [SerializeField] private ShelterDefinition _shelter;
        [SerializeField] private GameObject _shell;
        [SerializeField] private GameObject _fallbackDefender;
        [SerializeField] private HeroEntry[] _heroes = Array.Empty<HeroEntry>();
        [SerializeField] private RoomEntry[] _rooms = Array.Empty<RoomEntry>();

        public ShelterDefinition Shelter => _shelter;
        public GameObject Shell => _shell;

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

        private RoomEntry FindRoom(string blueprintId)
        {
            foreach (var room in _rooms)
                if (room.Definition != null && room.Definition.Id == blueprintId)
                    return room;
            return null;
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
