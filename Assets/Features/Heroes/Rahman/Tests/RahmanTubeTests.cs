using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Survive.Tests.Rahman
{
    public sealed class RahmanTubeTests
    {
        [Test]
        public void ReceiverHasContinuousMagazineTubeBehindEntireForendStroke()
        {
            const string path = "Assets/Features/Weapons/PumpShotgun/PumpShotgun.png";
            Sprite receiver = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .Single(sprite => sprite.name == "PumpShotgunReceiver");
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string project = Directory.GetParent(Application.dataPath).FullName;
                Assert.That(source.LoadImage(File.ReadAllBytes(Path.Combine(project, path))), Is.True);

                // Sample the tube core from receiver to end cap with the wooden slide removed.
                int left = Mathf.RoundToInt(receiver.rect.x);
                int top = Mathf.RoundToInt(receiver.rect.yMax) - 1;
                for (int x = 665; x <= 1030; x++)
                    for (int y = 87; y <= 108; y++)
                        if (source.GetPixel(left + x, top - y).a < 0.95f)
                            Assert.Fail($"Gap in magazine tube at receiver pixel ({x}, {y}) from top left.");
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }
    }
}
