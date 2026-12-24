using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Menus.Tests
{
    public sealed class MenuSmokeTests
    {
        [Test]
        public void SmokeMaterialUsesMenuShaderWithRawImageTextureAndVisibleDensity()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Features/Menus/Theme/Smoke.mat");
            Assert.IsNotNull(material);
            Assert.AreEqual("Survive/Menu Smoke", material.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
            Assert.IsTrue(material.HasProperty("_MainTex"));
            Assert.IsTrue(material.HasProperty("_Density"));
            foreach (string property in new[] { "_Density", "_RiseSpeed", "_FlameStrength" })
            {
                Assert.IsTrue(material.HasProperty(property));
                Assert.Greater(material.GetFloat(property), 0f);
            }
        }
    }
}
