using System.IO;
using Survive.Shelter;
using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace Survive.Menus.Editor
{
    public static class KajBuilder
    {
        private const string Root = "Assets/Features/Menus/Kaj/";
        private const string ScenePath = "Assets/Features/Shelter/Design/Scenes/KajDesign.unity";

        [MenuItem("Survive/Kaj/Refresh preview from battle scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && (!EditorUtility.DisplayDialog("Refresh Kaj",
                "Replace the preview scene from ShelterDefense? Existing HUD prefab and theme edits are preserved.",
                "Refresh", "Cancel") || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/ShelterDefense.unity");
            var controller = Object.FindObjectOfType<FirstWaveController>();
            using var properties = new SerializedObject(controller);
            properties.FindProperty("_designPreview").boolValue = true;
            properties.ApplyModifiedPropertiesWithoutUndo();
            var combat = Object.FindObjectOfType<FirstWaveCombat>();
            using var fields = new SerializedObject(combat);
            Transform Anchor(string key) => ((Component)fields.FindProperty(key).objectReferenceValue).transform;
            var camera = Camera.main;
            var framing = camera.gameObject.AddComponent<KajFraming>();
            framing.Configure(combat, Anchor("_defenderAimPivot"), Anchor("_floor2DefenderAimPivot"),
                Anchor("_zombieTemplate"), fields.FindProperty("_enemyAimOffset").vector2Value,
                fields.FindProperty("_defenderRange").floatValue);
            if (!Object.FindObjectOfType<EventSystem>())
                new GameObject("Kaj input", typeof(EventSystem), typeof(StandaloneInputModule));

            const string prefabPath = Root + "KajDesk.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab) throw new FileNotFoundException(prefabPath);
            var desk = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<KajDesk>();
            desk.Game = controller;
            desk.Framing = framing;
            desk.World = camera;
            PrefabUtility.RecordPrefabInstancePropertyModifications(desk);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
        }
    }
}
