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
            Assert.IsTrue(material.HasProperty("_BlastAftermath"));
            Assert.AreEqual(Vector4.zero, material.GetVector("_Blast"));
            Assert.AreEqual(Vector4.zero, material.GetVector("_BlastAftermath"));

            explosion.Trigger();
            Assert.AreEqual("Assets/Features/Menus/Audio/Explosion.mp3", AssetDatabase.GetAssetPath(source.clip));
            Assert.IsTrue(source.isPlaying);
            Assert.IsFalse(source.loop);
            Assert.IsNotNull(source.GetComponent<AudioLowPassFilter>());
            Assert.AreEqual(.63f, source.volume, .001f);
            float deadline = Time.unscaledTime + 4f;
            float camera = 0f, rattle = 0f, flinch = 0f;
            float dust = 0f;
            float? seed = null;
            int dips = 0;
            bool dim = false;
            while (source.timeSamples < 1.5f * source.clip.frequency)
            {
                yield return null;
                Assert.Less(Time.unscaledTime, deadline);
                Assert.IsTrue(source.isPlaying);
                Vector4 blast = material.GetVector("_Blast");
                Vector4 aftermath = material.GetVector("_BlastAftermath");
                Assert.That(aftermath.x, Is.InRange(0f, 1f));
                if (!dim && aftermath.x > .7f) dips++;
                if (aftermath.x > .7f) dim = true;
                if (aftermath.x < .1f) dim = false;
                Assert.That(aftermath.y, Is.InRange(dust, 1f));
                dust = aftermath.y;
                if (dust > 0f)
                {
                    seed ??= aftermath.z;
                    Assert.That(aftermath.z, Is.InRange(0f, 1f));
                    Assert.AreEqual(seed.Value, aftermath.z);
                }
                camera = Mathf.Max(camera, new Vector2(blast.x, blast.y).magnitude);
                rattle = Mathf.Max(rattle, Mathf.Abs(blast.z));
                flinch = Mathf.Max(flinch, blast.w);
                if (source.timeSamples < source.clip.frequency * .18f)
                    Assert.AreEqual(0f, blast.w, "Mina reacted before the impact reached her");
            }
            Assert.AreEqual(2, dips);
            Assert.That(dust, Is.InRange(.48f, .65f));
            Assert.That(camera, Is.InRange(3f, 8f));
            Assert.That(rattle, Is.InRange(1f, 4f));
            Assert.That(flinch, Is.InRange(.5f, 1f));
            Assert.AreEqual(Vector4.zero, material.GetVector("_Blast"));

            mina.SetSpeaking(true);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.AreEqual(.30f, source.volume, .001f);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(Vector4.zero, material.GetVector("_BlastAftermath"));
            explosion.Trigger();
            Assert.AreEqual(Vector4.zero, material.GetVector("_BlastAftermath"));
            yield return new WaitForSecondsRealtime(.35f);
            Assert.Greater(material.GetVector("_Blast").w, 0f);
            Assert.Greater(material.GetVector("_BlastAftermath").y, 0f);
            explosion.Trigger();
            Assert.AreEqual(Vector4.zero, material.GetVector("_BlastAftermath"));
            yield return new WaitForSecondsRealtime(.35f);
            explosion.enabled = false;
            Assert.IsFalse(source.isPlaying);
            Assert.AreEqual(Vector4.zero, material.GetVector("_Blast"));
            Assert.AreEqual(Vector4.zero, material.GetVector("_BlastAftermath"));
        }
    }
}
#endif
