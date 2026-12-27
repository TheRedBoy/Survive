using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuCatalogTests
    {
        [Test]
        public void SceneRoutesPersistentSourcesToSeparateMixerGroups()
        {
            const string path = "Assets/Features/Menus/Scenes/MainMenu.unity";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var root = scene.GetRootGameObjects().Single(go => go.name == "MenuAudio");
                var sources = root.GetComponentsInChildren<AudioSource>();
                Assert.AreEqual(5, sources.Length);
                var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>("Assets/Features/Menus/Audio/Menu.mixer");
                foreach (var source in sources)
                {
                    string route = source.name switch
                    {
                        "Voice" => "Voice",
                        "Music" => "Music",
                        "Street Battle" => "Ambience",
                        _ => "SFX"
                    };
                    Assert.AreEqual(route == "Music", source.playOnAwake);
                    Assert.AreSame(mixer, source.outputAudioMixerGroup.audioMixer);
                    Assert.AreEqual(route, source.outputAudioMixerGroup.name);
                    Assert.AreEqual(route == "Ambience" || route == "Music", source.loop);
                }
            }
            finally
            {
                if (!alreadyOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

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
            Assert.AreEqual("Assets/Features/Menus/Audio/Suspense.mp3", AssetDatabase.GetAssetPath(config.Music));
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
