using Survive.Shared.UI;
using Survive.Shelter;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Survive.Menus
{
    public static partial class MenuBuilder
    {
        private const string Root = "Assets/Features/Menus";
        private const string FontPath = "Assets/Features/Shared/UI/Fonts/BMitra SDF.asset";
        private static readonly Color Backdrop = new Color32(10, 16, 20, 255);

        public static void Build()
        {
            var definition = AssetDatabase.LoadAssetAtPath<ShelterDefinition>(
                "Assets/Features/Shelter/Kaj/KajStreetReliefBase.asset");
            if (!definition)
                throw new System.InvalidOperationException("The menu needs a shelter definition to validate saves.");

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
            var title = theme.TitleMaterial;
            if (!title)
            {
                title = MenuMaterial("Title", "Survive/Menu Paper");
                title.SetFloat("_Title", 1);
            }
            var brush = theme.Brush;
            if (!brush)
            {
                brush = MenuMaterial("Brush", "Survive/Menu Brush");
                brush.SetTexture("_Art", atlas);
            }
            theme.FillDefaults(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath),
                theme.VersionFont ? theme.VersionFont : CreateVersionFont(),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Branding/RedNinja.png"), brush, atlas, title);
            if (!theme.PersianFont) throw new System.IO.FileNotFoundException("Missing Persian font", FontPath);
            EditorUtility.SetDirty(theme);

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
            CreateAudio(menuBackdrop);
            art.gameObject.AddComponent<MenuMina>();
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

            var button = CreateButtonPrefab(theme);
            var view = CreateViewPrefab(theme, definition, button);
            PrefabUtility.InstantiatePrefab(view, safe);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Root + "/Scenes/MainMenu.unity"))
                throw new System.IO.IOException("Could not save MainMenu.unity");
        }

        private static void CreateAudio(MenuBackdrop backdrop)
        {
            var config = AssetDatabase.LoadAssetAtPath<MenuAudioConfig>(Root + "/Audio/MenuAudioConfig.asset");
            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(Root + "/Audio/Menu.mixer");
            if (!mixer || !config || !config.Street || !config.Explosion || !config.Press || !config.Release || !config.Music)
                throw new System.IO.InvalidDataException("Menu audio configuration is incomplete.");

            var root = new GameObject("MenuAudio").transform;
            var broadcast = backdrop.gameObject.AddComponent<MenuBroadcast>();
            var signals = Source("Radio Signals", "SFX");
            signals.volume = .45f;
            broadcast.Configure(config, Source("Voice", "Voice"), signals);

            var street = Source("Street Battle", "Ambience");
            street.loop = true;
            street.gameObject.AddComponent<MenuStreetAmbience>().Configure(broadcast, config);
            var blast = Source("Explosion", "SFX");
            blast.gameObject.AddComponent<MenuExplosion>().Configure(broadcast, config, backdrop);

            var music = Source("Music", "Music");
            music.clip = config.Music;
            music.volume = .5f;
            music.loop = true;
            music.playOnAwake = true;

            AudioSource Source(string name, string route)
            {
                var groups = mixer.FindMatchingGroups("Master/" + route);
                if (groups.Length != 1) throw new System.IO.InvalidDataException("Invalid mixer route " + route);
                var child = new GameObject(name);
                child.transform.SetParent(root, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = groups[0];
                return source;
            }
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

        // BMitra has no Latin v. Bake once so version strings never grow an atlas on device.
        private static TMP_FontAsset CreateVersionFont()
        {
            const string path = Root + "/Theme/Version SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font) return font;

            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Features/Shared/UI/Fonts/LiberationSans.ttf");
            font = TMP_FontAsset.CreateFontAsset(source, 48, 5, GlyphRenderMode.SDFAA, 512, 512,
                AtlasPopulationMode.Dynamic, false);
            const string characters = " 0123456789.-+_ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
            if (!font || !font.TryAddCharacters(characters))
                throw new System.InvalidOperationException("Could not bake menu version font.");
            font.name = "Version SDF";
            font.atlasTexture.Apply();
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            return font;
        }

        private static GameObject CreateButtonPrefab(MenuTheme theme)
        {
            var rect = Box("MenuButton", null, 510, 96);
            var image = rect.gameObject.AddComponent<Image>();
            image.material = theme.Brush;
            image.color = theme.Normal;
            rect.gameObject.AddComponent<Button>().targetGraphic = image;
            Label(Stretch("Label", rect), "بازگشت", 76, theme);
            return SavePrefab(rect);
        }

        private static GameObject CreateViewPrefab(MenuTheme theme, ShelterDefinition definition, GameObject prefab)
        {
            var root = Stretch("MainMenuView", null);
            var home = Stretch("Home", root);
            var column = Box("Column", home, 510, 960);
            column.anchorMin = column.anchorMax = new Vector2(.20f, .5f);
            var lettering = Box("Title", column, 385, 252, 345);
            var region = theme.TitleRegion;
            Region(lettering, theme.TitleTexture, region.x, region.y, region.width, region.height);
            lettering.GetComponent<RawImage>().material = theme.TitleMaterial;
            var stack = Box("Actions", column, 510, 684, -174);
            var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 2;
            var view = root.gameObject.AddComponent<MainMenuView>();
            var settings = CreateSettings(view, theme);
            var exit = CreateConfirmation(root, theme, "ExitPanel", "از بازی خارج می‌شوید؟", "خروج",
                out var confirmExit, out var cancelExit);
            UnityEventTools.AddPersistentListener(confirmExit.onClick, view.ConfirmExit);
            UnityEventTools.AddPersistentListener(cancelExit.onClick, view.Back);
            var newGame = CreateConfirmation(root, theme, "NewGamePanel",
                "پیشرفت فعلی از بین می‌رود. ادامه می‌دهید؟", "شروع بازی",
                out var confirmNewGame, out var cancelNewGame);
            UnityEventTools.AddPersistentListener(confirmNewGame.onClick, view.ConfirmNewGame);
            UnityEventTools.AddPersistentListener(cancelNewGame.onClick, view.Back);
            var buttons = new[]
            {
                Bind(MenuScreenId.Continue, "ادامه بازی"),
                Bind(MenuScreenId.NewGame, "بازی جدید", newGame),
                Bind(MenuScreenId.Endless, "حالت بی‌پایان"),
                Bind(MenuScreenId.Store, "فروشگاه"),
                Bind(MenuScreenId.Settings, "تنظیمات", settings),
                Bind(MenuScreenId.Credits, "سازندگان"),
                Bind(MenuScreenId.Exit, "خروج", exit)
            };

            var brand = Box("Brand", home, 200, 200);
            brand.anchorMin = brand.anchorMax = Vector2.right;
            brand.anchoredPosition = new Vector2(-130, 130);
            var logo = Box("RedNinja", brand, 200, 148, 26).gameObject.AddComponent<Image>();
            logo.sprite = theme.Logo;
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            var version = Label(Box("Version", brand, 200, 44, -78), "v1.0", 28, theme, true);

            var panel = Stretch("SecondaryPanel", root);
            var panelShade = panel.gameObject.AddComponent<Image>();
            panelShade.color = new Color(0, 0, 0, .8f);
            var heading = Label(Box("Heading", panel, 720, 140, 90), "تنظیمات", 80, theme);
            var back = Action(panel, "Back", "بازگشت", theme.Primary);
            back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -90);
            PrefabUtility.RecordPrefabInstancePropertyModifications(back.transform);
            panel.gameObject.SetActive(false);
            view.Configure(theme, definition, home.gameObject, buttons,
                panel.gameObject, heading, back, version);
            return SavePrefab(root);

            MainMenuView.ScreenBinding Bind(MenuScreenId screen, string caption, GameObject target = null)
            {
                var color = screen == MenuScreenId.Continue ? theme.Primary : theme.Normal;
                return new MainMenuView.ScreenBinding(screen, Action(stack, screen.ToString(), caption, color), target);
            }

            Button Action(Transform parent, string name, string caption, Color color)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = name + "Button";
                var text = instance.GetComponentInChildren<TMP_Text>();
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

        private static TMP_Text Label(RectTransform rect, string caption, int size, MenuTheme theme, bool latin = false)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = latin ? theme.VersionFont : theme.PersianFont;
            text.text = latin ? caption : PersianTextShaper.Shape(caption);
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.isRightToLeftText = false;
            text.enableWordWrapping = false;
            text.richText = false;
            text.color = theme.Ink;
            text.raycastTarget = false;
            return text;
        }
    }
}
