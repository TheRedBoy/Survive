using NUnit.Framework;
using Survive.Heroes;
using UnityEditor;
using UnityEngine;

namespace Survive.Tests.Arash
{
    public sealed class ArashMotionTests
    {
        private const string PrefabPath = "Assets/Features/Heroes/Arash/Arash.prefab";
        private const int SamplesPerSecond = 120;
        private const float ContactTolerance = 0.00005f;
        private GameObject _instance;
        private ArashRig _rig;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            _instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            _rig = _instance.GetComponent<ArashRig>();
            Assert.That(_rig, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_instance != null)
                Object.DestroyImmediate(_instance);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void CombatSweepKeepsBothBootsPlantedAndHandsLocked(float kick)
        {
            Vector3 near = _rig.NearLeg.End.position;
            Vector3 far = _rig.FarLeg.End.position;
            _rig.SampleLoop(5.9f);
            for (float degrees = 10f; degrees >= -60f; degrees -= 0.5f)
            {
                _rig.SetCombatPose(degrees, true, kick, 0f);
                Assert.That(BoreAngle(), Is.EqualTo(degrees).Within(0.01f));
                AssertAt(near, _rig.NearLeg.End.position, degrees, "rear boot");
                AssertAt(far, _rig.FarLeg.End.position, degrees, "leading boot");
                AssertAt(_rig.TriggerSocket.position, _rig.NearArm.End.position, degrees, "trigger wrist");
                AssertAt(_rig.SupportSocket.position, _rig.FarArm.End.position, degrees, "support wrist");
            }
        }

        [Test]
        public void CombatAdapterUsesTheRigMuzzleAndRecoversFromRecoil()
        {
            var hero = _instance.GetComponent<IDefenderPresentation>();
            Assert.That(hero.Muzzle, Is.SameAs(_rig.Muzzle));
            Assert.That(hero.AimPivot, Is.SameAs(_rig.Rifle));
            hero.ResetPose();
            Vector2 target = hero.AimPivot.position + new Vector3(3f, -4.5f);
            hero.Aim(target);
            Assert.That(BoreAngle(), Is.InRange(-57f, -55f));
            float stock = hero.AimPivot.position.x;
            hero.PlayShot();
            Assert.That(hero.AimPivot.position.x, Is.LessThan(stock - 0.01f));
            hero.ResetPose();
            hero.Aim(target);
            Assert.That(hero.AimPivot.position.x, Is.EqualTo(stock).Within(ContactTolerance));
        }

        [TestCase(1f, 0f)]
        [TestCase(1.7f, 31f)]
        public void FeetHandsAndMuzzleStayRegisteredForEveryPose(float scale, float angle)
        {
            Transform root = _instance.transform;
            root.SetPositionAndRotation(new Vector3(3.2f, -2.7f), Quaternion.Euler(0, 0, angle));
            root.localScale = Vector3.one * scale;
            Vector3 nearFoot = _rig.NearLeg.End.position;
            Vector3 farFoot = _rig.FarLeg.End.position;
            Quaternion nearBootRotation = _rig.NearLeg.End.rotation;
            Quaternion farBootRotation = _rig.FarLeg.End.rotation;
            Quaternion nearGrip = Quaternion.Inverse(_rig.Rifle.rotation) * _rig.NearArm.End.rotation;
            Quaternion farGrip = Quaternion.Inverse(_rig.Rifle.rotation) * _rig.FarArm.End.rotation;
            Vector3 muzzle = _rig.Rifle.InverseTransformPoint(_rig.Muzzle.position);
            Assert.That(muzzle.x, Is.GreaterThan(_rig.Rifle.InverseTransformPoint(_rig.SupportSocket.position).x));
            float peakBootDrift = 0f;
            float peakGripDrift = 0f;

            for (int i = 0; i <= ArashRig.LoopDuration * SamplesPerSecond; i++)
            {
                float t = (float)i / SamplesPerSecond;
                _rig.SampleLoop(t);
                float rearDrift = AssertAt(nearFoot, _rig.NearLeg.End.position, t, "rear boot");
                float frontDrift = AssertAt(farFoot, _rig.FarLeg.End.position, t, "leading boot");
                float triggerDrift = AssertAt(_rig.TriggerSocket.position, _rig.NearArm.End.position, t, "trigger wrist");
                float supportDrift = AssertAt(_rig.SupportSocket.position, _rig.FarArm.End.position, t, "support wrist");
                peakBootDrift = Mathf.Max(peakBootDrift, Mathf.Max(rearDrift, frontDrift));
                peakGripDrift = Mathf.Max(peakGripDrift, Mathf.Max(triggerDrift, supportDrift));
                AssertAt(_rig.Rifle.TransformPoint(muzzle), _rig.Muzzle.position, t, "muzzle tip");
                AssertRotation(nearBootRotation, _rig.NearLeg.End.rotation, t);
                AssertRotation(farBootRotation, _rig.FarLeg.End.rotation, t);
                AssertRotation(_rig.Rifle.rotation * nearGrip, _rig.NearArm.End.rotation, t);
                AssertRotation(_rig.Rifle.rotation * farGrip, _rig.FarArm.End.rotation, t);
                AssertRotation(_rig.Rifle.rotation, _rig.Muzzle.rotation, t);
            }
            TestContext.WriteLine($"Peak displacement in world units: boots {peakBootDrift:G7}, wrists from sockets {peakGripDrift:G7}.");
        }

