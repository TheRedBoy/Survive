using NUnit.Framework;
using Survive.Heroes;
using UnityEditor;
using UnityEngine;

namespace Survive.Tests.Hero02Rig
{
    public sealed class Hero02UpperBodyRigTests
    {
        private const string PrefabPath =
            "Assets/Features/Heroes/Hero02/RigPrototype/Hero02UpperBodyRig.prefab";
        private const float PositionTolerance = 0.0001f;
        private const float AlignmentTolerance = 0.001f;

        private GameObject _instance;
        private Hero02UpperBodyRig _rig;

        [SetUp]
        public void InstantiateRig()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            _rig = _instance.GetComponent<Hero02UpperBodyRig>();
            Assert.That(_rig, Is.Not.Null);
        }

        [TearDown]
        public void DestroyRig()
        {
            if (_instance != null)
                Object.DestroyImmediate(_instance);
        }

        [Test]
        public void Prefab_UsesDistinctArmPivotsAndMountsRifleToHand()
        {
            Assert.That(_rig.UpperArm, Is.Not.Null);
            Assert.That(_rig.Forearm, Is.Not.Null);
            Assert.That(_rig.Hand, Is.Not.Null);
            Assert.That(_rig.WeaponSocket, Is.Not.Null);
            Assert.That(_rig.Muzzle, Is.Not.Null);
            Assert.That(_rig.AimOrigin, Is.Not.Null);
            Assert.That(_rig.Forearm.parent, Is.SameAs(_rig.UpperArm));
            Assert.That(_rig.Hand.parent, Is.SameAs(_rig.Forearm));
            Assert.That(_rig.WeaponSocket.parent, Is.SameAs(_rig.Hand));
            Assert.That(_rig.Muzzle.parent, Is.SameAs(_rig.WeaponSocket));
            Assert.That(ShoulderToElbow(), Is.GreaterThan(PositionTolerance));
            Assert.That(ElbowToWrist(), Is.GreaterThan(PositionTolerance));
            _rig.SetAimAngle(0f);
            AssertBoreAligned(0f);
        }

        [TestCase(-18f, -18f)]
        [TestCase(18f, 18f)]
        [TestCase(-90f, -30f)]
        [TestCase(90f, 30f)]
        public void Aim_TracksClampedAngleWithoutStretchingArm(float requestedAngle, float expectedAngle)
        {
            _instance.transform.SetPositionAndRotation(
                new Vector3(3f, -2f, 0f), Quaternion.Euler(0f, 0f, 13f));
            _rig.SetAimAngle(0f);
            var restingHand = _rig.Hand.position;
            var socketMount = _rig.WeaponSocket.localPosition;
            var upperArmLength = ShoulderToElbow();
            var forearmLength = ElbowToWrist();

            _rig.SetAimAngle(requestedAngle);

            Assert.That(Vector3.Distance(_rig.Hand.position, restingHand), Is.GreaterThan(PositionTolerance));
            Assert.That(ShoulderToElbow(), Is.EqualTo(upperArmLength).Within(PositionTolerance));
            Assert.That(ElbowToWrist(), Is.EqualTo(forearmLength).Within(PositionTolerance));
            Assert.That(Vector3.Distance(_rig.WeaponSocket.localPosition, socketMount),
                Is.LessThan(PositionTolerance));
            AssertBoreAligned(expectedAngle);
        }

        [Test]
        public void Shot_RecoilsAlongBoreAndReturnsWithRifleAttached()
        {
            const float aimAngle = 22f;
            _rig.SetAimAngle(aimAngle);
            var restingMuzzle = _rig.Muzzle.position;
            var restingHand = _rig.Hand.position;
            var socketMount = _rig.WeaponSocket.localPosition;
            var upperArmLength = ShoulderToElbow();
            var forearmLength = ElbowToWrist();
            var direction = WorldAimDirection(aimAngle);

            _rig.PlayShot();

            var immediateRecoil = Vector3.Dot(restingMuzzle - _rig.Muzzle.position, direction);
            Assert.That(immediateRecoil, Is.GreaterThan(PositionTolerance));
            Assert.That(Vector3.Dot(restingHand - _rig.Hand.position, direction),
                Is.EqualTo(immediateRecoil).Within(PositionTolerance));
            AssertBoreAligned(aimAngle);

            _rig.AdvanceRecoil(0.06f);

            var remainingRecoil = Vector3.Dot(restingMuzzle - _rig.Muzzle.position, direction);
            Assert.That(remainingRecoil, Is.GreaterThan(PositionTolerance).And.LessThan(immediateRecoil));
            Assert.That(ShoulderToElbow(), Is.EqualTo(upperArmLength).Within(PositionTolerance));
            Assert.That(ElbowToWrist(), Is.EqualTo(forearmLength).Within(PositionTolerance));
            Assert.That(Vector3.Distance(_rig.WeaponSocket.localPosition, socketMount),
                Is.LessThan(PositionTolerance));
            AssertBoreAligned(aimAngle);

            _rig.AdvanceRecoil(0.06f);

            Assert.That(Vector3.Distance(_rig.Muzzle.position, restingMuzzle), Is.LessThan(PositionTolerance));
            Assert.That(Vector3.Distance(_rig.Hand.position, restingHand), Is.LessThan(PositionTolerance));
            AssertBoreAligned(aimAngle);
        }

        private float ShoulderToElbow() => Vector3.Distance(_rig.UpperArm.position, _rig.Forearm.position);

        private float ElbowToWrist() => Vector3.Distance(_rig.Forearm.position, _rig.Hand.position);

        private Vector3 WorldAimDirection(float angle)
        {
            var localDirection = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            return _instance.transform.TransformDirection(localDirection);
        }

        private void AssertBoreAligned(float angle)
        {
            var direction = WorldAimDirection(angle);
            var originToMuzzle = _rig.Muzzle.position - _rig.AimOrigin.position;
            Assert.That(Vector3.Dot(originToMuzzle, direction), Is.GreaterThan(PositionTolerance));
            Assert.That(Vector3.Cross(originToMuzzle, direction).magnitude, Is.LessThan(AlignmentTolerance));
            Assert.That(Vector3.Angle(_rig.Muzzle.right, direction), Is.LessThan(0.1f));
        }
    }
}
