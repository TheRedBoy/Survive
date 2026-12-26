using NUnit.Framework;
using Survive.Shared.UI;
using UnityEditor;
using UnityEngine;

namespace Survive.Cutscenes
{
    public class AssetTests
    {
        [Test]
        public void ImportedPageHasFullResolutionStereoAndShapedGlyphs()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(
                "Assets/Features/Cutscenes/Pages/OpeningPage1/OpeningPage1Definition.asset");
            Assert.AreEqual(new Vector2(1344,756),page.Art.rect.size);
            Assert.AreEqual(100,page.Art.pixelsPerUnit);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(page.Art));
            Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
            Assert.AreEqual(SpriteImportMode.Single,importer.spriteImportMode);
            Assert.AreEqual(FilterMode.Bilinear,importer.filterMode);
            Assert.AreEqual(2048,importer.maxTextureSize);
            Assert.AreEqual(48000,page.MasterAudioClip.frequency);
            Assert.AreEqual(2,page.MasterAudioClip.channels);
            Assert.AreEqual(18.212,page.MasterAudioClip.length,.002);
            Assert.AreEqual(3,page.Overlays.Length);
            foreach (var item in page.Overlays)
            {
                Assert.IsNotNull(item.Background);
                foreach (char c in PersianTextShaper.Shape(item.Text) + "،؟!—:«».…-۰۱۲۳۴۵۶۷۸۹پچژگکیﻻﻼﻵﻶﻷﻸﻹﻺ")
                    if (c != '\n') Assert.IsTrue(page.Font.HasCharacter(c), $"Missing {c} U+{(int)c:X4}");
            }
        }
    }
}