        [Test]
        public void JointsKeepTheirBendAndMoveContinuouslyAcrossTheLoopBoundary()
        {
            var limbs = new[] { _rig.NearArm, _rig.FarArm, _rig.NearLeg, _rig.FarLeg };
            float[] sides = new float[limbs.Length];
            for (int i = 0; i < limbs.Length; i++)
                sides[i] = Mathf.Sign(BendHeight(limbs[i]));
            Assert.That(sides[0], Is.EqualTo(-1f), "trigger elbow must tuck below the wrist line");
            Assert.That(sides[1], Is.EqualTo(-1f), "support elbow must tuck below the wrist line");

            Transform[] joints = _instance.GetComponentsInChildren<Transform>();
            var previousAngles = new Quaternion[joints.Length];
            var previousPositions = new Vector3[joints.Length];
            float peakTurn = 0f;
            float peakTravel = 0f;
            float minimumBend = float.MaxValue;
            for (int frame = -1; frame <= ArashRig.LoopDuration * SamplesPerSecond; frame++)
            {
                _rig.SampleLoop((float)frame / SamplesPerSecond);
                for (int i = 0; i < joints.Length; i++)
                {
                    if (frame >= 0)
                    {
                        peakTurn = Mathf.Max(peakTurn, Quaternion.Angle(previousAngles[i], joints[i].rotation));
                        peakTravel = Mathf.Max(peakTravel, Vector3.Distance(previousPositions[i], joints[i].position));
                    }
                    previousAngles[i] = joints[i].rotation;
                    previousPositions[i] = joints[i].position;
                }
                for (int i = 0; i < limbs.Length; i++)
                    minimumBend = Mathf.Min(minimumBend, sides[i] * BendHeight(limbs[i]));
            }
            TestContext.WriteLine($"Peak step at {SamplesPerSecond} Hz: {peakTurn:F4} degrees, {peakTravel:G7} world units. Minimum bend height: {minimumBend:G7} world units.");
            Assert.That(minimumBend, Is.GreaterThan(0.003f), "joint crossed or collapsed onto its reach line");
            Assert.That(peakTurn, Is.LessThan(5f), "degrees per 1/120 s");
            Assert.That(peakTravel, Is.LessThan(0.014f), "world units per 1/120 s");
        }

        [Test]
        public void AimPassesThroughSupportedLevelStanceAndRecoversAfterRecoil()
        {
            _rig.SampleLoop(0f);
            Assert.That(BoreAngle(), Is.LessThan(-18f));
            _rig.SampleLoop(2.4f);
            Assert.That(BoreAngle(), Is.EqualTo(0f).Within(0.1f));
            _rig.SampleLoop(3.25f);
            Assert.That(BoreAngle(), Is.GreaterThan(6f));
            _rig.SampleLoop(4.65f);
            Assert.That(BoreAngle(), Is.LessThan(-8f));

            _rig.SampleLoop(5.65f);
            Transform[] joints = _instance.GetComponentsInChildren<Transform>();
            var recoveredPositions = new Vector3[joints.Length];
            var recoveredRotations = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                recoveredPositions[i] = joints[i].position;
                recoveredRotations[i] = joints[i].rotation;
            }
            Vector3 stock = _rig.Rifle.position;
            _rig.SampleLoop(5.9f);
            Assert.That(_rig.Rifle.position.x, Is.LessThan(stock.x - 0.01f));
            Assert.That(BoreAngle(), Is.GreaterThan(2f));

            foreach (float t in new[] { 6.35f, 6.35f + ArashRig.LoopDuration })
            {
                _rig.SampleLoop(0.19f);
                _rig.SampleLoop(t);
                for (int i = 0; i < joints.Length; i++)
                {
                    AssertAt(recoveredPositions[i], joints[i].position, t, joints[i].name);
                    AssertRotation(recoveredRotations[i], joints[i].rotation, t);
                }
            }
        }

        private float BoreAngle() => Vector2.SignedAngle(Vector2.right, _rig.Muzzle.right);

        private static float BendHeight(ArashRig.Limb limb)
        {
            Vector2 reach = limb.End.position - limb.Upper.position;
            Vector2 bend = limb.Lower.position - limb.Upper.position;
            return Vector2.Dot(Vector2.Perpendicular(reach.normalized), bend);
        }

        private static float AssertAt(Vector3 expected, Vector3 actual, float seconds, string contact)
        {
            float drift = Vector3.Distance(expected, actual);
            Assert.That(drift, Is.LessThan(ContactTolerance), "{0} at {1:F4} s", contact, seconds);
            return drift;
        }

        private static void AssertRotation(Quaternion expected, Quaternion actual, float seconds)
        {
            Assert.That(Quaternion.Angle(expected, actual), Is.LessThan(0.1f),
                "orientation mismatch at {0:F4} s", seconds);
        }
    }
}
