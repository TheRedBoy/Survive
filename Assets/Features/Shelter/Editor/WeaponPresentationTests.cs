using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Survive.Shelter.Tests
{
    public sealed class WeaponPresentationTests
    {
        private const string CatalogPath = "Assets/Features/Shelter/Kaj/KajPresentation.asset";
        private const string MixerPath = "Assets/Features/Menus/Audio/Menu.mixer";
        private const string RifleFlashDir = "Assets/Features/Weapons/StarterRifle/MuzzleFire/";
        private const string ShotgunFlashDir = "Assets/Features/Weapons/PumpShotgun/MuzzleFire/";

        private static readonly string[] WeaponWavs =
        {
            "Assets/Features/Weapons/AssaultRifle/Audio/arash_ak_shot_01.wav",
            "Assets/Features/Weapons/AssaultRifle/Audio/arash_ak_shot_02_burst3.wav",
            "Assets/Features/Weapons/AssaultRifle/Audio/arash_ak_shot_03.wav",
            "Assets/Features/Weapons/AssaultRifle/Audio/arash_ak_shot_tail.wav",
            "Assets/Features/Weapons/AssaultRifle/Audio/arash_ak_mag_click.wav",
            "Assets/Features/Weapons/AssaultRifle/Audio/arash_ak_bolt_rack.wav",
            "Assets/Features/Weapons/PumpShotgun/Audio/rahman_shotgun_fire_01.wav",
            "Assets/Features/Weapons/PumpShotgun/Audio/rahman_shotgun_fire_02.wav",
            "Assets/Features/Weapons/PumpShotgun/Audio/rahman_shotgun_pump_01.wav",
            "Assets/Features/Weapons/PumpShotgun/Audio/rahman_shotgun_pump_02.wav",
            "Assets/Features/Weapons/PumpShotgun/Audio/rahman_shotgun_shell_load_01.wav",
            "Assets/Features/Weapons/PumpShotgun/Audio/rahman_shotgun_shell_load_02.wav"
        };

        [Test]
        public void WeaponWavsImportAsMonoDecompressOnLoadPcmWithoutReNormalizingMasteredLevels()
        {
            foreach (string path in WeaponWavs)
            {
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert.IsNotNull(importer, path);
                Assert.IsTrue(importer.forceToMono, path);
                Assert.IsFalse(importer.loadInBackground, path);

                var serialized = new SerializedObject(importer);
                Assert.IsFalse(serialized.FindProperty("m_Normalize").boolValue, path);
                Assert.IsTrue(serialized.FindProperty("m_PreloadAudioData").boolValue, path);

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, settings.loadType, path);
                Assert.AreEqual(AudioCompressionFormat.PCM, settings.compressionFormat, path);
                Assert.AreEqual(AudioSampleRateSetting.PreserveSampleRate, settings.sampleRateSetting, path);

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.IsNotNull(clip, path);
                Assert.AreEqual(1, clip.channels, path);
                Assert.Greater(clip.samples, 0, path);
            }
        }

        [Test]
        public void ShotgunRowSixMuzzleFireSpritesMatchBorePivotAndKeepTransparentBorders()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            foreach (string frame in new[] { "BrightFlash", "Ember", "Smoke" })
            {
                string path = ShotgunFlashDir + frame + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, path);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, path);
                Assert.AreEqual(360f, importer.spritePixelsPerUnit, 0.001f, path);
                Assert.IsFalse(importer.mipmapEnabled, path);
                Assert.IsFalse(importer.isReadable, path);
                Assert.IsTrue(importer.alphaIsTransparency, path);

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, path);
                Assert.AreEqual(frame, sprite.name, path);
                Assert.AreEqual(new Rect(0f, 0f, 192f, 112f), sprite.rect, path);
                Assert.Less(Vector2.Distance(sprite.pivot, new Vector2(12f, 56f)), 0.01f, path);

                byte[] shotgunBytes = File.ReadAllBytes(Path.Combine(projectRoot, path));
                byte[] rifleBytes = File.ReadAllBytes(Path.Combine(projectRoot, RifleFlashDir + frame + ".png"));
                CollectionAssert.AreNotEqual(rifleBytes, shotgunBytes, frame);

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.IsTrue(texture.LoadImage(shotgunBytes), path);
                    for (int x = 0; x < texture.width; x++)
                    {
                        Assert.AreEqual(0, texture.GetPixel(x, 0).a, $"{path} bottom border x={x}");
                        Assert.AreEqual(0, texture.GetPixel(x, texture.height - 1).a, $"{path} top border x={x}");
                    }
                    for (int y = 0; y < texture.height; y++)
                    {
                        Assert.AreEqual(0, texture.GetPixel(0, y).a, $"{path} left border y={y}");
                        Assert.AreEqual(0, texture.GetPixel(texture.width - 1, y).a, $"{path} right border y={y}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }
        }

        [Test]
        public void KajCatalogRoutesToMenuSfxGroupAndBindsDistinctRifleAndShotgunPresentations()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShelterPresentationCatalog>(CatalogPath);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            Assert.IsNotNull(catalog);
            Assert.IsNotNull(mixer);
            Assert.IsNotNull(catalog.SfxMixerGroup);
            Assert.AreEqual("SFX", catalog.SfxMixerGroup.name);
            Assert.AreSame(mixer, catalog.SfxMixerGroup.audioMixer);

            WeaponPresentation ak = catalog.FindWeaponPresentation("ak-service", "rifle");
            Assert.IsNotNull(ak);
            Assert.AreEqual("ak-service", ak.Weapon.Id);
            Assert.AreEqual(0.165f, ak.MuzzleFlashDuration, 0.001f);
            CollectionAssert.AreEqual(
                new[] { RifleFlashDir + "BrightFlash.png", RifleFlashDir + "Ember.png", RifleFlashDir + "Smoke.png" },
                ak.MuzzleFlashFrames.Select(AssetDatabase.GetAssetPath));
            Assert.IsNotNull(ak.BurstClip);
            Assert.AreEqual("arash_ak_shot_02_burst3", ak.BurstClip.name);
            CollectionAssert.AreEquivalent(new[] { "arash_ak_shot_01", "arash_ak_shot_03" },
                ak.SingleShotClips.Select(c => c.name));
            CollectionAssert.AreEqual(new[] { "arash_ak_mag_click" }, ak.ReloadStartClips.Select(c => c.name));
            CollectionAssert.AreEqual(new[] { "arash_ak_bolt_rack" }, ak.ReloadFinishClips.Select(c => c.name));

            WeaponPresentation shotgun = catalog.FindWeaponPresentation("pump-classic", "shotgun");
            Assert.IsNotNull(shotgun);
            Assert.AreEqual("pump-classic", shotgun.Weapon.Id);
            Assert.That(shotgun.MuzzleFlashDuration, Is.InRange(0.165f, 0.19f));
            CollectionAssert.AreEqual(
                new[] { ShotgunFlashDir + "BrightFlash.png", ShotgunFlashDir + "Ember.png", ShotgunFlashDir + "Smoke.png" },
                shotgun.MuzzleFlashFrames.Select(AssetDatabase.GetAssetPath));
            Assert.IsNull(shotgun.BurstClip);
            CollectionAssert.AreEquivalent(new[] { "rahman_shotgun_fire_01", "rahman_shotgun_fire_02" },
                shotgun.SingleShotClips.Select(c => c.name));
            Assert.AreEqual(0.38f, shotgun.ActionDelaySeconds, 0.001f);
            CollectionAssert.AreEquivalent(new[] { "rahman_shotgun_pump_01", "rahman_shotgun_pump_02" },
                shotgun.ActionClips.Select(c => c.name));
            CollectionAssert.AreEquivalent(new[] { "rahman_shotgun_shell_load_01", "rahman_shotgun_shell_load_02" },
                shotgun.ReloadStartClips.Select(c => c.name));
        }
    }
}
