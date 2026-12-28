using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Survive.Heroes.Editor
{
    public static class ArashPreviewBuilder
    {
        private const string HeroFolder = "Assets/Features/Heroes/Arash/";
        private const string ScenePath = HeroFolder + "Preview/ArashPreview.unity";
        private const string ShelterPath = "Assets/Scenes/ShelterDefense.unity";
        private const float ViewSplit = 0.53125f;
        private const int CaptureWidth = 1280;
        private const int CaptureHeight = 720;
        private const int FramesPerSecond = 24;
        private const string CloseCameraName = "Joint inspection";
        private const string ShelterCameraName = "Shelter scale";

        [MenuItem("Tools/Survive/Arash/Rebuild Preview Scene")]
        public static void BuildScene()
        {
            if (SceneManager.GetSceneByPath(ScenePath).isLoaded)
                throw new InvalidOperationException("Close ArashPreview before rebuilding its scene asset.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFolder + "Arash.prefab");
            if (prefab == null || !prefab.TryGetComponent<ArashRig>(out _))
                throw new InvalidOperationException("Build Arash.prefab before the preview scene.");

            Scene previous = SceneManager.GetActiveScene();
            Scene shelter = SceneManager.GetSceneByPath(ShelterPath);
            bool openedShelter = !shelter.isLoaded;
            if (openedShelter)
                shelter = EditorSceneManager.OpenScene(ShelterPath, OpenSceneMode.Additive);
            Scene stage = default;
            try
            {
                if (shelter.isDirty)
                    throw new InvalidOperationException("Save or close the modified shelter scene before rebuilding the preview.");

                stage = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(stage);
                var shelterObjects = shelter.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .ToArray();
                var room = shelter.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Shelter.RoomSlotView>(true))
                    .Where(view => view.PostAnchor != null)
                    .OrderBy(view => view.PostAnchor.position.y).First();
                Vector3 sole = room.PostAnchor.position;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stage);
                instance.transform.position = sole;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                new GameObject("Half-speed playback").AddComponent<ArashPreviewPlayback>().Bind(instance.GetComponent<ArashRig>());

                // The two cameras see one rig. Built-in layers isolate the studio floor and station art.
                int studioLayer = LayerMask.NameToLayer("Ignore Raycast");
                int stationLayer = LayerMask.NameToLayer("TransparentFX");
                var scenery = new GameObject("Station artwork");
                foreach (string name in new[] { "Tehran police station - approved five-step art", "Sky and street extension", "Street foreground", "Barricade Base" })
                {
                    SpriteRenderer source = shelterObjects.Single(node => node.name == name).GetComponent<SpriteRenderer>();
                    CopyScenery(source, scenery.transform, stationLayer);
                }

                var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Scenes/ShelterBlockoutSquare.png");
                if (square == null)
                    throw new InvalidOperationException("Missing floor guide sprite.");
                var floor = new GameObject("Sole contact line").AddComponent<SpriteRenderer>();
                floor.sprite = square;
                floor.color = new Color32(86, 100, 106, 255);
                floor.sortingOrder = short.MinValue + 1;
                floor.gameObject.layer = studioLayer;
                const float lineWidth = 5f;
                const float lineHeight = 0.006f;
                floor.transform.localScale = new Vector3(lineWidth / square.bounds.size.x, lineHeight / square.bounds.size.y, 1f);
                floor.transform.position = sole + Vector3.down * (0.5f * lineHeight);

                Camera close = MakeCamera(CloseCameraName, new Rect(0f, 0f, ViewSplit, 1f));
                close.backgroundColor = new Color32(146, 158, 163, 255);
                close.transform.position = sole + new Vector3(0.14f, 0.56f, -10f);
                close.orthographicSize = 0.78f;
                close.cullingMask = ~(1 << stationLayer);
                Camera live = shelterObjects.Single(node => node.name == "Main Camera").GetComponent<Camera>();
                Camera game = MakeCamera(ShelterCameraName, new Rect(ViewSplit, 0f, 1f - ViewSplit, 1f));
                game.backgroundColor = live.backgroundColor;
                game.transform.position = new Vector3(sole.x + 0.35f, live.transform.position.y, live.transform.position.z);
                game.orthographicSize = live.orthographicSize;
                game.cullingMask = ~(1 << studioLayer);
                if (!EditorSceneManager.SaveScene(stage, ScenePath))
                    throw new IOException("Unable to save the Arash preview scene.");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                if (stage.IsValid() && stage.isLoaded)
                    EditorSceneManager.CloseScene(stage, true);
                if (openedShelter)
                    EditorSceneManager.CloseScene(shelter, true);
            }
        }

        private static void CopyScenery(SpriteRenderer source, Transform parent, int layer)
        {
            var scenery = new GameObject(source.name);
            scenery.layer = layer;
            scenery.transform.SetParent(parent, false);
            scenery.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            scenery.transform.localScale = source.transform.lossyScale;
            SpriteRenderer copy = scenery.AddComponent<SpriteRenderer>();
            copy.sprite = source.sprite;
            copy.drawMode = source.drawMode;
            copy.size = source.size;
            copy.color = source.color;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;
            copy.sortingOrder = source.sortingOrder;
            copy.sortingLayerID = source.sortingLayerID;
        }

        private static Camera MakeCamera(string name, Rect viewport)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.rect = viewport;
            return camera;
        }

        // Run in a graphics-enabled batch Editor. Both panels retain their live viewport pixel density.
        public static void CaptureLoop()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run CaptureLoop with -batchmode.");
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-arashFrames");
            string folder = index >= 0 ? args[index + 1] : "Logs/ArashFrames";
            Directory.CreateDirectory(folder);

            Scene preview = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject[] roots = preview.GetRootGameObjects();
            ArashPreviewPlayback playback = roots.Select(root => root.GetComponent<ArashPreviewPlayback>()).Single(p => p != null);
            Camera[] cameras = { FindCamera(roots, CloseCameraName), FindCamera(roots, ShelterCameraName) };
            RenderTexture previous = RenderTexture.active;
            var composite = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);
            int frameCount = Mathf.CeilToInt(ArashRig.LoopDuration * FramesPerSecond / playback.Speed);
            try
            {
                foreach (Camera camera in cameras)
                {
                    int width = Mathf.RoundToInt(CaptureWidth * camera.rect.width);
                    camera.targetTexture = RenderTexture.GetTemporary(width, CaptureHeight, 24, RenderTextureFormat.ARGB32);
                    camera.rect = new Rect(0f, 0f, 1f, 1f);
                    camera.aspect = (float)width / CaptureHeight;
                }
                for (int frame = 0; frame < frameCount; frame++)
                {
                    playback.Seek((float)frame / FramesPerSecond);
                    int x = 0;
                    foreach (Camera camera in cameras)
                    {
                        camera.Render();
                        RenderTexture.active = camera.targetTexture;
                        int width = camera.targetTexture.width;
                        composite.ReadPixels(new Rect(0, 0, width, CaptureHeight), x, 0, false);
                        x += width;
                    }
                    File.WriteAllBytes(Path.Combine(folder, $"frame-{frame:D4}.png"), composite.EncodeToPNG());
                }
                Debug.Log($"Captured {frameCount} Arash frames to {Path.GetFullPath(folder)} at {FramesPerSecond} fps.");
            }
            finally
            {
                RenderTexture.active = previous;
                foreach (Camera camera in cameras)
                {
                    RenderTexture texture = camera.targetTexture;
                    camera.targetTexture = null;
                    if (texture != null)
                        RenderTexture.ReleaseTemporary(texture);
                }
                UnityEngine.Object.DestroyImmediate(composite);
            }
        }

        private static Camera FindCamera(IEnumerable<GameObject> roots, string name)
        {
            return roots.Single(root => root.name == name).GetComponent<Camera>();
        }
    }
}
