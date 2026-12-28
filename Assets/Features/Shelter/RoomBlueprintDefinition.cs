using System;
using System.Collections.Generic;
using UnityEngine;

namespace Survive.Shelter
{
    [CreateAssetMenu(menuName = "Survive/Room Blueprint")]
    public sealed class RoomBlueprintDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private bool _unlockedByDefault = true;
        [SerializeField, Min(0)] private int _buildCost = 40;
        [SerializeField, Min(0)] private int _retrofitCost = 20;
        [SerializeField] private string _specialty;
        [SerializeField] private string _skillId;
        [SerializeField] private RoomSkillNodeDefinition[] _nodes = Array.Empty<RoomSkillNodeDefinition>();

        public string Id => _id;
        public string DisplayName => _displayName;
        public bool UnlockedByDefault => _unlockedByDefault;
        public int BuildCost => _buildCost;
        public int RetrofitCost => _retrofitCost;
        public string Specialty => _specialty;
        public string SkillId => _skillId;
        public IReadOnlyList<RoomSkillNodeDefinition> Nodes => Array.AsReadOnly(_nodes);

        [Serializable]
        public sealed class RoomSkillNodeDefinition
        {
            [SerializeField] private string _id;
            [SerializeField] private string _prerequisiteId;
            [SerializeField, Min(0)] private int _cost = 0;

            public string Id => _id;
            public string PrerequisiteId => _prerequisiteId;
            public int Cost => _cost;
        }
    }
}
