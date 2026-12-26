#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuExplosionTests
    {
        [UnityTest]
        public IEnumerator ExplosionShakesSceneAndSettlesWhileAudioContinues()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            var explosion = mina.GetComponent<MenuExplosion>();
            var material = mina.GetComponent<RawImage>().material;
            var source = mina.transform.Find("Explosion").GetComponent<AudioSource>();
            Assert.IsFalse(source.isPlaying);
            Assert.IsTrue(material.HasProperty("_Blast"));
            Assert.AreEqual(Vector4.zero, material.GetVector("_Blast"));

            explosion.Trigger();
            Assert.AreEqual("Assets/Features/Menus/Audio/Explosion.mp3", AssetDatabase.GetAssetPath(source.clip));
            Assert.IsTrue(source.isPlaying);
            Assert.IsFalse(source.loop);
            Assert.IsNotNull(source.GetComponent<AudioLowPassFilter>());
            float normal = source.volume;
            float deadline = Time.unscaledTime + 4f;
            float camera = 0f, rattle = 0f, flinch = 0f;
            while (source.timeSamples < 1.5f * source.clip.frequency)
            {
                yield return null;
                Assert.Less(Time.unscaledTime, deadline);
                Assert.IsTrue(source.isPlaying);
                Vector4 blast = material.GetVector("_Blast");
                camera = Mathf.Max(camera, new Vector2(blast.x, blast.y).magnitude);
                rattle = Mathf.Max(rattle, Mathf.Abs(blast.z));
                flinch = Mathf.Max(flinch, blast.w);
                if (source.timeSamples < source.clip.frequency * .18f)
                    Assert.AreEqual(0f, blast.w, "Mina reacted before the impact reached her");
            }
            Assert.That(camera, Is.InRange(.5f, 4f));
            Assert.That(rattle, Is.InRange(.5f, 3.5f));
            Assert.That(flinch, Is.InRange(.5f, 1f));
            Assert.AreEqual(Vector4.zero, material.GetVector("_Blast"));

            mina.SetSpeaking(true);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.Greater(source.volume, 0f);
            Assert.Less(source.volume, normal);
            explosion.Trigger();
            yield return new WaitForSecondsRealtime(.35f);
            Assert.Greater(material.GetVector("_Blast").w, 0f);
            explosion.enabled = false;
            Assert.IsFalse(source.isPlaying);
            Assert.AreEqual(Vector4.zero, material.GetVector("_Blast"));
        }
    }
}
#endif
