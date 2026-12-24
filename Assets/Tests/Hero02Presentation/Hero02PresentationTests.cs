#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Survive.Tests.Hero02Presentation
{
    public sealed class Hero02PresentationTests
    {
        private const string PrefabPath = "Assets/Features/Heroes/Hero02/Prefabs/Hero02Defender.prefab";
        private const string RigArt = "Assets/Features/Heroes/Hero02/Art/RigLayers/";
        private GameObject _hero;
        private Component _presentation;
        private Transform _aimPivot;
        private Transform _weaponSocket;

        [SetUp]
        public void InstantiateHero()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            _hero = Object.Instantiate(prefab);
            Type presentationType = Type.GetType("Survive.Heroes.Hero02Presentation, Assembly-CSharp", true);
            _presentation = _hero.GetComponent(presentationType);
            Assert.That(_presentation, Is.Not.Null);
            _aimPivot = GetAttachment("AimPivot");
            _weaponSocket = GetAttachment("WeaponSocket");
        }

        [TearDown]
        public void DestroyHero()
        {
            Object.DestroyImmediate(_hero);
        }

        [Test]
        public void ImportedHeroHasAVisibleBodyAndAnIndependentAimPivot()
        {
            SpriteRenderer body = AssertLayer(_hero.transform, "Body", "FiringStanceBody");
            Assert.That(body.flipX || body.flipY, Is.False);
            Assert.That(body.transform.localPosition.y, Is.Zero);
            Assert.That(body.sprite.pivot.y, Is.EqualTo(28f).Within(0.01f));
            Assert.That(body.sprite.pixelsPerUnit, Is.EqualTo(1150f));
            Assert.That(_hero.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(7));
            AssertLayer(body.transform, "NearUpperArm");
            AssertLayer(body.transform, "NearForearm");
            AssertLayer(body.transform, "FarUpperArm");
            AssertLayer(body.transform, "FarForearm");
            AssertLayer(_weaponSocket, "GripHand");
            AssertLayer(_weaponSocket, "SupportHand");
            Assert.That(_aimPivot.parent, Is.EqualTo(_hero.transform));
            Assert.That(_weaponSocket.parent, Is.EqualTo(_aimPivot));
            Assert.That(_aimPivot.localPosition.y, Is.InRange(0.85f, 0.95f));
        }

        [TestCase("NearForearm")]
        [TestCase("FarForearm")]
        public void ForearmArtTapersToTheWrist(string name)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.That(texture.LoadImage(File.ReadAllBytes(RigArt + name + ".png")), Is.True);
                Color32[] pixels = texture.GetPixels32();
                int CountVisiblePixels(int topRow)
                {
                    int from = (texture.height - topRow - 1) * texture.width;
                    int count = 0;
                    for (int x = 0; x < texture.width; x++)
                    {
                        if (pixels[from + x].a >= 128)
                        {
                            count++;
                        }
                    }

                    return count;
                }

                int proximalWidth = CountVisiblePixels(90);
                int cuffWidth = CountVisiblePixels(430);
                Assert.That((float)cuffWidth / proximalWidth, Is.InRange(0.35f, 0.72f));
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [UnityTest]
        public IEnumerator IdleAimAndRecoilKeepTheWeaponOnTheAimLine()
        {
            Assert.That(_weaponSocket.right.y, Is.LessThan(0f), "Idle lowers the weapon.");
            Transform body = _hero.transform.Find("Body");
            Vector3 rearBoot = body.TransformPoint(new Vector3(-0.25f, 0f, 0f));
            Vector3 frontBoot = body.TransformPoint(new Vector3(0.25f, 0f, 0f));
            AssertConnectedArms();
            Transform nearForearm = _hero.transform.Find("Body/NearForearm");
            Transform farForearm = _hero.transform.Find("Body/FarForearm");
            Quaternion idleNear = nearForearm.rotation;
            Quaternion idleFar = farForearm.rotation;
            Vector3 restPosition = _weaponSocket.localPosition;
            _aimPivot.rotation = Quaternion.Euler(0f, 0f, -24f);
            Invoke("SetAiming", true);
            Assert.That(Vector3.Dot(_weaponSocket.right, _aimPivot.right), Is.EqualTo(1f).Within(0.0001f));
            AssertConnectedArms();
            Assert.That(body.TransformPoint(new Vector3(-0.25f, 0f, 0f)), Is.EqualTo(rearBoot));
            Assert.That(body.TransformPoint(new Vector3(0.25f, 0f, 0f)), Is.EqualTo(frontBoot));
            Assert.That(Quaternion.Angle(nearForearm.rotation, idleNear), Is.GreaterThan(2f));
            Assert.That(Quaternion.Angle(farForearm.rotation, idleFar), Is.GreaterThan(2f));

            _aimPivot.rotation = Quaternion.Euler(0f, 0f, 24f);
            yield return null;
            yield return null;
            AssertConnectedArms();

            Vector3 nearBeforeShot = nearForearm.position;
            Vector3 farBeforeShot = farForearm.position;
            Invoke("PlayShot");
            Assert.That(_weaponSocket.localPosition.x, Is.LessThan(restPosition.x));
            Assert.That(_weaponSocket.localPosition.y, Is.EqualTo(restPosition.y));
            Assert.That(Vector3.Dot(_weaponSocket.right, _aimPivot.right), Is.EqualTo(1f).Within(0.0001f));
            AssertConnectedArms();
            Assert.That(body.TransformPoint(new Vector3(-0.25f, 0f, 0f)), Is.EqualTo(rearBoot));
            Assert.That(body.TransformPoint(new Vector3(0.25f, 0f, 0f)), Is.EqualTo(frontBoot));
            Assert.That(Vector3.Distance(nearForearm.position, nearBeforeShot), Is.GreaterThan(0.001f));
            Assert.That(Vector3.Distance(farForearm.position, farBeforeShot), Is.GreaterThan(0.001f));

            yield return new WaitForSeconds(0.15f);
            Assert.That(_weaponSocket.localPosition, Is.EqualTo(restPosition));
            Assert.That(Vector3.Dot(_weaponSocket.right, _aimPivot.right), Is.EqualTo(1f).Within(0.0001f));
            AssertConnectedArms();

            Invoke("PlayShot");
            Invoke("ResetPose");
            Assert.That(_weaponSocket.localPosition, Is.EqualTo(restPosition));
            Assert.That(Quaternion.Angle(_weaponSocket.rotation, _aimPivot.rotation), Is.GreaterThan(0f));
            AssertConnectedArms();
        }

        private static SpriteRenderer AssertLayer(Transform parent, string name, string spriteName = null)
        {
            Transform layer = parent.Find(name);
            Assert.That(layer, Is.Not.Null, name);
            SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
            Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy, Is.True, name);
            Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(RigArt + (spriteName ?? name) + ".png"));
            return renderer;
        }

        private void AssertConnectedArms()
        {
            AssertArm("Near", "GripHand", new Vector3(-0.005555556f, -0.07f), 360f / 2000f, 405f / 2450f);
            AssertArm("Far", "SupportHand", new Vector3(0.225f, -0.0166667f), 355f / 1900f, 408f / 2300f);
        }

        private void AssertArm(string side, string handName, Vector3 grip, float upperLength, float lowerLength)
        {
            Transform upper = _hero.transform.Find($"Body/{side}UpperArm");
            Transform lower = _hero.transform.Find($"Body/{side}Forearm");
            Transform hand = _weaponSocket.Find(handName);
            Transform wrist = hand.Find($"{side} Wrist");
            Assert.That(Vector3.Distance(hand.position, _weaponSocket.TransformPoint(grip)), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(upper.TransformPoint(Vector3.down * upperLength), lower.position),
                Is.LessThan(0.0001f), side + " elbow");
            Assert.That(Vector3.Distance(lower.TransformPoint(Vector3.down * lowerLength), wrist.position),
                Is.LessThan(0.0001f), side + " cuff");
            Assert.That(lower.localScale.y, Is.EqualTo(1f).Within(0.001f), side + " forearm length");
        }

        private Transform GetAttachment(string property)
        {
            return (Transform)_presentation.GetType().GetProperty(property).GetValue(_presentation);
        }

        private void Invoke(string methodName, params object[] arguments)
        {
            MethodInfo method = _presentation.GetType().GetMethod(methodName);
            method.Invoke(_presentation, arguments);
        }
    }
}
#endif
