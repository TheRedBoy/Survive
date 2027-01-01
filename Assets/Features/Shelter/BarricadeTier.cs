using UnityEngine;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Barricade Tier")]
    public sealed class BarricadeTier : ScriptableObject
    {
        [SerializeField, Tooltip("Stable save ID. Keep unchanged after release.")]
        private string _id;
        [SerializeField, Min(0)] private int _cost;
        [SerializeField, Min(0), Tooltip("Total extra maximum HP relative to the starting barricade.")]
        private int _healthBonus;
        [SerializeField] private BarricadeTier _next;

        public string Id => _id;
        public int Cost => _cost;
        public int HealthBonus => _healthBonus;
        public BarricadeTier Next => _next;
    }
}
