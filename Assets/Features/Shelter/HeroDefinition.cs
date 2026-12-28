using UnityEngine;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Hero")]
    public sealed class HeroDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private string _weaponRole;
        [SerializeField, Min(0)] private int _hireCost = 0;
        [SerializeField] private string _signaturePassive;
        [SerializeField] private string _roomSpecialty;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string WeaponRole => _weaponRole;
        public int HireCost => _hireCost;
        public string SignaturePassive => _signaturePassive;
        public string RoomSpecialty => _roomSpecialty;
    }
}
