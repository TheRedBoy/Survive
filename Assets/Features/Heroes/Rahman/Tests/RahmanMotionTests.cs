using NUnit.Framework;
using Survive.Heroes;
using UnityEditor;
using UnityEngine;

namespace Survive.Tests.Rahman
{
    public sealed class RahmanMotionTests
    {
        private RahmanRig _rig;
        private Vector3 _rearFoot;
        private Vector3 _frontFoot;
        private Vector3 _slideRest;

        [SetUp]
        public void InstantiateRig()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Features/Heroes/Rahman/Rahman.prefab");
            _rig = Object.Instantiate(prefab).GetComponent<RahmanRig>();
            _rearFoot = _rig.NearLeg.End.position;
            _frontFoot = _rig.FarLeg.End.position;
            _slideRest = _rig.ForendSlide.localPosition;
        }

        [TearDown]
        public void Dispose()
        {
            if (_rig != null) Object.DestroyImmediate(_rig.gameObject);
        }

        [Test]
        public void DifferentStockAndSlideCanSetTheirOwnWristPoses()
        {
            _rig.TriggerSocket.localPosition += new Vector3(.009f, -.004f);
            _rig.SupportSocket.localPosition += new Vector3(-.013f, .006f);
            _rig.TriggerSocket.localRotation = Quaternion.Euler(0, 0, 7f);
            _rig.SupportSocket.localRotation = Quaternion.Euler(0, 0, -6f);

            foreach (float stroke in new[] { 0f, .5f, 1f, 0f })
            {
                _rig.SetCombatPose(-32f, true, 0, 0, stroke);
                CheckStroke(stroke);
                Assert.Less(Quaternion.Angle(_rig.TriggerSocket.rotation, _rig.NearArm.End.rotation), .1f);
                Assert.Less(Quaternion.Angle(_rig.SupportSocket.rotation, _rig.FarArm.End.rotation), .1f);
            }
        }

        [TestCase(0f, 0f)]
        [TestCase(1f, 0f)]
        [TestCase(0f, 1f)]
        public void CombatSweepKeepsBoreAlignedAndLimbsRegistered(float kick, float pump)
        {
            for (int pitch = -60; pitch <= 10; pitch++)
            {
                _rig.SetCombatPose(pitch, true, kick, 0f, pump);
                Assert.That(BoreAngle(), Is.EqualTo(pitch).Within(0.01f));
                CheckContacts();
            }
        }

        [Test]
        public void ShotRocksShoulderWithoutPitchingBarrelAndPumpsAcrossAimChanges()
        {
            var hero = _rig.GetComponent<RahmanDefenderPresentation>();
            hero.SetActive(true);
            Assert.That(BoreAngle(), Is.InRange(-28f, -25f));
            hero.Aim(hero.AimPivot.position + new Vector3(3f, -4f));
            Quaternion shot = hero.Muzzle.rotation;
            Quaternion shoulder = hero.AimPivot.parent.rotation;
            Vector3 stock = hero.AimPivot.localPosition;
            hero.PlayShot();
            Assert.That(Vector3.Distance(stock, hero.AimPivot.localPosition), Is.InRange(0.030f, 0.034f));
            Assert.That(Quaternion.Angle(shoulder, hero.AimPivot.parent.rotation), Is.InRange(3.2f, 3.6f));
            Assert.That(Quaternion.Angle(shot, hero.Muzzle.rotation), Is.LessThan(0.1f));
            hero.Advance(0.15f);
            Assert.That(Quaternion.Angle(shot, hero.Muzzle.rotation), Is.LessThan(0.1f));
            hero.ReturnToIdle();
            hero.Advance(0.23f);
            Assert.That(BoreAngle(), Is.InRange(-28f, -25f));
            CheckStroke(0f);
            hero.Advance(0.07f);
            CheckStroke(0.5f);
            hero.Aim(hero.AimPivot.position + Vector3.right);
            hero.Advance(0.07f);
            CheckStroke(1f);
            hero.Advance(0.08f);
            CheckStroke(0.5f);
            hero.Advance(0.08f);
            CheckStroke(0f);
        }

        [Test]
        public void ManualPumpReplacesScheduledStrokeAndResetOrDisableCancelsIt()
        {
            var hero = _rig.GetComponent<RahmanDefenderPresentation>();
            IDefenderPresentation post = hero;
            post.PlayShot();
            post.PlayPump();
            hero.Advance(0.14f);
            CheckStroke(1f);
            hero.Advance(0.38f);
            CheckStroke(0f);
            post.PlayShot();
            hero.Advance(0.45f);
            CheckStroke(0.5f);
            post.ResetPose();
            CheckStroke(0f);
            hero.Advance(0.07f);
            CheckStroke(0f);
            post.PlayPump();
            hero.Advance(0.14f);
            CheckStroke(1f);
            post.SetActive(false);
            CheckStroke(0f);
            post.SetActive(true);
            hero.Advance(0.08f);
            CheckStroke(0f);
        }

        [Test]
        public void PreviewStrokeMatchesCombatAndScrubsWithoutDrift()
        {
            _rig.SampleLoop(RahmanRig.PreviewShot + 0.52f);
            CheckStroke(1f);
            _rig.SampleLoop(0f);
            Assert.That(BoreAngle(), Is.InRange(-28f, -25f));
            CheckStroke(0f);
            _rig.SampleLoop(RahmanRig.PreviewShot + 0.6f + RahmanRig.LoopDuration);
            CheckStroke(0.5f);
            _rig.SampleLoop(RahmanRig.PreviewShot + 0.68f);
            CheckStroke(0f);
        }

        private float BoreAngle() => Vector2.SignedAngle(Vector2.right, _rig.Muzzle.right);

        private void CheckStroke(float fraction)
        {
            AssertAt(_slideRest + Vector3.left * (0.045f * fraction), _rig.ForendSlide.localPosition, "slide");
            CheckContacts();
        }

        private void CheckContacts()
        {
            AssertAt(_rearFoot, _rig.NearLeg.End.position, "near boot");
            AssertAt(_frontFoot, _rig.FarLeg.End.position, "far boot");
            AssertAt(_rig.TriggerSocket.position, _rig.NearArm.End.position, "trigger wrist");
            AssertAt(_rig.SupportSocket.position, _rig.FarArm.End.position, "support wrist");
        }

        private static void AssertAt(Vector3 expected, Vector3 actual, string label) =>
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.00005f), label);
    }
}
