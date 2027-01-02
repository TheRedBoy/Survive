#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Cutscenes
{
    public sealed class OpeningPage3SceneTests
    {
        private const string Root = "Assets/Features/Cutscenes/";
        private const string Folder = "Logs/CutscenePage3PlayMode";
        private const double CollapsePeak = 10.92088;

        private static ComicPageDefinition LoadPage() => AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(
            Root + "Pages/OpeningPage3/OpeningPage3Definition.asset");

        [UnityTearDown]
        public IEnumerator UnloadComic()
        {
            var scene = SceneManager.GetSceneByName("OpeningCutscenePage3");
            if (!scene.isLoaded) yield break;
            SceneManager.CreateScene("Empty after comic p3");
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator ScenePlaysCollapseShakeAndFramesAllFourLinesThroughPullback()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                Root + "Scenes/OpeningCutscenePage3.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var page = LoadPage();
            var player = Object.FindObjectOfType<ComicCutscenePlayer>();
            Assert.IsTrue(player.IsPlaying);
            var camera = player.GetComponent<Camera>();
            var audio = player.GetComponent<AudioSource>();
            Assert.AreSame(page.MasterAudioClip, audio.clip);
            var bubbles = GameObject.Find("Page").GetComponentsInChildren<CanvasGroup>();
            Assert.AreEqual(4, bubbles.Length);
            int completions = 0;
            player.Completed += () => completions++;
            Directory.CreateDirectory(Folder);
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1344, 756, 24);
            var pixels = new Texture2D(1344, 756, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.aspect = 16f / 9f;

                var shot = page.Timeline.CameraAt(CollapsePeak);
                var shake = page.Timeline.ShakeAt(CollapsePeak);
                Assert.That(shake.sqrMagnitude, Is.GreaterThan(0));
                player.Seek(CollapsePeak);
                var peakPos = camera.transform.position;
                player.EvaluateAtTime(2.5);
                player.EvaluateAtTime(CollapsePeak);
                Assert.AreEqual(peakPos, camera.transform.position);

                Frame(2.5, "BystanderFlee", "01-BystanderFlee.png");
                Frame(7.2, "MinaShock", "02-MinaShock.png");
                Frame(CollapsePeak, null, "03-CollapsePeak.png");
                Frame(12.0, "BystanderRun", "04-BystanderRun.png");
                Frame(15.0, "MinaInstinct", "05-MinaInstinct.png");
                Frame(page.Duration, null, "06-FullPage.png");
                AssertInFrame(camera, (RectTransform)GameObject.Find("Page").transform, page.Duration);
                Assert.IsFalse(player.IsPlaying);
                Assert.IsFalse(audio.isPlaying);
                Assert.AreEqual(1, completions);

                void Frame(double time, string visible, string file)
                {
                    player.Seek(time);
                    Canvas.ForceUpdateCanvases();
                    foreach (var bubble in bubbles)
                    {
                        Assert.AreEqual(bubble.name == visible ? 1f : 0f, bubble.alpha, $"{bubble.name} at {time}s");
                        if (bubble.name == visible) AssertInFrame(camera, (RectTransform)bubble.transform, time);
                    }
                    camera.Render();
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    pixels.Apply();
                    File.WriteAllBytes(Path.Combine(Folder, file), pixels.EncodeToPNG());
                }
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
            }
        }

        private static void AssertInFrame(Camera camera, RectTransform rect, double time)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var point = camera.WorldToViewportPoint(corner);
                Assert.That(point.x, Is.InRange(-.0001f, 1.0001f), $"{rect.name} clipped horizontally at {time}s");
                Assert.That(point.y, Is.InRange(-.0001f, 1.0001f), $"{rect.name} clipped vertically at {time}s");
            }
        }
    }
}
#endif
