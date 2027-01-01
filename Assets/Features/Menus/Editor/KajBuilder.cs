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
        private const string ShellPath = "Assets/Features/Shelter/Kaj/KajShell.prefab";
        private const string DayBackdropPath = "Assets/Features/Shelter/Kaj/Art/tehran_kaj_bg_day_v3_final.png";
        private const string NightBackdropPath = "Assets/Features/Shelter/Kaj/Art/tehran_kaj_bg_night_v3_final.png";

        [MenuItem("Survive/Kaj/Install Tehran Backdrop")]
        public static void InstallBackdrop()
        {
            ConfigureBackdropSprite(DayBackdropPath);
            ConfigureBackdropSprite(NightBackdropPath);

            var daySprite = AssetDatabase.LoadAssetAtPath<Sprite>(DayBackdropPath);
            var nightSprite = AssetDatabase.LoadAssetAtPath<Sprite>(NightBackdropPath);
            if (!daySprite || !nightSprite)
                throw new FileNotFoundException("Missing Tehran v3 backdrop sprites.");

            var shellRoot = PrefabUtility.LoadPrefabContents(ShellPath);
            try
            {
                Transform backdropTransform = shellRoot.transform.Find("Backdrop");
                if (!backdropTransform)
                {
                    backdropTransform = new GameObject("Backdrop").transform;
                    backdropTransform.SetParent(shellRoot.transform, false);
                }

                if (!backdropTransform.TryGetComponent(out ShelterBackdrop backdrop))
                    backdrop = backdropTransform.gameObject.AddComponent<ShelterBackdrop>();

                var dayRenderer = EnsureChildSprite(backdropTransform, "DayBackdrop", daySprite, -10);
                var nightRenderer = EnsureChildSprite(backdropTransform, "NightBackdrop", nightSprite, -9);

                using (var serializedBackdrop = new SerializedObject(backdrop))
                {
                    serializedBackdrop.FindProperty("_dayRenderer").objectReferenceValue = dayRenderer;
                    serializedBackdrop.FindProperty("_nightRenderer").objectReferenceValue = nightRenderer;
                    serializedBackdrop.FindProperty("_curbY").floatValue = -3.55f;
                    serializedBackdrop.ApplyModifiedPropertiesWithoutUndo();
                }

                var shellView = shellRoot.GetComponent<ShelterShellView>();
                using (var serializedShell = new SerializedObject(shellView))
                {
                    serializedShell.FindProperty("_backdrop").objectReferenceValue = backdrop;
                    serializedShell.ApplyModifiedPropertiesWithoutUndo();
                }

                backdrop.SetNight(false, immediate: true);
                PrefabUtility.SaveAsPrefabAsset(shellRoot, ShellPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(shellRoot);
            }

            var liveScene = EditorSceneManager.OpenScene(LivePath);
            var street = GameObject.Find("Street - approach from right");
            if (street != null)
            {
                foreach (Transform child in street.transform)
                {
                    if (child.name == "Dusk horizon" ||
                        child.name == "Distant building" ||
                        child.name == "Road surface" ||
                        child.name == "Curb" ||
                        child.name == "Lane stripe" ||
                        child.name == "Approach marker - right to left")
                    {
                        child.gameObject.SetActive(false);
                    }
                }
            }
            if (!EditorSceneManager.SaveScene(liveScene, LivePath))
                throw new IOException(LivePath);

            Build();
        }

        private static void ConfigureBackdropSprite(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 75f;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0f, 110f / 756f);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static SpriteRenderer EnsureChildSprite(Transform parent, string name, Sprite sprite, int sortingOrder)
        {
            Transform child = parent.Find(name);
            if (!child)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            if (!child.TryGetComponent(out SpriteRenderer renderer))
                renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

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
