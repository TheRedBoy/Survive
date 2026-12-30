#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Survive.Cutscenes
{
    public class OpeningSceneTests
    {
        [UnityTearDown]
        public IEnumerator UnloadComic()
        {
            var scene = SceneManager.GetSceneByName("OpeningCutscenePage1");
            if (!scene.isLoaded) yield break;
            SceneManager.CreateScene("Empty after comic");
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator OpeningScenePlaysFramesAndCompletesOncePerRun()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Cutscenes/Scenes/OpeningCutscenePage1.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player = Object.FindObjectOfType<ComicCutscenePlayer>();
            Assert.IsTrue(player.IsPlaying);
            var camera = player.GetComponent<Camera>();
            var audio = player.GetComponent<AudioSource>();
            Assert.AreEqual(2,audio.clip.channels);
            int completions = 0;
            bool skipped = false;
            player.Completed += () =>
            {
                completions++;
                skipped = player.WasSkipped;
            };
            var target = RenderTexture.GetTemporary(1344,756,24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(1344,756,TextureFormat.RGB24,false);
            const string folder = "Logs/CutscenePage1PlayMode";
            Directory.CreateDirectory(folder);
            try
            {
                camera.targetTexture = target;
                camera.aspect = 16f/9;
                foreach (double time in new[] {2.0,6.0,12.0,17.8})
                {
                    player.Seek(time);
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    var caption = GameObject.Find("Caption").GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    Assert.Less(caption.preferredWidth, 230f, "Keep caption text inside both ink borders");
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0,0,1344,756),0,0);
                    pixels.Apply();
                    File.WriteAllBytes(Path.Combine(folder,System.FormattableString.Invariant($"Page1-{time:F1}.png")),pixels.EncodeToPNG());
                    Assert.AreEqual(time,audio.time,.15);
                    Assert.AreEqual(time == 6 || time == 17.8 ? 1f : 0f,GameObject.Find("Mina").GetComponent<CanvasGroup>().alpha);
                }
                foreach (float aspect in new[] {16f/9,20f/9})
                {
                    camera.aspect = aspect;
                    player.EvaluateAtTime(17.8);
                    Assert.AreEqual(3.78f,camera.orthographicSize,.001f);
                    Assert.GreaterOrEqual(camera.WorldToViewportPoint(Vector3.zero).x,-.0001f);
                    Assert.LessOrEqual(camera.WorldToViewportPoint(new Vector3(13.44f,-7.56f)).x,1.0001f);
                    foreach (double time in new[] {2d,6d,12d})
                    {
                        player.EvaluateAtTime(time);
                        var topLeft = camera.ViewportToWorldPoint(Vector3.up);
                        var bottomRight = camera.ViewportToWorldPoint(Vector3.right);
                        Assert.GreaterOrEqual(topLeft.x,-.001f);
                        Assert.LessOrEqual(topLeft.y,.001f);
                        Assert.LessOrEqual(bottomRight.x,13.441f);
                        Assert.GreaterOrEqual(bottomRight.y,-7.561f);
                    }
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
            GameObject.Find("Skip").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.AreEqual(1,completions);
            Assert.IsTrue(skipped);
            player.Skip();
            Assert.AreEqual(1,completions);
            Assert.IsFalse(audio.isPlaying);
            player.Play();
            Assert.IsFalse(player.WasSkipped);
            player.Seek(18.19);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(2,completions);
            Assert.IsFalse(skipped);
            player.Play();
            player.Seek(double.MaxValue);
            Assert.AreEqual(3,completions);
            Assert.IsFalse(skipped);
            Assert.IsFalse(player.IsPlaying);
        }
    }
}
#endif
