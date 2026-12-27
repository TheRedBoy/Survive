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
    public sealed class OpeningPage2SceneTests
    {
        private const string Root = "Assets/Features/Cutscenes/";
        private const string Folder = "Logs/CutscenePage2PlayMode";
        private const double Impact = 2.42475;
        private const double DriverShout = 21.3;

        private static ComicPageDefinition LoadPage() => AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(
            Root + "Pages/OpeningPage2/OpeningPage2Definition.asset");

        [UnityTearDown]
        public IEnumerator UnloadComic()
        {
            var scene = SceneManager.GetSceneByName("OpeningCutscenePage2");
            if (!scene.isLoaded) yield break;
            SceneManager.CreateScene("Empty after comic");
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator PlayerCanAwakePlayAndSkipWithoutAButton()
        {
            var page = LoadPage();
            var host = new GameObject("Buttonless comic");
            host.SetActive(false);
            try
            {
                var player = host.AddComponent<ComicCutscenePlayer>();
                player.Configure(page, null);
                host.SetActive(true);
                var audio = host.GetComponent<AudioSource>();
                Assert.AreSame(page.MasterAudioClip, audio.clip);
                int completions = 0;
                player.Completed += () => completions++;
                player.Play();
                Assert.IsTrue(player.IsPlaying);
                player.Skip();
                player.Skip();
                Assert.IsFalse(player.IsPlaying);
                Assert.IsFalse(audio.isPlaying);
                Assert.AreEqual(1, completions);
            }
            finally
            {
                Object.Destroy(host);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScenePlaysRepeatableCollapseAndFramesEachLineThroughPullback()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                Root + "Scenes/OpeningCutscenePage2.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var page = LoadPage();
            var player = Object.FindObjectOfType<ComicCutscenePlayer>();
            Assert.IsTrue(player.IsPlaying);
            var camera = player.GetComponent<Camera>();
            var audio = player.GetComponent<AudioSource>();
            Assert.AreSame(page.MasterAudioClip, audio.clip);
            var bubbles = GameObject.Find("Page").GetComponentsInChildren<CanvasGroup>();
            Assert.AreEqual(6, bubbles.Length);
            int completions = 0;
            player.Completed += () => completions++;
            Directory.CreateDirectory(Folder);
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1344, 756, 24);
            var pixels = new Texture2D(1344, 756, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.aspect = 16f / 9;
                CheckShake(player, camera, page);

                Frame(.95, "MinaShout", "01-Mina.png");
                Frame(Impact, null, "02-Collapse.png");
                Frame(6, "RimMan", "03-RimMan.png");
                Frame(11, "RimWoman", "04-RimWoman.png");
                Frame(14, "Emergency");
                Frame(17, "Warning");
                player.EvaluateAtTime(18.18);
                var warning = GameObject.Find("Warning").GetComponent<CanvasGroup>();
                Assert.That(warning.alpha, Is.InRange(.001f, .999f));
                AssertInFrame(camera, (RectTransform)warning.transform, 18.18);
                Frame(20.51, null);
                Frame(DriverShout, "DriverShout", "05-Driver.png");
                Frame(page.Duration, null, "06-FullPage.png");
                AssertInFrame(camera, (RectTransform)GameObject.Find("Page").transform, page.Duration);
                Assert.IsFalse(player.IsPlaying);
                Assert.IsFalse(audio.isPlaying);
                Assert.AreEqual(1, completions);

                void Frame(double time, string visible, string file = null)
                {
                    player.Seek(time);
                    Canvas.ForceUpdateCanvases();
                    foreach (var bubble in bubbles)
                    {
                        Assert.AreEqual(bubble.name == visible ? 1f : 0f, bubble.alpha, $"{bubble.name} at {time}s");
                        if (bubble.name == visible) AssertInFrame(camera, (RectTransform)bubble.transform, time);
                    }
                    if (file == null) return;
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

        private static void CheckShake(ComicCutscenePlayer player, Camera camera, ComicPageDefinition page)
        {
            var shot = page.Timeline.CameraAt(Impact);
            var shake = page.Timeline.ShakeAt(Impact);
            var half = (Vector2)page.Pixels / (2 * shot.z);
            player.Seek(Impact);
            var position = camera.transform.position;
            var center = new Vector2(position.x, -position.y) * page.Art.pixelsPerUnit;
            Assert.That(shake.sqrMagnitude, Is.GreaterThan(0));
            Assert.AreEqual(Mathf.Clamp(shot.x + shake.x, half.x, page.Pixels.x - half.x), center.x, .001f);
            Assert.AreEqual(Mathf.Clamp(shot.y + shake.y, half.y, page.Pixels.y - half.y), center.y, .001f);
            player.EvaluateAtTime(6);
            player.EvaluateAtTime(Impact);
            Assert.AreEqual(position, camera.transform.position);
            player.Seek(DriverShout);
            player.Seek(Impact);
            Assert.AreEqual(position, camera.transform.position);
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
