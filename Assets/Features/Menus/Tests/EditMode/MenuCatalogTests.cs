using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuCatalogTests
    {
        [Test]
        public void MenuCatalogKeepsSixDirectedLinesAndSeparateRadioAndStreetEffects()
        {
            var config = AssetDatabase.LoadAssetAtPath<MenuAudioConfig>("Assets/Features/Menus/Audio/MenuAudioConfig.asset");
            Assert.IsNotNull(config);
            var random = new System.Random(1);
            var clips = config.Lines.Select(line => line.PickTake(random)).ToArray();
            Assert.AreEqual(6, clips.Length);
            Assert.AreEqual(6, clips.Distinct().Count());
            Assert.IsTrue(clips.All(clip => clip && clip.length > 0));
            Assert.IsTrue(config.Press && config.Release && config.Street && config.Explosion);
            Assert.AreNotSame(config.Press, config.Release);
            Assert.AreNotSame(config.Street, config.Explosion);
        }

        [Test]
        public void ThemeSuppliesBrandAndButtonArtToGeneratedPrefabs()
        {
            const string root = "Assets/Features/Menus/";
            var theme = AssetDatabase.LoadAssetAtPath<MenuTheme>(root + "Theme/MenuTheme.asset");
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Prefabs/MainMenuView.prefab");
            var logo = view.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i => i.name == "RedNinja");
            Assert.IsNotNull(theme.Logo);
            Assert.AreSame(theme.Logo, logo.sprite);
            Assert.IsNotNull(theme.Brush);
            Assert.AreSame(theme.Brush, view.GetComponentInChildren<UnityEngine.UI.Button>().image.material);
            Assert.AreSame(theme.TitleTexture, view.GetComponentInChildren<UnityEngine.UI.RawImage>().texture);
        }
    }
}
