using System;
using System.Collections.Generic;
using System.Linq;
using Survive.Enemies;
using Survive.Shelter;
using Survive.Waves;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Survive.Editor.Planner
{
    // Keep unsaved edits off disk even when Unity saves all assets or enters Play Mode.
    [Serializable]
    internal sealed class PlannerDraft : IDisposable
    {
        internal const string Path = "Assets/Features/Waves/Definitions/Campaign.asset";
        [SerializeField] private List<ScriptableObject> _sources = new();
        [SerializeField] private List<ScriptableObject> _copies = new();
        [SerializeField] private List<string> _baseline = new();
        [SerializeField] private List<string> _sourceState = new();

        private void CaptureBaseline()
        {
            _baseline = _copies.Select(c => EditorJsonUtility.ToJson(c)).ToList();
            _sourceState = _sources.Select(s => s ? EditorJsonUtility.ToJson(s) : "").ToList();
        }

        internal bool HasExternalChanges()
        {
            for (int i = 0; i < _sourceState.Count; i++)
                if (_sourceState[i] != "" && (!_sources[i] || EditorJsonUtility.ToJson(_sources[i]) != _sourceState[i]))
                    return true;
            return false;
        }

        internal bool IsModified()
        {
            for (int i = 0; i < _copies.Count; i++)
            {
                if (_copies[i] is WaveDefinition wave && !Campaign.Waves.Contains(wave)) continue;
                if (i >= _baseline.Count || EditorJsonUtility.ToJson(_copies[i]) != _baseline[i]) return true;
            }
            return false;
        }
        internal WaveCampaign Campaign => _copies.OfType<WaveCampaign>().FirstOrDefault();
        internal List<EnemyDefinition> Enemies => _copies.OfType<EnemyDefinition>().ToList();
        internal IEnumerable<WeaponDefinition> Guns => _copies.OfType<WeaponDefinition>().OrderBy(g => g.name);

        internal bool DiscoverGuns()
        {
            bool added = false;
            foreach (string id in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets" }))
            {
                var gun = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(id));
                if (!gun || _sources.Contains(gun)) continue;
                // New unsaved zombies and waves may have no baseline yet. Keep them marked as edits.
                while (_baseline.Count < _copies.Count)
                {
                    _baseline.Add("");
                    _sourceState.Add("");
                }
                _baseline.Add(EditorJsonUtility.ToJson(Copy(gun)));
                _sourceState.Add(EditorJsonUtility.ToJson(gun));
                added = true;
            }
            return added;
        }

        internal void Load(string campaignPath = Path, string enemyFolder = "Assets/Features/Enemies")
        {
            var campaign = AssetDatabase.LoadAssetAtPath<WaveCampaign>(campaignPath);
            if (!campaign) return;
            DiscoverGuns();
            foreach (var enemy in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { enemyFolder })
                         .Select(id => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                         .Where(e => e).OrderByDescending(e => e.Id == "walker").ThenBy(e => e.DisplayName))
                Copy(enemy);
            foreach (var wave in campaign.Waves.Where(w => w).Distinct())
            {
                foreach (var group in wave.Groups)
                    if (group.Enemy && !_sources.Contains(group.Enemy)) Copy(group.Enemy);
                Remap(Copy(wave), _sources, _copies);
            }
            Remap(Copy(campaign), _sources, _copies);
            CaptureBaseline();
        }

        private T Copy<T>(T source) where T : ScriptableObject
        {
            var copy = Object.Instantiate(source);
            copy.name = source.name;
            copy.hideFlags = HideFlags.HideAndDontSave;
            _copies.Add(copy);
            _sources.Add(source);
            return copy;
        }

        internal T Add<T>(T template = null) where T : ScriptableObject
        {
            var copy = template ? Object.Instantiate(template) : ScriptableObject.CreateInstance<T>();
            copy.hideFlags = HideFlags.HideAndDontSave;
            _copies.Add(copy);
            _sources.Add(null);
            return copy;
        }

        private static void Remap(ScriptableObject target, List<ScriptableObject> from, List<ScriptableObject> to)
        {
            using var data = new SerializedObject(target);
            var field = data.GetIterator();
            while (field.Next(true))
            {
                if (field.propertyType != SerializedPropertyType.ObjectReference ||
                    !(field.objectReferenceValue is ScriptableObject reference)) continue;
                int index = from.IndexOf(reference);
                if (index >= 0) field.objectReferenceValue = to[index];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        internal string Error()
        {
            if (!Campaign) return "Campaign.asset is missing.";
            foreach (var gun in Guns)
            {
                string error = gun.ValidationError();
                if (error != null) return $"{gun.name} · {error}";
            }
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var enemy in Enemies)
            {
                string error = enemy.ValidationError();
                if (error != null) return error;
                if (!names.Add(enemy.DisplayName.Trim())) return "Each zombie needs a unique name.";
            }
            return Campaign.ValidationError();
        }

        internal void Save(string enemyFolder = "Assets/Features/Enemies")
        {
            string error = Error();
            if (error != null) throw new InvalidOperationException(error);
            if (HasExternalChanges()) throw new InvalidOperationException("The saved assets changed. Reload the planner first.");

            // Create new assets before resolving their references. Removed waves stay available on disk.
            for (int i = 0; i < _copies.Count; i++)
            {
                if (_sources[i]) continue;
                var copy = _copies[i];
                string path;
                if (copy is EnemyDefinition enemy)
                {
                    string folder = "Zombie_" + enemy.Id.Substring(0, 8);
                    string guid = AssetDatabase.CreateFolder(enemyFolder, folder);
                    if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Could not create " + folder);
                    path = AssetDatabase.GUIDToAssetPath(guid) + "/" + folder + ".asset";
                }
                else
                {
                    int number = Campaign.Waves.ToList().IndexOf((WaveDefinition)copy) + 1;
                    if (number == 0) continue;
                    string campaign = AssetDatabase.GetAssetPath(_sources[_copies.IndexOf(Campaign)]);
                    string directory = campaign.Substring(0, campaign.LastIndexOf('/'));
                    path = AssetDatabase.GenerateUniqueAssetPath($"{directory}/Wave{number:000}.asset");
                }
                var asset = (ScriptableObject)ScriptableObject.CreateInstance(copy.GetType());
                AssetDatabase.CreateAsset(asset, path);
                if (!AssetDatabase.Contains(asset)) throw new InvalidOperationException("Could not create " + path);
                _sources[i] = asset;
                copy.name = asset.name;
            }

            for (int i = 0; i < _copies.Count; i++)
            {
                if (!_sources[i]) continue;
                if (_copies[i] is WeaponDefinition && EditorJsonUtility.ToJson(_copies[i]) == _baseline[i]) continue;
                var temp = Object.Instantiate(_copies[i]);
                try
                {
                    temp.name = _sources[i].name;
                    temp.hideFlags = _sources[i].hideFlags;
                    Remap(temp, _copies, _sources);
                    EditorUtility.CopySerializedIfDifferent(temp, _sources[i]);
                    AssetDatabase.SaveAssetIfDirty(_sources[i]);
                }
                finally { Object.DestroyImmediate(temp); }
            }
            CaptureBaseline();
        }

        public void Dispose()
        {
            foreach (var copy in _copies)
                if (copy) Object.DestroyImmediate(copy);
            _copies.Clear();
            _sources.Clear();
            _baseline.Clear();
            _sourceState.Clear();
        }
    }
}
