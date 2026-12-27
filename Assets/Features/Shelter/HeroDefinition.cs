using UnityEngine;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Hero")]
    public sealed class HeroDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private GameObject _presentation;
        [SerializeField] private string _weaponRole;
        [SerializeField, Min(0)] private int _hireCost = 0;
        [SerializeField] private string _signaturePassive;
        [SerializeField] private string _roomSpecialty;

        public string Id => _id;
        public GameObject Presentation => _presentation;
        public string WeaponRole => _weaponRole;
        public int HireCost => _hireCost;
        public string SignaturePassive => _signaturePassive;
        public string RoomSpecialty => _roomSpecialty;
    }
}
