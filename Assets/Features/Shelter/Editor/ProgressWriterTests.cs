using System.IO;
using NUnit.Framework;
using Survive.Waves;

namespace Survive.Shelter.Tests
{
    public sealed class ProgressWriterTests
    {
        [Test]
        public void FailedSave_RetainsPendingProgress()
        {
            int balance = 20;
            int persisted = 0;
            int failures = 0;
            var writer = new ProgressWriter(() =>
            {
                if (balance == 20)
                    throw new IOException("Storage unavailable");
                persisted = balance;
            });
            writer.WriteFailed += _ => failures++;
            writer.SaveNow(0);
            Assert.IsTrue(writer.Failed);
            Assert.IsFalse(writer.IsDue(1));
            Assert.IsTrue(writer.IsDue(2));
            writer.SaveNow(2);
            Assert.AreEqual(1, failures);
            balance = 40;
            Assert.IsTrue(writer.IsDue(4));
            writer.SaveNow(4);
            Assert.AreEqual(40, persisted);
            Assert.IsFalse(writer.Failed);
            Assert.IsFalse(writer.IsDue(10));
        }
    }
}
