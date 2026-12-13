using BuyucuArena.Audio;
using BuyucuArena.Pickups;
using NUnit.Framework;

namespace BuyucuArena.Tests.Audio
{
    public class PickupSoundsTests
    {
        [Test]
        public void PotionKinds_MapToTheirOwnSounds()
        {
            Assert.That(PickupSounds.ForPotion(PotionKind.Health), Is.EqualTo(SoundEvent.HealthPotion));
            Assert.That(PickupSounds.ForPotion(PotionKind.Energy), Is.EqualTo(SoundEvent.EnergyPotion));
            Assert.That(PickupSounds.CrateBreak, Is.EqualTo(SoundEvent.CrateBreak));
        }

        [Test]
        public void NewSoundEvents_AreAppendedWithoutRenumbering()
        {
            Assert.That((int)SoundEvent.Melt, Is.EqualTo(31));
            Assert.That((int)SoundEvent.HealthPotion, Is.EqualTo(32));
            Assert.That((int)SoundEvent.EnergyPotion, Is.EqualTo(33));
            Assert.That((int)SoundEvent.CrateBreak, Is.EqualTo(34));
            Assert.That((int)SoundEvent.NoEnergy, Is.EqualTo(35));
        }
    }
}
