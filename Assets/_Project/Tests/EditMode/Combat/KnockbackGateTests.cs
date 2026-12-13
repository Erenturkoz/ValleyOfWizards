using BuyucuArena.Combat;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Combat
{
    public class KnockbackGateTests
    {
        private static KnockbackGate NewGate() => new KnockbackGate(1f / 60f);

        [TestCase(9f, 13f)]
        [TestCase(13f, 9f)]
        public void SameTickThrows_StrongestIsThirteenRegardlessOfOrder(float first, float second)
        {
            var gate = NewGate();
            Vector3 a = gate.Filter(Vector3.right * first, 100);
            Vector3 b = gate.Filter(Vector3.forward * second, 100);
            Assert.That(a.magnitude, Is.EqualTo(first));
            Assert.That(b.magnitude, Is.EqualTo(second));
            Assert.That(KnockbackGate.Strongest(a, b).magnitude, Is.EqualTo(13f));
        }

        [Test]
        public void SameTickThrows_InsideOlderWindowBothAreHalved()
        {
            var gate = NewGate();
            gate.Filter(Vector3.right * 13f, 100);
            Assert.That(gate.Filter(Vector3.right * 9f, 101).magnitude, Is.EqualTo(4.5f));
            Assert.That(gate.Filter(Vector3.forward * 13f, 101).magnitude, Is.EqualTo(6.5f));
        }

        [Test]
        public void DiagonalEight_StartsTheWindow()
        {
            var gate = NewGate();
            Vector3 diagonal = new Vector3(1f, 0f, 1f).normalized * 8f;
            Assert.That(gate.Filter(diagonal, 100).magnitude, Is.EqualTo(8f).Within(0.001f));
            Assert.That(gate.Filter(Vector3.right * 10f, 101).magnitude, Is.EqualTo(5f));
        }

        [Test]
        public void Reset_ClearsCachedReductionEvenOnTheSameTick()
        {
            var gate = NewGate();
            gate.Filter(Vector3.right * 13f, 100);
            gate.Filter(Vector3.right * 10f, 101);
            gate.Reset();
            Assert.That(gate.Filter(Vector3.right * 10f, 101).magnitude, Is.EqualTo(10f));
        }

        [Test]
        public void CapsAtThirteen()
        {
            Vector3 impulse = NewGate().Filter(new Vector3(12f, 99f, 16f), 1);
            Assert.That(impulse.magnitude, Is.EqualTo(13f).Within(0.001f));
            Assert.That(impulse.y, Is.Zero);
            Assert.That(Vector3.Distance(impulse.normalized, new Vector3(0.6f, 0f, 0.8f)), Is.LessThan(0.001f));
        }

        [Test]
        public void AfterAStrongThrow_NextIsHalvedForNinetyTicks()
        {
            var gate = NewGate();
            Assert.That(gate.Filter(Vector3.right * 13f, 100).magnitude, Is.EqualTo(13f));
            Assert.That(gate.Filter(Vector3.right * 10f, 189).magnitude, Is.EqualTo(5f));
            Assert.That(gate.Filter(Vector3.right * 10f, 190).magnitude, Is.EqualTo(10f));
        }

        [Test]
        public void WeakThrowsDoNotStartTheWindow()
        {
            var gate = NewGate();
            gate.Filter(Vector3.right * 7.9f, 1);
            Assert.That(gate.Filter(Vector3.right * 10f, 2).magnitude, Is.EqualTo(10f));
        }

        [Test]
        public void AHalvedThrowBelowEight_DoesNotExtendTheWindow()
        {
            var gate = NewGate();
            gate.Filter(Vector3.right * 8f, 100);
            Assert.That(gate.Filter(Vector3.right * 13f, 150).magnitude, Is.EqualTo(6.5f));
            Assert.That(gate.Filter(Vector3.right * 10f, 190).magnitude, Is.EqualTo(10f));
        }

        [Test]
        public void Strongest_KeepsTheLargerAndNeverAdds()
        {
            Vector3 strong = new Vector3(0f, 0f, 9f);
            Assert.That(KnockbackGate.Strongest(new Vector3(5f, 0f, 0f), strong), Is.EqualTo(strong));
            Assert.That(KnockbackGate.Strongest(strong, new Vector3(5f, 0f, 0f)), Is.EqualTo(strong));
        }

        [Test]
        public void Reset_ClearsTheWindow()
        {
            var gate = NewGate();
            gate.Filter(Vector3.right * 13f, 100);
            gate.Reset();
            Assert.That(gate.Filter(Vector3.right * 10f, 101).magnitude, Is.EqualTo(10f));
        }

        [Test]
        public void SameTickThrows_AndAWeakHitDuringAThrow_NeverAdd()
        {
            var gate = NewGate();
            Vector3 pending = gate.Filter(Vector3.right * 13f, 100);
            pending = KnockbackGate.Strongest(pending, gate.Filter(Vector3.forward * 13f, 100));
            Assert.That(pending, Is.EqualTo(Vector3.right * 13f));
            Vector3 active = Vector3.right * 12f;
            Assert.That(KnockbackGate.Strongest(active, gate.Filter(Vector3.forward * 5f, 101)), Is.EqualTo(active));
        }

        [Test]
        public void Window_CrossesTickWrap()
        {
            var gate = NewGate();
            uint start = uint.MaxValue - 40;
            gate.Filter(Vector3.right * 13f, start);
            Assert.That(gate.Filter(Vector3.right * 10f, unchecked(start + 89)).magnitude, Is.EqualTo(5f));
            Assert.That(gate.Filter(Vector3.right * 10f, unchecked(start + 90)).magnitude, Is.EqualTo(10f));
        }

        [Test]
        public void HalvingPrecedesCap_AndStrongReducedThrowExtendsWindow()
        {
            var gate = NewGate();
            gate.Filter(Vector3.right * 8f, 100);
            Assert.That(gate.Filter(Vector3.right * 20f, 150).magnitude, Is.EqualTo(10f));
            Assert.That(gate.Filter(Vector3.right * 10f, 239).magnitude, Is.EqualTo(5f));
            Assert.That(gate.Filter(Vector3.right * 10f, 240).magnitude, Is.EqualTo(10f));
        }
    }
}
