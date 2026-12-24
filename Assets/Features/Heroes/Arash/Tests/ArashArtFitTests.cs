using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Heroes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Survive.Tests.Arash
{
    public sealed class ArashArtFitTests
    {
        private const string HeroFolder = "Assets/Features/Heroes/Arash/";
        private const string AtlasPath = HeroFolder + "Art/ArashLayers.png";
        private const string RiflePath = "Assets/Features/Weapons/StarterRifle/StarterRifle.png";
        private GameObject _instance;
        private Dictionary<string, SpriteRenderer> _renderers;
        private readonly Dictionary<string, Texture2D> _sourcePixels = new Dictionary<string, Texture2D>();

        [SetUp]
        public void InstantiateRig()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFolder + "Arash.prefab");
            Assert.That(prefab, Is.Not.Null);
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            _renderers = _instance.GetComponentsInChildren<SpriteRenderer>().ToDictionary(r => r.name);
        }

        [TearDown]
        public void Dispose()
        {
            foreach (var image in _sourcePixels.Values)
                Object.DestroyImmediate(image);
            _sourcePixels.Clear();
            if (_instance != null)
                Object.DestroyImmediate(_instance);
        }

        [Test]
        public void PoseUsesCompleteAtlasAndOrdersBothHandsOnTheSharedRifle()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.isReadable, Is.False);
            Assert.That(_renderers.Count, Is.EqualTo(18));
            Assert.That(_instance.GetComponent<SortingGroup>(), Is.Not.Null);
            foreach (var entry in _renderers)
            {
                var renderer = entry.Value;
                Assert.That(renderer.enabled && renderer.sprite != null, Is.True, entry.Key);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite),
                    Is.EqualTo(entry.Key == "StarterRifle" ? RiflePath : AtlasPath), entry.Key);
                if (entry.Key != "StarterRifle")
                    Assert.That(renderer.sprite.name, Is.EqualTo(entry.Key));
            }

            AssertLayerOrder("FarBoot", "FarShin", "FarThigh", "NearBoot", "NearShin", "NearThigh", "Coat");
            AssertLayerOrder("Pack", "Torso", "NearUpperArm", "NearForearm", "TriggerHand");
            AssertLayerOrder("FarUpperArm", "FarForearm", "Torso", "StarterRifle", "SupportHand", "TriggerHand");
        }

        [Test]
        public void PaintedJointsOverlapThroughoutTheLoopAndFingersStayOnPaintedRifle()
        {
            var rig = _instance.GetComponent<ArashRig>();
            // Inspect the PNG alpha directly so Android's imported atlas can stay CPU-unreadable.
            ReadPixels(AtlasPath);
            ReadPixels(RiflePath);
            for (int frame = 0; frame <= 64; frame++)
            {
                float t = frame * ArashRig.LoopDuration / 64f;
                rig.SampleLoop(t);
                AssertContact("Torso", "Head", _renderers["Head"].transform.position, t);
                AssertContact("Coat", "Torso", _renderers["Torso"].transform.position, t);
                CheckLimb("Torso", "NearUpperArm", "NearForearm", "TriggerHand", t);
                CheckLimb("Torso", "FarUpperArm", "FarForearm", "SupportHand", t);
                CheckLimb("Coat", "NearThigh", "NearShin", "NearBoot", t);
                CheckLimb("Coat", "FarThigh", "FarShin", "FarBoot", t);

                // Reference-space offsets from the wrist land on the curling fingers.
                AssertContact("TriggerHand", "StarterRifle",
                    rig.NearArm.End.TransformPoint(new Vector3(59f, 20f) / 720f), t);
                AssertContact("SupportHand", "StarterRifle",
                    rig.FarArm.End.TransformPoint(new Vector3(48f, 34f) / 720f), t);
                Assert.That(IsOpaque(_renderers["StarterRifle"], rig.Muzzle.position), Is.True,
                    $"Bore marker left the painted muzzle at {t:F3}s.");
            }
        }

        private void AssertLayerOrder(params string[] names)
        {
            for (int i = 1; i < names.Length; i++)
                Assert.That(_renderers[names[i]].sortingOrder, Is.GreaterThan(_renderers[names[i - 1]].sortingOrder),
                    $"{names[i]} must draw in front of {names[i - 1]}.");
        }

        private void CheckLimb(string body, string upper, string lower, string end, float seconds)
        {
            AssertContact(body, upper, _renderers[upper].transform.position, seconds);
            AssertContact(upper, lower, _renderers[lower].transform.position, seconds);
            AssertContact(lower, end, _renderers[end].transform.position, seconds);
        }

        private void ReadPixels(string assetPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            _sourcePixels.Add(assetPath, texture);
            string projectPath = Directory.GetParent(Application.dataPath).FullName;
            Assert.That(texture.LoadImage(File.ReadAllBytes(Path.Combine(projectPath, assetPath))), Is.True);
        }

        private void AssertContact(string a, string b, Vector3 center, float seconds)
        {
            // Search a 64-reference-pixel square around the anatomical joint, with a 2-pixel stride.
            // At least three samples must overlap, excluding contacts formed by a stray antialiased pixel.
            int hits = 0;
            var first = _renderers[a];
            var second = _renderers[b];
            for (int y = -32; y <= 32; y += 2)
            {
                for (int x = -32; x <= 32; x += 2)
                {
                    Vector3 point = center + new Vector3(x, y) / 720f;
                    if (IsOpaque(first, point) && IsOpaque(second, point) && ++hits >= 3)
                        return;
                }
            }

            Assert.Fail($"{a} and {b} lost painted overlap at {seconds:F3}s.");
        }

        private bool IsOpaque(SpriteRenderer renderer, Vector3 world)
        {
            Sprite sprite = renderer.sprite;
            Vector2 local = renderer.transform.InverseTransformPoint(world);
            Vector2 pixel = local * sprite.pixelsPerUnit + sprite.pivot;
            if (pixel.x < 0 || pixel.y < 0 || pixel.x >= sprite.rect.width || pixel.y >= sprite.rect.height)
                return false;

            var source = _sourcePixels[renderer.name == "StarterRifle" ? RiflePath : AtlasPath];
            return source.GetPixel((int)(sprite.rect.x + pixel.x), (int)(sprite.rect.y + pixel.y)).a > 0.45f;
        }
    }
}
