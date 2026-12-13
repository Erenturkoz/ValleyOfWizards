using BuyucuArena.Audio;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Audio
{
    public sealed class DashSoundsTests
    {
        [TestCase((byte)0, SoundEvent.DashFire)]
        [TestCase((byte)1, SoundEvent.DashFrost)]
        [TestCase((byte)2, SoundEvent.DashStorm)]
        [TestCase((byte)3, SoundEvent.DashWater)]
        [TestCase((byte)4, SoundEvent.DashEarth)]
        public void EachKitHasItsOwnDashSound(byte kit, SoundEvent expected) =>
            Assert.That(DashSounds.StartOf(kit), Is.EqualTo(expected));

        [Test]
        public void UnknownKit_FallsBackToTheGenericDodge() =>
            Assert.That(DashSounds.StartOf(200), Is.EqualTo(SoundEvent.Dodge));

        [Test]
        public void NewEventsAreAppendedAfterNoEnergy_NothingRenumbered()
        {
            Assert.That((int)SoundEvent.DashFire, Is.EqualTo((int)SoundEvent.NoEnergy + 1));
            Assert.That((int)SoundEvent.DashSlam, Is.EqualTo((int)SoundEvent.NoEnergy + 6));
            Assert.That((int)SoundEvent.Dodge, Is.EqualTo(18));
        }

        [Test]
        public void EveryDashSoundIsInTheBank_AndTheSlamIsThreeDimensional()
        {
            AudioAssetBuilder.Build();
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioAssetBuilder.BankPath);
            foreach (var e in new[] { SoundEvent.DashFire, SoundEvent.DashFrost, SoundEvent.DashStorm,
                SoundEvent.DashWater, SoundEvent.DashEarth, SoundEvent.DashSlam })
            {
                Assert.That(bank.TryGet(e, out var entry), Is.True, e.ToString());
                Assert.That(entry.layers, Is.Not.Empty, e.ToString());
                Assert.That(entry.ui, Is.False, e + " is a world sound");
            }
            Assert.That(DashSounds.Slam, Is.EqualTo(SoundEvent.DashSlam));
        }
    }
}
