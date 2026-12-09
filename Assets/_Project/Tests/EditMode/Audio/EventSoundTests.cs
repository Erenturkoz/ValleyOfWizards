using BuyucuArena.Audio;
using BuyucuArena.Elements;
using NUnit.Framework;

namespace BuyucuArena.Tests.Audio
{
    public sealed class EventSoundTests
    {
        [Test]
        public void CastKey_PredictionAndConfirmationShareIdentity()
        {
            // Spell/position corrections and multishot pellets do not enter the volley key.
            var predicted = new CastSoundKey(7, 42);
            var confirmed = new CastSoundKey(7, 42);
            var history = new CastSoundHistory();
            Assert.That(predicted, Is.EqualTo(confirmed));
            Assert.That(predicted.GetHashCode(), Is.EqualTo(confirmed.GetHashCode()));
            Assert.That(history.TryAccept(predicted, 10d), Is.True);
            Assert.That(history.TryAccept(new CastSoundKey(7, 43), 10.05d), Is.True);
            Assert.That(history.TryAccept(confirmed, 10.1d), Is.False);
            Assert.That(history.TryAccept(confirmed, 11.9d), Is.False);
            Assert.That(history.TryAccept(new CastSoundKey(8, 42), 11.9d), Is.True);
        }

        [Test]
        public void CastHistory_SequenceCanWrapAndSceneHistoryCanReset()
        {
            var history = new CastSoundHistory();
            var key = new CastSoundKey(7, 0);
            Assert.That(history.TryAccept(key, 0d), Is.True);
            Assert.That(history.TryAccept(new CastSoundKey(7, 255), 1d), Is.True);
            Assert.That(history.TryAccept(key, 2d), Is.True);
            history.Clear();
            Assert.That(history.TryAccept(key, 2.1d), Is.True);
        }

        [Test]
        public void Countdown_OneBeepPerWholeSecondDespiteMultipleFrames()
        {
            var beeps = new CountdownBeeps();
            int count = 0;
            for (int frame = 0; frame <= 180; frame++)
                if (beeps.TryBeep(3d - frame / 60d)) count++;
            Assert.That(count, Is.EqualTo(3));
            Assert.That(beeps.TryBeep(0d), Is.False);
            Assert.That(beeps.TryBeep(-1d), Is.False);
        }

        [Test]
        public void Countdown_ClockCorrectionsAndSkippedFramesDoNotReplayOrBurst()
        {
            var beeps = new CountdownBeeps();
            Assert.That(beeps.TryBeep(5d), Is.True);
            Assert.That(beeps.TryBeep(4.8d), Is.False);
            Assert.That(beeps.TryBeep(2.7d), Is.True);
            Assert.That(beeps.TryBeep(3.2d), Is.False);
            Assert.That(beeps.TryBeep(2.2d), Is.False);
            Assert.That(beeps.TryBeep(2d), Is.True);
            Assert.That(beeps.TryBeep(double.NaN), Is.False);
            Assert.That(beeps.TryBeep(double.PositiveInfinity), Is.False);
            beeps.Reset();
            Assert.That(beeps.TryBeep(5d), Is.True);
        }

        [TestCase(ElementKind.Fire, SoundEvent.CastFire, SoundEvent.ExplosionBig)]
        [TestCase(ElementKind.Frost, SoundEvent.CastFrost, SoundEvent.IceShatter)]
        [TestCase(ElementKind.Lightning, SoundEvent.CastLightning, SoundEvent.ElectricZap)]
        [TestCase(ElementKind.Wind, SoundEvent.CastWind, SoundEvent.ImpactSmall)]
        [TestCase(ElementKind.Water, SoundEvent.CastWater, SoundEvent.ImpactSmall)]
        [TestCase(ElementKind.None, SoundEvent.CastGeneric, SoundEvent.ImpactSmall)]
        public void Elements_SelectCastAndImpact(ElementKind element, SoundEvent cast, SoundEvent impact)
        {
            Assert.That(SpellSounds.CastFor(element), Is.EqualTo(cast));
            Assert.That(SpellSounds.ImpactFor(element), Is.EqualTo(impact));
        }
    }
}
