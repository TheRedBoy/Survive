using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Survive.Heroes.Editor
{
    public static class ArashRigBuilder
    {
        private const string HeroFolder = "Assets/Features/Heroes/Arash/";
        private const string AtlasPath = HeroFolder + "Art/ArashLayers.png";
        private const string RiflePath = "Assets/Features/Weapons/StarterRifle/StarterRifle.png";
        private const float ReferencePixelsPerUnit = 720f;

        [MenuItem("Tools/Survive/Arash/Rebuild Rig Prefab")]
        public static void BuildPrefab()
        {
            var layers = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>()
                .ToDictionary(sprite => sprite.name);
            var rifleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RiflePath);
            if (layers.Count != 17 || rifleSprite == null)
                throw new InvalidOperationException("Import the 17 Arash sprite slices and StarterRifle before rebuilding.");

            var root = new GameObject("Arash");
            try
            {
                root.AddComponent<SortingGroup>().sortingOrder = 12;
                // Landmarks are measured in the owner's firing reference, with +Y down.
                // All skin pivots are in the atlas. Unit-scale bones keep rotated IK axes orthogonal.
                Transform Skin(Transform parent, string name, float x, float y, int order)
                {
                    Transform joint = Point(parent, name, x, y);
                    var renderer = joint.gameObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = layers[name];
                    renderer.sortingOrder = order;
                    return joint;
                }

                Transform pelvis = Skin(root.transform, "Pelvis", 400, 508, 5);
                Skin(pelvis, "Coat", 400, 508, 6);
                Transform torso = Skin(pelvis, "Torso", 388, 472, 11);
                Skin(torso, "Pack", 388, 472, 7);
                Transform head = Skin(torso, "Head", 477, 244, 10);

                Transform nearThigh = Skin(pelvis, "NearThigh", 382, 526, 4);
                Transform nearShin = Skin(nearThigh, "NearShin", 337, 690, 3);
                Transform nearBoot = Skin(nearShin, "NearBoot", 235, 869, 2);
                Transform farThigh = Skin(pelvis, "FarThigh", 422, 517, 1);
                Transform farShin = Skin(farThigh, "FarShin", 552, 667, 0);
                Transform farBoot = Skin(farShin, "FarBoot", 541, 864, -1);

                Transform nearUpper = Skin(torso, "NearUpperArm", 424, 273, 15);
                Transform nearFore = Skin(nearUpper, "NearForearm", 474, 373, 16);
                Transform triggerHand = Skin(nearFore, "TriggerHand", 551, 312, 17);
                Transform farUpper = Skin(torso, "FarUpperArm", 477, 278, 8);
                Transform farFore = Skin(farUpper, "FarForearm", 631, 375, 9);
                Transform supportHand = Skin(farFore, "SupportHand", 734, 298, 14);

                // The rifle rotates at the shoulder. Its original sprite pivot is the grip.
                Transform rifle = Point(torso, "Rifle", 469, 273);
                Transform rifleArt = Point(rifle, "StarterRifle", 601.6f, 293.8f);
                var rifleRenderer = rifleArt.gameObject.AddComponent<SpriteRenderer>();
                rifleRenderer.sprite = rifleSprite;
                rifleRenderer.sortingOrder = 12;

                Transform trigger = Point(rifle, "TriggerWristSocket", 551, 312);
                Transform support = Point(rifle, "SupportWristSocket", 734, 298);
                Transform muzzle = Point(rifle, "Muzzle", 912, 253);
                root.AddComponent<ArashRig>().Bind(pelvis, torso, head, rifle, trigger, support, muzzle,
                    nearUpper, nearFore, triggerHand, farUpper, farFore, supportHand,
                    nearThigh, nearShin, nearBoot, farThigh, farShin, farBoot);

                root.AddComponent<ArashDefenderPresentation>();
                PrefabUtility.SaveAsPrefabAsset(root, HeroFolder + "Arash.prefab", out bool saved);
                if (!saved)
                    throw new InvalidOperationException("Unity could not save Arash.prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform Point(Transform parent, string name, float x, float y)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.position = new Vector3(x - 420f, 940f - y, 0f) / ReferencePixelsPerUnit;
            return point;
        }
    }
}
