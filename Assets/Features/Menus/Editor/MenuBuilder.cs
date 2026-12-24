using Survive.Cutscenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Survive.Menus
{
    public static class MenuBuilder
    {
        private const string Root = "Assets/Features/Menus";
        private const string FontPath = "Assets/Features/Cutscenes/Fonts/BMitra.ttf";
        private static readonly Color Backdrop = new Color32(18, 22, 26, 255);

        public static void Build()
        {
            foreach (string folder in new[] { "Scenes", "Prefabs", "Theme" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + folder))
                    AssetDatabase.CreateFolder(Root, folder);

            const string themePath = Root + "/Theme/MenuTheme.asset";
            var theme = AssetDatabase.LoadAssetAtPath<MenuTheme>(themePath);
            if (!theme)
            {
                theme = ScriptableObject.CreateInstance<MenuTheme>();
                AssetDatabase.CreateAsset(theme, themePath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Backdrop;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var background = CreateCanvas("BackgroundCanvas", 0);
            var fill = Stretch("Backdrop", background).gameObject.AddComponent<Image>();
            fill.color = Backdrop;
            fill.raycastTarget = false;
            var ui = CreateCanvas("InterfaceCanvas", 1);
            ui.gameObject.AddComponent<GraphicRaycaster>();
            var safe = Stretch("SafeArea", ui);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var button = CreateButtonPrefab(theme);
            var view = CreateViewPrefab(theme, button);
            PrefabUtility.InstantiatePrefab(view, safe);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Root + "/Scenes/MainMenu.unity"))
                throw new System.IO.IOException("Could not save MainMenu.unity");
        }

        private static RectTransform CreateCanvas(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            return (RectTransform)root.transform;
        }

        private static GameObject CreateButtonPrefab(MenuTheme theme)
        {
            var rect = Box("MenuButton", null, 480, 92);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = theme.Normal;
            rect.gameObject.AddComponent<Button>().targetGraphic = image;
            Label(Stretch("Label", rect), "بازگشت", 50, theme.Ink);
            return SavePrefab(rect);
        }

        private static GameObject CreateViewPrefab(MenuTheme theme, GameObject prefab)
        {
            var root = Stretch("MainMenuView", null);
            var home = Stretch("Home", root);
            var column = Box("Column", home, 480, 840);
            column.anchorMin = column.anchorMax = new Vector2(.23f, .5f);
            Label(Box("Title", column, 480, 160, 340), "یلدا", 134, theme.Ink);
            Label(Box("Subtitle", column, 480, 56, 226), "YALDA", 36, theme.Ink, true);
            var stack = Box("Actions", column, 480, 602, -119);
            var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 10;
            var buttons = new[]
            {
                Action(stack, "Continue", "ادامه بازی", theme.Primary),
                Action(stack, "NewGame", "بازی جدید", theme.Normal),
                Action(stack, "Endless", "حالت بی‌پایان", theme.Normal),
                Action(stack, "Store", "فروشگاه", theme.Normal),
                Action(stack, "Settings", "تنظیمات", theme.Normal),
                Action(stack, "Credits", "سازندگان", theme.Normal)
            };

            var brand = Box("Brand", home, 200, 200);
            brand.anchorMin = brand.anchorMax = Vector2.right;
            brand.anchoredPosition = new Vector2(-130, 130);
            var logo = Box("RedNinja", brand, 200, 148, 26).gameObject.AddComponent<Image>();
            logo.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Branding/RedNinja.png");
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            var version = Label(Box("Version", brand, 200, 44, -78), "v1.0", 28, theme.Ink, true);

            var panel = Stretch("SecondaryPanel", root);
            var heading = Label(Box("Heading", panel, 720, 140, 90), "تنظیمات", 80, theme.Ink);
            var back = Action(panel, "Back", "بازگشت", theme.Primary);
            back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -90);
            PrefabUtility.RecordPrefabInstancePropertyModifications(back.transform);
            panel.gameObject.SetActive(false);
            root.gameObject.AddComponent<MainMenuView>().Configure(theme, home.gameObject, buttons,
                panel.gameObject, heading, back, version);
            return SavePrefab(root);

            Button Action(Transform parent, string name, string caption, Color color)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = name + "Button";
                var text = instance.GetComponentInChildren<Text>();
                text.text = PersianTextShaper.Shape(caption);
                var image = instance.GetComponent<Image>();
                image.color = color;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(text);
                PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                return instance.GetComponent<Button>();
            }
        }

        private static GameObject SavePrefab(RectTransform root)
        {
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Root + "/Prefabs/" + root.name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
            return saved;
        }

        private static RectTransform Box(string name, Transform parent, float width, float height, float y = 0)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0, y);
            return rect;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var rect = Box(name, parent, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        private static Text Label(RectTransform rect, string caption, int size, Color ink, bool latin = false)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = latin ? Resources.GetBuiltinResource<Font>("Arial.ttf") : AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            text.text = latin ? caption : PersianTextShaper.Shape(caption);
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = ink;
            text.raycastTarget = false;
            return text;
        }
    }
}
