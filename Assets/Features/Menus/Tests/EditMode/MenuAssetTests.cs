using System.Linq;
using NUnit.Framework;
using Survive.Shared.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuAssetTests
    {
        private const string Root = "Assets/Features/Menus/";
        private const string ViewPath = Root + "Prefabs/MainMenuView.prefab";

        [Test]
        public void SceneUsesLinkedViewWithinScaledSafeArea()
        {
            const string path = Root + "Scenes/MainMenu.unity";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.AreEqual(1, roots.Count(go => go.GetComponent<EventSystem>() != null));
                var ui = roots.Single(go => go.name == "InterfaceCanvas");
                Assert.IsNotNull(ui.GetComponent<GraphicRaycaster>());
                var scaler = ui.GetComponent<CanvasScaler>();
                Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
                Assert.AreEqual(new Vector2(1920, 1080), scaler.referenceResolution);
                Assert.AreEqual(1f, scaler.matchWidthOrHeight);
                var art = roots.Single(go => go.name == "BackgroundCanvas").GetComponentInChildren<MenuBackdrop>();
                var fades = art.transform.parent.GetComponentsInChildren<MenuFade>();
                Assert.AreEqual(2, fades.Length);
                foreach (var fade in fades) Assert.IsNotNull(fade.GetComponent<CanvasRenderer>());
                var atlas = art.GetComponent<RawImage>().texture;
                Assert.AreEqual(1672, atlas.width);
                Assert.AreEqual(941, atlas.height);
                var title = ui.GetComponentInChildren<RawImage>();
                var paper = art.transform.parent.Find("Painted Paper").GetComponent<RawImage>();
                Assert.AreSame(atlas, title.texture);
                Assert.AreSame(atlas, paper.texture);
                Assert.AreEqual("Survive/Menu Paper", paper.material.shader.name);
                Assert.AreSame(paper.material.shader, title.material.shader);
                Assert.AreEqual(1f, title.material.GetFloat("_Title"));
                Assert.AreEqual(0f, paper.material.GetFloat("_Title"));
                var view = ui.GetComponentInChildren<MainMenuView>();
                Assert.IsNotNull(view.transform.parent.GetComponent<SafeAreaFitter>());
                Assert.AreEqual(ViewPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(view.gameObject));
            }
            finally
            {
                if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LabelsUseThemedFontsWithAllGlyphsAndNoSecondRtlPass()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath);
            var theme = AssetDatabase.LoadAssetAtPath<MenuTheme>(Root + "Theme/MenuTheme.asset");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Features/Shared/UI/Fonts/BMitra SDF.asset"), theme.PersianFont);
            Assert.IsNotNull(theme.VersionFont);
            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.AreEqual(8, root.transform.Find("Home").GetComponentsInChildren<TMP_Text>(true).Length);
            foreach (var label in labels)
            {
                var font = label.name == "Version" ? theme.VersionFont : theme.PersianFont;
                Assert.AreSame(font, label.font, label.name);
                Assert.IsFalse(label.isRightToLeftText);
                Assert.IsFalse(label.enableWordWrapping);
                Assert.IsFalse(label.raycastTarget);
                foreach (char c in label.text)
                    Assert.IsTrue(font.HasCharacter(c), $"{label.name} lacks U+{(int)c:X4}");
            }
        }

        [Test]
        public void PrefabBindsActionsInNavigationOrderAndSharesButtonPrefab()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath);
            var view = new SerializedObject(root.GetComponent<MainMenuView>());
            foreach (string field in new[] { "_theme", "_home", "_panel", "_heading", "_back", "_version" })
                Assert.IsNotNull(view.FindProperty(field).objectReferenceValue, field);

            var stack = root.GetComponentInChildren<VerticalLayoutGroup>();
            var actions = view.FindProperty("_actions");
            string[] names = { "Continue", "NewGame", "Endless", "Store", "Settings", "Credits", "Exit" };
            string[] captions = { "ادامه بازی", "بازی جدید", "حالت بی‌پایان", "فروشگاه", "تنظیمات", "سازندگان", "خروج" };
            Assert.AreEqual(names.Length, actions.arraySize);
            Assert.AreEqual(names.Length, stack.transform.childCount);
            for (int i = 0; i < names.Length; i++)
            {
                var binding = actions.GetArrayElementAtIndex(i);
                Assert.AreEqual(names[i], ((MenuScreenId)binding.FindPropertyRelative("_screen").intValue).ToString());
                var action = (Button)binding.FindPropertyRelative("_button").objectReferenceValue;
                Assert.AreEqual(stack.transform.GetChild(i), action.transform);
                Assert.AreEqual(names[i] + "Button", action.name);
                Assert.AreEqual(PersianTextShaper.Shape(captions[i]), action.GetComponentInChildren<TMP_Text>().text);
            }

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/MenuButton.prefab");
            Assert.IsNotNull(source);
            var buttons = stack.GetComponentsInChildren<Button>(true)
                .Append((Button)view.FindProperty("_back").objectReferenceValue).ToArray();
            Assert.AreEqual(8, buttons.Length);
            foreach (var button in buttons)
                Assert.AreEqual(source, PrefabUtility.GetCorrespondingObjectFromSource(button.gameObject));
            var logo = root.GetComponentsInChildren<Image>().Single(image => image.name == "RedNinja");
            Assert.AreEqual("Assets/Branding/RedNinja.png", AssetDatabase.GetAssetPath(logo.sprite));
        }
    }
}
