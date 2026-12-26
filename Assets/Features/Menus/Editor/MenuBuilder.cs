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
        private static readonly Color Backdrop = new Color32(10, 16, 20, 255);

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

            const string atlasPath = Root + "/Art/LastBroadcast.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
            if (atlas.width != 1672 || atlas.height != 941) throw new System.IO.InvalidDataException(atlasPath);
            var smoke = MenuMaterial("Smoke", "Survive/Menu Smoke");
            const string expressionsPath = Root + "/Art/MinaExpressions.png";
            var expressions = AssetDatabase.LoadAssetAtPath<Texture2D>(expressionsPath);
            if (!expressions || expressions.width != 960 || expressions.height != 540)
                throw new System.IO.InvalidDataException(expressionsPath);
            smoke.SetTexture("_MinaExpressions", expressions);
            EditorUtility.SetDirty(smoke);
            var paper = MenuMaterial("Paper", "Survive/Menu Paper");
            var title = MenuMaterial("Title", "Survive/Menu Paper");
            title.SetFloat("_Title", 1);
            var brush = MenuMaterial("Brush", "Survive/Menu Brush");
            brush.SetTexture("_Art", atlas);
            EditorUtility.SetDirty(brush);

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
            var art = Stretch("Mina", background);
            art.anchorMin = new Vector2(.325f, 0);
            Region(art, atlas, 566, 0, 1106, 941);
            art.GetComponent<RawImage>().material = smoke;
            var menuBackdrop = art.gameObject.AddComponent<MenuBackdrop>();
            art.gameObject.AddComponent<MenuRadio>();
            art.gameObject.AddComponent<MenuPower>();
            var mina = art.gameObject.AddComponent<MenuMina>();
            mina.ConfigureLines(
                new VoiceLine(Voice("04-deny-door-lite"), VoiceEmotion.Determined, VoiceEmotion.Angry),
                new VoiceLine(Voice("05-radio-cutout-raw"), VoiceEmotion.Confused, VoiceEmotion.Frustrated, checkRadio: true),
                new VoiceLine(Voice("08-flank-warning-lite"), VoiceEmotion.Alarmed, VoiceEmotion.Urgent),
                new VoiceLine(Voice("09-shelter-call-lite"), VoiceEmotion.Calm, VoiceEmotion.Urgent),
                new VoiceLine(Voice("10-aban-school-lite"), VoiceEmotion.Sad, VoiceEmotion.Scared),
                new VoiceLine(Voice("11-defense-call-lite"), VoiceEmotion.Urgent, VoiceEmotion.Determined));
            const string streetPath = Root + "/Audio/StreetBattle.mp3";
            var battle = AssetDatabase.LoadAssetAtPath<AudioClip>(streetPath);
            if (!battle) throw new System.IO.FileNotFoundException("Missing street ambience", streetPath);
            camera.gameObject.AddComponent<MenuStreetAmbience>().Configure(mina, battle);
            const string explosionPath = Root + "/Audio/Explosion.mp3";
            var explosion = AssetDatabase.LoadAssetAtPath<AudioClip>(explosionPath);
            if (!explosion) throw new System.IO.FileNotFoundException("Missing explosion", explosionPath);
            art.gameObject.AddComponent<MenuExplosion>().Configure(mina, explosion);
            using var radio = new SerializedObject(mina);
            foreach (var cue in new[] { ("_press", "RadioPress"), ("_release", "RadioRelease") })
            {
                string path = $"{Root}/Audio/{cue.Item2}.wav";
                var signal = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!signal) throw new System.IO.FileNotFoundException("Missing radio signal", path);
                radio.FindProperty(cue.Item1).objectReferenceValue = signal;
            }
            radio.ApplyModifiedPropertiesWithoutUndo();
            var fade = Stretch("Left Fade", background);
            fade.anchorMin = new Vector2(.325f, 0);
            fade.anchorMax = new Vector2(.45f, 1);
            AddFade(fade, Backdrop, false);
            var surface = Stretch("Painted Paper", background);
            surface.anchorMax = new Vector2(.42f, 1);
            Region(surface, atlas, 0, 0, atlas.width, atlas.height);
            surface.GetComponent<RawImage>().material = paper;
            using var backdrop = new SerializedObject(menuBackdrop);
            backdrop.FindProperty("_leftFade").objectReferenceValue = fade;
            backdrop.FindProperty("_paper").objectReferenceValue = surface;
            backdrop.ApplyModifiedPropertiesWithoutUndo();
            var shade = Box("Corner Shade", background, 520, 460);
            shade.anchorMin = shade.anchorMax = Vector2.right;
            shade.anchoredPosition = new Vector2(-210, 180);

            AddFade(shade, Color.black, true);
            var ui = CreateCanvas("InterfaceCanvas", 1);
            ui.gameObject.AddComponent<GraphicRaycaster>();
            var safe = Stretch("SafeArea", ui);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var button = CreateButtonPrefab(theme, brush);
            var view = CreateViewPrefab(theme, button, atlas, title);
            PrefabUtility.InstantiatePrefab(view, safe);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Root + "/Scenes/MainMenu.unity"))
                throw new System.IO.IOException("Could not save MainMenu.unity");
        }

        private static AudioClip Voice(string take)
        {
            string path = $"{Root}/Voice/mina-menu-{take}.wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clip) throw new System.IO.FileNotFoundException("Missing Mina recording", path);
            return clip;
        }

        private static Material MenuMaterial(string name, string shaderName)
        {
            string path = Root + "/Theme/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (!shader) throw new System.InvalidOperationException(shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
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
            scaler.matchWidthOrHeight = 1f;
            return (RectTransform)root.transform;
        }

        private static GameObject CreateButtonPrefab(MenuTheme theme, Material brush)
        {
            var rect = Box("MenuButton", null, 510, 104);
            var image = rect.gameObject.AddComponent<Image>();
            image.material = brush;
            image.color = theme.Normal;
            rect.gameObject.AddComponent<Button>().targetGraphic = image;
            Label(Stretch("Label", rect), "بازگشت", 76, theme.Ink).fontStyle = FontStyle.Bold;
            return SavePrefab(rect);
        }

        private static GameObject CreateViewPrefab(MenuTheme theme, GameObject prefab, Texture2D atlas, Material title)
        {
            var root = Stretch("MainMenuView", null);
            var home = Stretch("Home", root);
            var column = Box("Column", home, 510, 960);
            column.anchorMin = column.anchorMax = new Vector2(.20f, .5f);
            var lettering = Box("Title", column, 385, 252, 345);
            Region(lettering, atlas, 161, 21, 336, 220);
            lettering.GetComponent<RawImage>().material = title;
            var stack = Box("Actions", column, 510, 634, -149);
            var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 2;
            var buttons = new[]
            {
                Bind(MenuScreenId.Continue, "ادامه بازی"),
                Bind(MenuScreenId.NewGame, "بازی جدید"),
                Bind(MenuScreenId.Endless, "حالت بی‌پایان"),
                Bind(MenuScreenId.Store, "فروشگاه"),
                Bind(MenuScreenId.Settings, "تنظیمات"),
                Bind(MenuScreenId.Credits, "سازندگان")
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
            var panelShade = panel.gameObject.AddComponent<Image>();
            panelShade.color = new Color(0, 0, 0, .8f);
            var heading = Label(Box("Heading", panel, 720, 140, 90), "تنظیمات", 80, theme.Ink);
            var back = Action(panel, "Back", "بازگشت", theme.Primary);
            back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -90);
            PrefabUtility.RecordPrefabInstancePropertyModifications(back.transform);
            panel.gameObject.SetActive(false);
            root.gameObject.AddComponent<MainMenuView>().Configure(theme, home.gameObject, buttons,
                panel.gameObject, heading, back, version);
            return SavePrefab(root);

            MainMenuView.ScreenBinding Bind(MenuScreenId screen, string caption)
            {
                var color = screen == MenuScreenId.Continue ? theme.Primary : theme.Normal;
                return new MainMenuView.ScreenBinding(screen, Action(stack, screen.ToString(), caption, color));
            }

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

        private static void AddFade(RectTransform rect, Color color, bool corner)
        {
            var graphic = rect.gameObject.AddComponent<MenuFade>();
            graphic.color = color;
            graphic.raycastTarget = false;
            graphic.Corner = corner;
        }

        private static void Region(RectTransform rect, Texture2D atlas, float x, float y, float w, float h)
        {
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = atlas;
            image.uvRect = new Rect(x / atlas.width, 1 - (y + h) / atlas.height, w / atlas.width, h / atlas.height);
            image.raycastTarget = false;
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

