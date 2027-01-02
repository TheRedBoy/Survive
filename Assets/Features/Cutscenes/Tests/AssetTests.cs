using NUnit.Framework;
using Survive.Shared.UI;
using UnityEditor;
using UnityEngine;

namespace Survive.Cutscenes
{
    public class AssetTests
    {
        private const string Page2 = "Assets/Features/Cutscenes/Pages/OpeningPage2/OpeningPage2Definition.asset";
        private const string Page3 = "Assets/Features/Cutscenes/Pages/OpeningPage3/OpeningPage3Definition.asset";

        [Test]
        public void Page3KeepsTheFullPageMasterAndNonOverlappingShapedDialogue()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(Page3);
            Assert.IsNotNull(page);
            Assert.IsNotNull(page.Art);
            Assert.AreEqual(new Vector2Int(1344, 756), page.Pixels);
            Assert.AreEqual((Vector2)page.Pixels, page.Art.rect.size);
            Assert.AreEqual(100, page.Art.pixelsPerUnit);
            var clip = page.MasterAudioClip;
            Assert.IsNotNull(clip);
            Assert.AreEqual(1, clip.channels);
            Assert.AreEqual(24000, clip.frequency);
            Assert.AreEqual(453600, clip.samples);
            Assert.AreEqual(18.9, clip.length, .00001);
            Assert.AreEqual(clip.length, page.Duration);
            Assert.AreEqual("Assets/Features/Shared/UI/Fonts/BMitra SDF.asset", AssetDatabase.GetAssetPath(page.Font));
            Assert.AreEqual(3, page.Panels.Length);
            Assert.Less(page.Panels[0].yMax, page.Panels[1].yMin);
            Assert.Greater(page.Panels[1].xMin, page.Panels[2].xMax);

            double[] lines = { 2.5, 7.2, 12.0, 15.0 };
            Assert.AreEqual(lines.Length, page.Overlays.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                var item = page.Overlays[i];
                Assert.IsNotNull(item.Background);
                Assert.IsTrue(page.Panels[item.Panel].Contains(item.TextCenter), item.Text);
                Assert.AreEqual(0, page.Timeline.Dim(item.Panel, lines[i]), item.Text);
                Assert.AreEqual(1, item.Timing.Alpha(lines[i]), item.Text);
                double next = i + 1 < lines.Length ? page.Overlays[i + 1].Timing.Start : 17.5;
                Assert.AreEqual(0, item.Timing.Alpha(next), item.Text);
                foreach (char c in PersianTextShaper.Shape(item.Text))
                    if (c != '\n') Assert.IsTrue(page.Font.HasCharacter(c), $"Missing {c} U+{(int)c:X4}");
            }

            Assert.AreEqual(new Vector3(672, 378, 1), page.Timeline.CameraAt(clip.length));
            for (int panel = 0; panel < page.Panels.Length; panel++)
                Assert.AreEqual(0, page.Timeline.Dim(panel, clip.length));
        }

        [Test]
        public void Page2KeepsTheFullPageAndMasterAtSourceResolution()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(Page2);
            Assert.IsNotNull(page);
            Assert.IsNotNull(page.Art);
            Assert.AreEqual(new Vector2Int(1344, 756), page.Pixels);
            Assert.AreEqual((Vector2)page.Pixels, page.Art.rect.size);
            Assert.AreEqual(100, page.Art.pixelsPerUnit);
            var clip = page.MasterAudioClip;
            Assert.IsNotNull(clip);
            Assert.AreEqual(1, clip.channels);
            Assert.AreEqual(24000, clip.frequency);
            Assert.AreEqual(582123, clip.samples);
            Assert.AreEqual(24.255125, clip.length, .00001);
            Assert.AreEqual(clip.length, page.Duration);
            Assert.AreEqual("Assets/Features/Shared/UI/Fonts/BMitra SDF.asset", AssetDatabase.GetAssetPath(page.Font));
            Assert.AreEqual(3, page.Panels.Length);
            Assert.Less(page.Panels[0].yMax, page.Panels[1].yMin);
            Assert.Greater(page.Panels[1].xMin, page.Panels[2].xMax);
            foreach (var panel in page.Panels)
            {
                Assert.Greater(panel.width, 0);
                Assert.Greater(panel.height, 0);
                Assert.GreaterOrEqual(panel.xMin, 0);
                Assert.GreaterOrEqual(panel.yMin, 0);
                Assert.LessOrEqual(panel.xMax, page.Pixels.x);
                Assert.LessOrEqual(panel.yMax, page.Pixels.y);
            }
        }

        [Test]
        public void Page2DriverShoutFollowsTheRecordedLine()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(Page2);
            var driver = page.Overlays[5];
            Assert.AreEqual("این چه کوفتیه؟!", driver.Text);
            Assert.AreEqual(20.52, driver.Timing.Start);
            Assert.AreEqual(0, driver.Timing.Alpha(20.51));
            Assert.AreEqual(1, driver.Timing.Alpha(22.15));
            Assert.AreEqual(.5f, driver.Timing.Alpha(22.25));
            Assert.AreEqual(0, driver.Timing.Alpha(22.35));
        }

        [Test]
        public void Page2PullbackFinishesWithAllPanelsLitAtTheEndOfTheMaster()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(Page2);
            double end = page.MasterAudioClip.length;
            double halfway = (22.8 + end) / 2;
            Assert.AreEqual(1.53f, page.Timeline.CameraAt(halfway).z, .00001f);
            Assert.AreEqual(new Vector3(672, 378, 1), page.Timeline.CameraAt(end));
            for (int panel = 0; panel < page.Panels.Length; panel++)
                Assert.AreEqual(0, page.Timeline.Dim(panel, end));
        }

        [Test]
        public void Page2DialogueUsesSupportedGlyphsAndNeverOverlapsTheNextSpeaker()
        {
            var page = AssetDatabase.LoadAssetAtPath<ComicPageDefinition>(Page2);
            double[] lines = { .95, 6, 11, 14, 17, 21.3 };
            Assert.AreEqual(lines.Length, page.Overlays.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                var item = page.Overlays[i];
                Assert.IsNotNull(item.Background);
                Assert.IsTrue(page.Panels[item.Panel].Contains(item.TextCenter));
                Assert.AreEqual(0, page.Timeline.Dim(item.Panel, lines[i]));
                Assert.AreEqual(1, item.Timing.Alpha(lines[i]));
                double next = i + 1 < lines.Length ? page.Overlays[i + 1].Timing.Start : 22.8;
                Assert.AreEqual(0, item.Timing.Alpha(next));
                foreach (char c in PersianTextShaper.Shape(item.Text))
                    if (c != '\n') Assert.IsTrue(page.Font.HasCharacter(c), $"Missing {c} U+{(int)c:X4}");
            }
        }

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
