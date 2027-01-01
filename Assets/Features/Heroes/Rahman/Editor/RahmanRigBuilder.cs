using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Survive.Heroes.Editor
{
    public static class RahmanRigBuilder
    {
        private const string HeroFolder = "Assets/Features/Heroes/Rahman/";
        private const string WeaponFolder = "Assets/Features/Weapons/PumpShotgun/";
        private const float BodyPpu = 900f;

        [MenuItem("Tools/Survive/Rahman/Rebuild Rig Prefab")]
        public static void BuildPrefab() => BuildWithShotgun(BuildShotgun());

        // Compatible shotgun prefabs supply their own wrist sockets, slide and muzzle.
        public static void BuildWithShotgun(GameObject weaponPrefab)
        {
            var layers = AssetDatabase.LoadAllAssetsAtPath(HeroFolder + "Art/RahmanLayers.png")
                .OfType<Sprite>().ToDictionary(sprite => sprite.name);
            var firingHead = AssetDatabase.LoadAssetAtPath<Sprite>(HeroFolder + "Art/RahmanFiring.png");
            if (!firingHead) throw new InvalidOperationException("Missing Rahman firing expression.");
            var root = new GameObject("Rahman");
            try
            {
                root.AddComponent<SortingGroup>().sortingOrder = 12;

                // Offsets run from one painted landmark to the next in the parent's
                // unrotated slice. Seed the bend direction before solving the level pose.
                Transform Skin(Transform parent, string name, float x, float y, int order, float angle = 0)
                {
                    Transform joint = Point(parent, name, x, y, BodyPpu);
                    joint.rotation = Quaternion.Euler(0, 0, angle);
                    Draw(joint, layers[name], order);
                    return joint;
                }

                Transform pelvis = Skin(root.transform, "Pelvis", -22, 460, 6);
                Transform torso = Skin(pelvis, "Torso", 0, 35, 10, -3);
                Transform head = Skin(torso, "Head", 57, 343, 9);
                Transform nearThigh = Skin(pelvis, "NearThigh", -42, -22, 5, 15);
                Transform nearShin = Skin(nearThigh, "NearShin", -26, -184, 4, -20);
                Transform nearBoot = Skin(nearShin, "NearBoot", -21, -189, 3);
                Transform farThigh = Skin(pelvis, "FarThigh", 42, -22, 2, 27);
                Transform farShin = Skin(farThigh, "FarShin", -9, -181, 1, -6);
                Transform farBoot = Skin(farShin, "FarBoot", -15, -182, 0);
                new TwoBoneLimb(nearThigh, nearShin, nearBoot, root.transform)
                    .Solve(new Vector3(-163, 94) / BodyPpu, Quaternion.identity);
                new TwoBoneLimb(farThigh, farShin, farBoot, root.transform)
                    .Solve(new Vector3(108, 94) / BodyPpu, Quaternion.identity);

                Transform nearUpper = Skin(torso, "NearUpperArm", -24, 259, 14);
                Transform nearFore = Skin(nearUpper, "NearForearm", -13, -119, 15, 105);
                Transform triggerHand = Skin(nearFore, "TriggerHand", 40, -132, 16);
                Transform farUpper = Skin(torso, "FarUpperArm", 95, 225, 7);
                Transform farFore = Skin(farUpper, "FarForearm", -24, -124, 8, 90);
                Transform supportHand = Skin(farFore, "SupportHand", 85, -156, 13);

                var weapon = (GameObject)PrefabUtility.InstantiatePrefab(weaponPrefab, torso);
                Transform mount = weapon.transform;
                mount.localPosition = new Vector3(48, 225) / BodyPpu;
                mount.rotation = Quaternion.identity;
                Transform slide = mount.Find("ForendSlide");
                var rig = root.AddComponent<RahmanRig>();
                rig.Bind(pelvis, torso, head, mount, mount.Find("TriggerWristSocket"),
                    slide.Find("SupportWristSocket"), mount.Find("Muzzle"),
                    nearUpper, nearFore, triggerHand, farUpper, farFore, supportHand,
                    nearThigh, nearShin, nearBoot, farThigh, farShin, farBoot, slide, firingHead);
                rig.SetCombatPose(0, false, 0, 0);
                root.AddComponent<RahmanDefenderPresentation>();
                Save(root, HeroFolder + "Rahman.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildShotgun()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(WeaponFolder + "PumpShotgun.png")
                .OfType<Sprite>().ToDictionary(sprite => sprite.name);
            var root = new GameObject("Shotgun");
            try
            {
                Transform mount = root.transform;
                Sprite receiver = sprites["PumpShotgunReceiver"];
                float ppu = receiver.pixelsPerUnit;
                Draw(Point(mount, receiver.name, 0, 0, ppu), receiver, 11);
                Transform slide = Point(mount, "ForendSlide", 844, 90, ppu);
                Sprite wood = sprites["PumpShotgunForend"];
                Draw(Point(slide, wood.name, 0, 0, ppu), wood, 12);
                Point(mount, "Muzzle", 1156, 138, ppu);
                // Wrist sockets are offset from the wood by the painted palm lengths.
                Point(mount, "TriggerWristSocket", 225, -5, ppu);
                Point(slide, "SupportWristSocket", -148, -56, ppu);
                return Save(root, WeaponFolder + "Shotgun.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject Save(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) throw new InvalidOperationException($"Could not save {path}.");
            return prefab;
        }

        private static Transform Point(Transform parent, string name, float x, float y, float ppu)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.localPosition = new Vector3(x, y) / ppu;
            return point;
        }

        private static void Draw(Transform point, Sprite sprite, int order)
        {
            var renderer = point.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
        }
    }
}
