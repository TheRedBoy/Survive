using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Survive.Heroes;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Survive.Tests.Rahman
{
    public sealed class RahmanArtFitTests
    {
        private const string HeroFolder = "Assets/Features/Heroes/Rahman/";
        private const string AtlasPath = HeroFolder + "Art/RahmanLayers.png";
        private const string FiringPath = HeroFolder + "Art/RahmanFiring.png";
        private const string WeaponPath = "Assets/Features/Weapons/PumpShotgun/PumpShotgun.png";
        private GameObject _instance;
        private Dictionary<string, SpriteRenderer> _renderers;
        private readonly Dictionary<string, Texture2D> _sourcePixels = new Dictionary<string, Texture2D>();

        [SetUp]
        public void InstantiateRig()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFolder + "Rahman.prefab");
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
        public void LayersUseTransparentSlicesAndDrawInAnatomicalOrder()
        {
            foreach (string path in new[] { AtlasPath, WeaponPath })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.isReadable, Is.False);
                ReadPixels(path);
            }

            var mount = _instance.GetComponent<RahmanRig>().Shotgun;
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(mount.gameObject),
                Is.EqualTo("Assets/Features/Weapons/PumpShotgun/Shotgun.prefab"));
            Assert.That(_renderers.Count, Is.EqualTo(17));
            Assert.That(_instance.GetComponent<SortingGroup>(), Is.Not.Null);
            foreach (var renderer in _renderers.Values)
            {
                string path = renderer.name.StartsWith("PumpShotgun") ? WeaponPath : AtlasPath;
                Assert.That(renderer.enabled && renderer.sprite != null, Is.True, renderer.name);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(path));
                Assert.That(renderer.sprite.name, Is.EqualTo(renderer.name));
                Rect rect = renderer.sprite.rect;
                foreach (float x in new[] { rect.xMin, rect.xMax - 1 })
                    foreach (float y in new[] { rect.yMin, rect.yMax - 1 })
                        Assert.That(_sourcePixels[path].GetPixel((int)x, (int)y).a, Is.Zero, renderer.name);
            }

            AssertLayerOrder("FarBoot", "FarShin", "FarThigh", "NearBoot", "NearShin", "NearThigh",
                "Pelvis", "FarUpperArm", "FarForearm", "Head", "Torso", "PumpShotgunReceiver",
                "PumpShotgunForend", "SupportHand", "NearUpperArm", "NearForearm", "TriggerHand");
        }

        [Test]
        public void FiringExpressionFollowsAimAndRecoilAndClearsAtRest()
        {
            var rig = _instance.GetComponent<RahmanRig>();
            var hero = _instance.GetComponent<RahmanDefenderPresentation>();
            var face = _renderers["Head"];
            var idle = face.sprite;
            var focused = AssetDatabase.LoadAssetAtPath<Sprite>(FiringPath);
            Assert.IsNotNull(focused);
            Assert.AreNotSame(idle, focused);
            hero.Aim(hero.AimPivot.position + Vector3.right);
            Assert.AreSame(focused, face.sprite);
            hero.PlayShot();
            hero.ReturnToIdle();
            Assert.AreSame(focused, face.sprite);
            hero.Advance(.3f);
            Assert.AreSame(idle, face.sprite);
            rig.SampleLoop(RahmanRig.PreviewShot);
            Assert.AreSame(focused, face.sprite);
            hero.ResetPose();
            Assert.AreSame(idle, face.sprite);
        }

        [Test]
        public void PaintedJointsAndGunContactsHoldThroughRecoilAndPump()
        {
            var rig = _instance.GetComponent<RahmanRig>();
            ReadPixels(AtlasPath);
            ReadPixels(WeaponPath);
            ReadPixels(FiringPath);
            for (int frame = 0; frame < 64; frame++)
            {
                float t = frame * RahmanRig.LoopDuration / 64f;
                rig.SampleLoop(t);
                CheckPose(rig, t);
            }
            foreach (float pitch in new[] { -60f, 10f })
            {
                rig.SetCombatPose(pitch, true, 1, 0);
                CheckPose(rig, pitch);
                rig.SetCombatPose(pitch, true, 0, 0, 1);
                CheckPose(rig, pitch);
            }
        }

        private void CheckPose(RahmanRig rig, float t)
        {
            float height = _renderers["Head"].bounds.max.y - _instance.transform.position.y;
            Assert.That(height, Is.InRange(1.03f, 1.18f));
            AssertNeckFit(t);
            AssertContact("Pelvis", "Torso", _renderers["Torso"].transform.position, t);
            CheckLimb("Torso", "NearUpperArm", "NearForearm", "TriggerHand", t);
            CheckLimb("Torso", "FarUpperArm", "FarForearm", "SupportHand", t);
            CheckLimb("Pelvis", "NearThigh", "NearShin", "NearBoot", t);
            CheckLimb("Pelvis", "FarThigh", "FarShin", "FarBoot", t);
            // Probe the wood underneath separate curled fingers, not just the palm edge.
            AssertGrip("TriggerHand", "PumpShotgunReceiver", 30, 25, t);
            AssertGrip("TriggerHand", "PumpShotgunReceiver", 79, 22, t);
            AssertGrip("SupportHand", "PumpShotgunForend", 25, 28, t);
            AssertGrip("SupportHand", "PumpShotgunForend", 41, 28, t);
            AssertGrip("SupportHand", "PumpShotgunForend", 67, 25, t);
            AssertWrist(rig.NearArm, 36f, t);
            AssertWrist(rig.FarArm, 40f, t);
            Assert.That(IsOpaque(_renderers["PumpShotgunReceiver"], rig.Muzzle.position), Is.True,
                $"Bore marker left the painted muzzle at {t:F3}.");
        }

        private void AssertNeckFit(float t)
        {
            var head = _renderers["Head"];
            var vest = _renderers["Torso"];
            // Sample the painted neck from inside the collar up to the beard.
            for (int x = -5; x <= 5; x += 5)
            {
                for (int y = -8; y <= 14; y += 2)
                {
                    Vector3 point = head.transform.TransformPoint(new Vector3(x, y) / head.sprite.pixelsPerUnit);
                    Assert.IsTrue(IsOpaque(head, point), $"Gap in neck at {t:F3}.");
                    if (y == -8) Assert.IsTrue(IsOpaque(vest, point), $"Neck lifted out of collar at {t:F3}.");
                    if (y >= 6) Assert.IsFalse(IsOpaque(vest, point), $"Collar hides neck at {t:F3}.");
                }
            }
        }

        private void AssertGrip(string hand, string weapon, int x, int y, float t)
        {
            var fingers = _renderers[hand];
            Vector3 point = fingers.transform.TransformPoint(new Vector3(x, y) / 900f);
            Assert.IsTrue(IsOpaque(fingers, point) && IsOpaque(_renderers[weapon], point),
                $"{hand} lost contact at ({x}, {y}) at {t:F3}.");
        }

        private static void AssertWrist(TwoBoneLimb arm, float paintedAngle, float t)
        {
            // The hand sprites include a short section of wrist at these angles.
            Vector3 wristAxis = arm.End.TransformDirection(Quaternion.Euler(0, 0, paintedAngle) * Vector3.right);
            float bend = Vector3.Angle(arm.End.position - arm.Lower.position, wristAxis);
            Assert.Less(bend, 36f, $"{arm.End.name} bends sharply at {t:F3}.");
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
            // Search a 32-reference-pixel square around the anatomical joint, with a 2-pixel stride.
            // At least three samples must overlap, excluding contacts formed by a stray antialiased pixel.
            int hits = 0;
            var first = _renderers[a];
            var second = _renderers[b];
            for (int y = -16; y <= 16; y += 2)
            {
                for (int x = -16; x <= 16; x += 2)
                {
                    Vector3 point = center + new Vector3(x, y) / 900f;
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

            var source = _sourcePixels[AssetDatabase.GetAssetPath(sprite)];
            return source.GetPixel((int)(sprite.rect.x + pixel.x), (int)(sprite.rect.y + pixel.y)).a > 0.45f;
        }
    }
}
