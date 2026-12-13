using BuyucuArena.Spells;
using NUnit.Framework;

namespace BuyucuArena.Tests.Spells
{
    public sealed class EnergyStateTests
    {
        [Test]
        public void TreeEditsClampWithoutRefilling_AndReconcileRestoresWithNewMaximum()
        {
            var energy = new EnergyState();
            energy.TrySpend(60);
            for (int i = 0; i < 100; i++)
            {
                energy.Configure(140, 1.3f);
                energy.Configure(100, 0.7f);
                Assert.That(energy.Current, Is.EqualTo(40));
            }
            energy.Advance(1);
            Assert.That(energy.Current, Is.EqualTo(47));
            energy.Configure(140, 1.3f);
            energy.Restore(130);
            Assert.That(energy.Current, Is.EqualTo(130));
            energy.Configure(80, 1);
            Assert.That(energy.Current, Is.EqualTo(80));
            energy.Configure(140, 1);
            Assert.That(energy.Current, Is.EqualTo(80));
            energy.Fill();
            Assert.That(energy.Current, Is.EqualTo(140));
        }

        [Test]
        public void StartsFull_SpendsAndRegenerates_ClampsAndFills()
        {
            var energy = new EnergyState();
            Assert.That(energy.Max, Is.EqualTo(100f));
            Assert.That(energy.Current, Is.EqualTo(100f));
            Assert.That(energy.TrySpend(45f), Is.True);
            Assert.That(energy.Current, Is.EqualTo(55f));
            energy.Advance(1f);
            Assert.That(energy.Current, Is.EqualTo(65f));
            energy.Advance(float.MaxValue);
            Assert.That(energy.Current, Is.EqualTo(100f));
            energy.TrySpend(100f);
            energy.Fill();
            Assert.That(energy.Current, Is.EqualTo(100f));
        }

        [Test]
        public void InsufficientEnergy_IsUnchanged_AndServerToleranceClampsToZero()
        {
            var energy = new EnergyState();
            energy.Restore(19.5f);
            Assert.That(energy.CanSpend(20f), Is.False);
            Assert.That(energy.TrySpend(20f), Is.False);
            Assert.That(energy.Current, Is.EqualTo(19.5f));
            Assert.That(energy.CanSpend(20f, EnergyState.ServerTolerance), Is.True);
            Assert.That(energy.Current, Is.EqualTo(19.5f));
            Assert.That(energy.TrySpend(20f, EnergyState.ServerTolerance), Is.True);
            Assert.That(energy.Current, Is.Zero);
            Assert.That(energy.TrySpend(0f), Is.True);
            Assert.That(energy.Current, Is.Zero);
            energy.Restore(18.99f);
            Assert.That(energy.TrySpend(20f, EnergyState.ServerTolerance), Is.False);
            energy.Restore(19f);
            Assert.That(energy.TrySpend(20f, EnergyState.ServerTolerance), Is.True);
            Assert.That(energy.Current, Is.Zero);
        }

        [Test]
        public void Add_ReturnsOnlyTheActualGain()
        {
            var energy = new EnergyState();
            energy.Restore(80f);
            Assert.That(energy.Add(50f), Is.EqualTo(20f));
            Assert.That(energy.Current, Is.EqualTo(100f));
            Assert.That(energy.Add(50f), Is.Zero);
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidInputs_DoNotChangeEnergy(float invalid)
        {
            var energy = new EnergyState();
            energy.Restore(50f);
            energy.Advance(invalid);
            Assert.That(energy.Add(invalid), Is.Zero);
            Assert.That(energy.CanSpend(invalid), Is.False);
            Assert.That(energy.TrySpend(invalid), Is.False);
            Assert.That(energy.CanSpend(20f, invalid), Is.False);
            Assert.That(energy.TrySpend(20f, invalid), Is.False);
            Assert.That(energy.Current, Is.EqualTo(50f));
        }

        [TestCase(-1f, 0f)]
        [TestCase(55f, 55f)]
        [TestCase(101f, 100f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 0f)]
        [TestCase(float.NegativeInfinity, 0f)]
        public void Restore_ClampsFiniteValues_AndClearsNonFinite(float value, float expected)
        {
            var energy = new EnergyState();
            energy.Restore(value);
            Assert.That(energy.Current, Is.EqualTo(expected));
        }
    }
}
