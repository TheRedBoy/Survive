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
        private const string LivePath = "Assets/Scenes/ShelterDefense.unity";
        private const string PrefabPath = Root + "KajDesk.prefab";

        [MenuItem("Survive/Kaj/Refresh preview from battle scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && (!EditorUtility.DisplayDialog("Refresh Kaj",
                "Replace the preview scene from ShelterDefense? Existing HUD prefab and theme edits are preserved.",
                "Refresh", "Cancel") || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(LivePath);
            var controller = Object.FindObjectOfType<FirstWaveController>();
            using var properties = new SerializedObject(controller);
            properties.FindProperty("_designPreview").boolValue = true;
            properties.ApplyModifiedPropertiesWithoutUndo();
            BindDesk(controller);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
        }

        private static void BindDesk(FirstWaveController controller)
        {
            var combat = Object.FindObjectOfType<FirstWaveCombat>();
            var camera = Camera.main;
            if (!camera.TryGetComponent(out KajFraming framing)) framing = camera.gameObject.AddComponent<KajFraming>();
            framing.Configure(combat, controller.Shell);
            if (!Object.FindObjectOfType<EventSystem>())
                new GameObject("Kaj input", typeof(EventSystem), typeof(StandaloneInputModule));

            var desk = Object.FindObjectOfType<KajDesk>();
            if (!desk)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab) throw new FileNotFoundException(PrefabPath);
                desk = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<KajDesk>();
            }
            desk.Game = controller;
            desk.Framing = framing;
            desk.World = camera;
            PrefabUtility.RecordPrefabInstancePropertyModifications(desk);
        }
    }
}
