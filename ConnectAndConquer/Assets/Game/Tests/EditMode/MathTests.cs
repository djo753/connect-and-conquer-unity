using NUnit.Framework;
using CC.Core;

namespace CC.Tests
{
    public class MathTests
    {
        [Test]
        public void SegDist_PerpendicularToEndpoint()
        {
            // P=(0,0), segment (1,0)-(1,2): nearest is (1,0), distance 1.
            Assert.AreEqual(1f, MathK.SegDist(0, 0, 1, 0, 1, 2), 1e-5f);
        }

        [Test]
        public void SegDist_PerpendicularToMiddle()
        {
            // P=(2,1), segment (0,0)-(4,0): nearest is (2,0), distance 1.
            Assert.AreEqual(1f, MathK.SegDist(2, 1, 0, 0, 4, 0), 1e-5f);
        }

        [Test]
        public void SegDist_DegenerateSegmentIsPointDistance()
        {
            // Zero-length segment -> distance to the point.
            Assert.AreEqual(5f, MathK.SegDist(0, 0, 3, 4, 3, 4), 1e-5f);
        }

        [Test]
        public void Clamp_And_Lerp()
        {
            Assert.AreEqual(0f, MathK.Clamp(-1f, 0f, 1f));
            Assert.AreEqual(1f, MathK.Clamp(2f, 0f, 1f));
            Assert.AreEqual(0.5f, MathK.Lerp(0f, 1f, 0.5f), 1e-6f);
        }

        [Test]
        public void DeterministicRandom_IsRepeatableAndInRange()
        {
            var a = new DeterministicRandom(42);
            var b = new DeterministicRandom(42);
            for (int i = 0; i < 1000; i++)
            {
                float va = a.NextFloat();
                Assert.AreEqual(va, b.NextFloat(), 0f, "same seed must reproduce the sequence");
                Assert.GreaterOrEqual(va, 0f);
                Assert.Less(va, 1f);
            }
        }
    }
}
