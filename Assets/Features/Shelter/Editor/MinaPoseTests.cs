using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Shelter.Tests
{
    using Survive.Heroes;

    public sealed class MinaPoseTests
    {
        private Sprite _source;
        private MinaPose _pose;

        [SetUp]
        public void SetUp()
        {
            _source = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Features/Heroes/Mina/Frames/mina_command_radio_01.png");
            _pose = new MinaPose(_source);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_pose.Mesh);

        [Test]
        public void LoweringRadioKeepsGripUprightAndBootsPlanted()
        {
            var raised = _pose.Mesh.vertices;
            _pose.Sample(0, 1, -1);
            var lowered = _pose.Mesh.vertices;
            int radio = 0, boots = 0;
            Vector3 movement = default;
            for (int i = 0; i < raised.Length; i++)
            {
                Vector2 pixel = (Vector2)raised[i] * _source.pixelsPerUnit + _source.pivot;
                if (pixel.y < 100)
                {
                    Assert.AreEqual(raised[i], lowered[i]);
                    boots++;
                }
                if (pixel.x > 310 && pixel.y > 370)
                {
                    Vector3 delta = lowered[i] - raised[i];
                    if (radio++ == 0) movement = delta;
                    Assert.Less((movement - delta).magnitude, 0.00001f);
                }
            }
            Assert.Greater(boots, 0);
            Assert.Greater(radio, 1);
            Assert.Greater(movement.x, 0.03f);
            Assert.Less(movement.y, -0.01f);
        }

        [Test]
        public void SamplingIsAbsoluteAndPreservesTextureCoordinates()
        {
            var mesh = _pose.Mesh;
            var raised = mesh.vertices;
            var uv = mesh.uv;
            _pose.Sample(1, 0, 1);
            CollectionAssert.AreNotEqual(raised, mesh.vertices);
            _pose.Sample(1, 0, 0);
            CollectionAssert.AreEqual(raised, mesh.vertices);
            CollectionAssert.AreEqual(uv, mesh.uv);
        }
    }
}
