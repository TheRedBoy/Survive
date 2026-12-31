using Survive.Domain;
using UnityEngine;

namespace Survive.Shelter
{
    // Pure-data hero asset loaded by MainMenu rules. Do not add visual or audio references here.
    [CreateAssetMenu(menuName = "Survive/Hero")]
    public sealed class HeroDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable hero identifier referenced by save snapshots.")]
        private string _id;
        [SerializeField, Tooltip("Persian display name shown in UI.")]
        private string _displayName;
        [SerializeField, Tooltip("Locked weapon class or non-combat role slug (e.g. commander, rifle, shotgun).")]
        private string _weaponRole;
        [SerializeField, Min(0), Tooltip("Supplies cost to hire or equip this hero.")]
        private int _hireCost = 0;
        [SerializeField, Tooltip("Identifier of the hero's single signature passive trait.")]
        private string _signaturePassive;
        [SerializeField, Tooltip("Preferred room blueprint ID granting a specialty bonus.")]
        private string _roomSpecialty;

        [Header("Stats & Loadout")]
        [SerializeField, Min(1), Tooltip("Hero endurance (استقامت). Used for daytime scavenge and hazard resilience; basic Ch.1 shooting does not drain it.")]
        private int _maxEndurance = 100;
        [SerializeField, Min(TacticalDefender.MinimumTransitSecondsPerFloor), Tooltip("Mid-wave stair transit seconds per floor (>= 1.15s to preserve stairwell swap window).")]
        private float _transitSecondsPerFloor = TacticalDefender.DefaultTransitSecondsPerFloor;
        [SerializeField, Tooltip("Default class-locked pure-data weapon. Leave empty for non-shooters such as Commander or Medic.")]
        private WeaponDefinition _defaultWeapon;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string WeaponRole => _weaponRole;
        public int HireCost => _hireCost;
        public string SignaturePassive => _signaturePassive;
        public string RoomSpecialty => _roomSpecialty;
        public int MaxEndurance => _maxEndurance;
        public float TransitSecondsPerFloor => _transitSecondsPerFloor;
        public WeaponDefinition DefaultWeapon => _defaultWeapon;

        private void OnValidate()
        {
            _transitSecondsPerFloor = Mathf.Max(_transitSecondsPerFloor, TacticalDefender.MinimumTransitSecondsPerFloor);
        }
    }
}
