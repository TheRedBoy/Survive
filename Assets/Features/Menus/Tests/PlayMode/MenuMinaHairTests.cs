#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Survive.Menus.Tests
{
    public sealed class MenuMinaHairTests
    {
        [UnityTest]
        public IEnumerator LocksSwayIndependentlyAndReboundAfterAFlinchWhilePaused()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Features/Menus/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var mina = Object.FindObjectOfType<MenuMina>();
            var art = mina.GetComponent<RawImage>().material;
            Assert.IsTrue(art.HasProperty("_MinaHair"));
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                mina.SetSpeaking(false);
                float start = Time.unscaledTime;
                float sway = 0f;
                while (Time.unscaledTime - start < 1.6f)
                {
                    yield return null;
                    var hair = art.GetVector("_MinaHair");
                    sway = Mathf.Max(sway, -hair.x);
                    if (hair.x < -1f) Assert.Greater(hair.z, .5f);
                }
                Assert.That(sway, Is.InRange(1f, 1.5f));

                mina.GetComponent<MenuExplosion>().Trigger();
                float lift = 0f, rebound = 0f, separation = 0f;
                while (Time.unscaledTime - start < 3.2f)
                {
                    yield return null;
                    var hair = art.GetVector("_MinaHair");
                    for (int i = 0; i < 4; i++) Assert.That(hair[i], Is.InRange(-4f, 4f));
                    lift = Mathf.Max(lift, -hair.y);
                    if (lift > 2f) rebound = Mathf.Max(rebound, hair.y);
                    separation = Mathf.Max(separation, Mathf.Abs(hair.y - hair.w));
                }
                Assert.Greater(lift, 2f);
                Assert.Greater(rebound, .7f);
                Assert.Greater(separation, .3f);
                mina.enabled = false;
                Assert.AreEqual(Vector4.zero, art.GetVector("_MinaHair"));
            }
            finally
            {
                Time.timeScale = scale;
                mina.enabled = true;
            }
        }
    }
}
#endif
