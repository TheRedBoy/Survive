using System.IO;
using System.Linq;
using Survive.Shared.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Survive.Cutscenes
{
    public static class PageBuilder
    {
        private const string Root = "Assets/Features/Cutscenes/";
        private const string Page = Root + "Pages/OpeningPage1/";

        [MenuItem("Tools/Survive/Build Opening Comic")]
        public static void Build()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(Page + "OpeningPage1Definition.asset");
            if (!page)
            {
                page = ScriptableObject.CreateInstance<ComicPageDefinition>();
                AssetDatabase.CreateAsset(page, Page + "OpeningPage1Definition.asset");
            }
            page.Art = Import("CutscenePage1_TehranTraffic", Vector2.one / 2);
            page.Pixels = new Vector2Int(1344,756);
            page.Duration = 18.20;
            page.MasterAudioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Page + "Audio/CutscenePage1_MasterStereo.wav");
            page.Font = FontAsset();
            page.Font.material.SetFloat("_FaceDilate", .21f);
            EditorUtility.SetDirty(page.Font.material);
            // TMP uses the underline glyph for decoration even on plain text.
            if (!page.Font.characterTable.Any(c => c.unicode == 95))
            {
                var dash = page.Font.glyphTable.First(g => g.index == 0x2014);
                page.Font.characterTable.Add(new TMP_Character(95, page.Font, dash));
                page.Font.ReadFontAssetDefinition();
                EditorUtility.SetDirty(page.Font);
            }
            page.Timeline = ComicTimeline.OpeningPage1();
            page.Panels = new[] { new Rect(26,25,1292,353), new Rect(680,394,638,338), new Rect(26,394,638,338) };
            page.Overlays = new[]
            {
                Make(0, Import("Caption", Vector2.one / 2, ComicOverlayGraphicBuilder.Caption()),
                    new Vector2(1175.5f,57), new Vector2(1172,57), 22.5f, "تهران، اول مهر — ساعت ۱۲:۳۵"),
                Make(1, Import("Mina", new Vector2(263f/278,10f/124), ComicOverlayGraphicBuilder.Bubble(true)),
                    new Vector2(938,485), new Vector2(814,431), 20.5f,
                    "آقا توروخدا بپیچ تو فرعی دیگه!\nیه ربعه زنگشون خورده، داداشم\nکلاس اولیه دم در تنها می‌مونه!"),
                Make(2, Import("Driver", new Vector2(14f/294,10f/124), ComicOverlayGraphicBuilder.Bubble(false)),
                    new Vector2(271,485), new Vector2(404,431), 20.5f,
                    "پرواز کنم آبجی؟ اول مهره،\nترافیکه دیگه! نگاه کن دارم می‌رم،\nاز این سریع‌تر نمی‌شه که!")
            };
            EditorUtility.SetDirty(page);
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            var camera = new GameObject("Comic Camera", typeof(Camera), typeof(AudioListener), typeof(AudioSource));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().orthographic = true;
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<AudioSource>().playOnAwake = false;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var hud = new GameObject("Controls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = page.Pixels;
            scaler.matchWidthOrHeight = 1;
            var skip = new GameObject("Skip", typeof(Image), typeof(Button));
            var rect = (RectTransform)skip.transform;
            rect.SetParent(hud.transform, false);
            rect.anchorMin = rect.anchorMax = Vector2.right;
            rect.sizeDelta = new Vector2(94,48);
            rect.anchoredPosition = new Vector2(-66,42);
            skip.GetComponent<Image>().color = new Color(0,0,0,.54f);
            var label = new GameObject("Label",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(rect,false);
            label.rectTransform.sizeDelta = rect.sizeDelta;
            label.font = page.Font;
            label.fontSize = 24;
            label.alignment = TextAlignmentOptions.Midline;
            label.text = PersianTextShaper.Shape("رد کردن");
            camera.AddComponent<ComicCutscenePlayer>().Configure(page, skip.GetComponent<Button>());
            EditorSceneManager.SaveScene(scene, Root + "Scenes/OpeningCutscenePage1.unity");
            if (!Application.isBatchMode) EditorSceneManager.CloseScene(scene,true);
        }

        private static ComicPageDefinition.Overlay Make(int panel, Sprite sprite, Vector2 anchor,
            Vector2 center, float size, string text) => new ComicPageDefinition.Overlay
        {
            Panel = panel, BelowShade = panel == 0, Background = sprite, Anchor = anchor, TextCenter = center,
            FontSize = size, Text = text, Timing = OverlayTiming.OpeningPage1(panel)
        };

        private static Sprite Import(string name, Vector2 pivot, Texture2D texture = null)
        {
            string path = Page + "Art/" + name + ".png";
            if (texture)
            {
                File.WriteAllBytes(path,texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static TMP_FontAsset FontAsset()
        {
            const string path = "Assets/Features/Shared/UI/Fonts/BMitra SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font) return font;
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Features/Shared/UI/Fonts/BMitra.ttf");
            font = TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,false);
            font.name = "BMitra SDF";
            var characters = Enumerable.Range(32,0xff00-32)
                .Where(c => c < 256 || c >= 0x600 && c < 0x700 || c >= 0xfb50)
                .Select(c => (uint)c).ToArray();
            font.TryAddCharacters(characters, out _);
            AddPunctuation(font,'—',1800);
            AddPunctuation(font,'…',1920);
            font.atlasTexture.Apply();
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(font,path);
            AssetDatabase.AddObjectToAsset(font.atlasTexture,font);
            AssetDatabase.AddObjectToAsset(font.material,font);
            var settings = ScriptableObject.CreateInstance<TMP_Settings>();
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            serialized.FindProperty("m_defaultFontSize").floatValue = 22;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(settings,"Assets/Features/Shared/UI/Resources/TMP Settings.asset");
            AssetDatabase.SaveAssets();
            return font;
        }

        // BMitra lacks these two marks. Reserve free space above the packed glyphs.
        private static void AddPunctuation(TMP_FontAsset font, char mark, int x)
        {
            int y = 2010;
            while (y > 20 && font.glyphTable.Any(g => g.glyphRect.y + g.glyphRect.height > y - 20 &&
                g.glyphRect.y < y + 30 && g.glyphRect.x < x + 74 && g.glyphRect.x + g.glyphRect.width > x - 20))
                y -= 32;
            if (y <= 20)
                throw new System.InvalidOperationException("No free atlas row");
            bool dash = mark == '—';
            int width = dash ? 54 : 48;
            for (int j = -9; j < 19; j++)
            for (int i = -9; i < width + 9; i++)
            {
                float dx = dash ? Mathf.Max(0, Mathf.Abs(i - 27) - 23)
                    : Mathf.Min(Mathf.Abs(i - 5), Mathf.Abs(i - 24), Mathf.Abs(i - 43));
                float distance = Mathf.Sqrt(dx * dx + (j-5)*(j-5));
                font.atlasTexture.SetPixel(x+i,y+j,new Color(1,1,1,Mathf.Clamp01(.5f + ((dash ? 3 : 4)-distance)/20)));
            }
            var glyph = new Glyph(mark,new GlyphMetrics(width,10,3,dash ? 22 : 10,width+6),
                new GlyphRect(x,y,width,10),1,0);
            font.glyphTable.Add(glyph);
            font.characterTable.Add(new TMP_Character(mark,font,glyph));
        }
    }
}
