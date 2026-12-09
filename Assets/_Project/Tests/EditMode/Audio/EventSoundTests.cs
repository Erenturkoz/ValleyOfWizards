using BuyucuArena.Audio;
using BuyucuArena.Combat;
using BuyucuArena.Elements;
using System.Collections.Generic;
using System.Reflection;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Audio
{
    public sealed class EventSoundTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void PeriodicDamage_DoesNotRequestHurtAudio()
        {
            var go = new GameObject("Periodic sound test");
            go.SetActive(false);
            try
            {
                var sounds = go.AddComponent<CombatSounds>();
                // No combat owner or SoundPlayer is needed: periodic damage exits before audio dispatch.
                var hit = HitInfo.Periodic(1, 2, StatusKind.None);
                Assert.DoesNotThrow(() => typeof(CombatSounds).GetMethod("OnHit", PrivateInstance)
                    .Invoke(sounds, new object[] { hit, DamageResult.Damaged }));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Landing_FirstGroundShortAirtimeAndTeleportStaySilent()
        {
            var go = new GameObject("Landing feedback test");
            go.SetActive(false);
            try
            {
                var motor = go.AddComponent<NetworkPlayerMotor>();
                bool Sample(bool grounded, float delta = 0.05f) => (bool)typeof(NetworkPlayerMotor)
                    .GetMethod("ShouldPlayLanding", PrivateInstance)
                    .Invoke(motor, new object[] { grounded, delta, go.transform.position });
                Assert.That(Sample(false, 1f), Is.False);
                Assert.That(Sample(true), Is.False, "First ground contact after spawn");
                Assert.That(Sample(false, 0.1f), Is.False);
                Assert.That(Sample(true), Is.False, "Brief ground jitter");
                Assert.That(Sample(false, 0.2f), Is.False);
                Assert.That(Sample(true), Is.True, "Genuine landing");
                Assert.That(Sample(true), Is.False, "Sustained ground contact");
                Sample(false, 0.5f);
                go.transform.position = Vector3.right * 20f;
                Assert.That(Sample(true), Is.False, "Teleport landing");
                Sample(false, 0.2f);
                Assert.That(Sample(true), Is.True, "Landing after teleport recovery");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SkillFeedback_RequiresPendingRequestAndPlayingPhase()
        {
            var go = new GameObject("Skill sound test");
            go.SetActive(false);
            var sounds = new List<SoundEvent>();
            void Heard(SoundEvent sound) => sounds.Add(sound);
            SkillTreeScreen.SoundFeedback += Heard;
            try
            {
                var screen = go.AddComponent<SkillTreeScreen>();
                void Pending(TreePreview preview) => typeof(SkillTreeScreen)
                    .GetField("_soundPreview", PrivateInstance).SetValue(screen, preview);
                void Sync(ulong taken, bool playing = true, ulong options = 0) => typeof(SkillTreeScreen)
                    .GetMethod("UpdateSoundState", PrivateInstance)
                    .Invoke(screen, new object[] { new SkillTreeState { Taken = taken, OptionBits = options }, playing });
                Sync(1);
                Sync(0);
                Assert.That(sounds, Is.Empty, "Unrequested server changes");
                Pending(new TreePreview(true, false, 0, 0, 0, 1));
                Sync(1);
                CollectionAssert.AreEqual(new[] { SoundEvent.SkillTake, SoundEvent.SkillLocked }, sounds);
                sounds.Clear();
                Pending(new TreePreview(true, true, 0, 0, 1, 0));
                Sync(0);
                CollectionAssert.AreEqual(new[] { SoundEvent.SkillRelease }, sounds);
                sounds.Clear();
                Sync(1);
                Pending(new TreePreview(true, true, 0, 0, 1, 1));
                Sync(0, false);
                Assert.That(sounds, Is.Empty, "Match reset even with a pending request");
                Pending(new TreePreview(true, false, 0, 0, 0, 1));
                Sync(2);
                Assert.That(sounds, Is.Empty, "Unrelated sync does not acknowledge request");
                Sync(1);
                Pending(new TreePreview(true, false, 0, 1, 0, 0));
                Sync(1, true, 1);
                CollectionAssert.AreEqual(new[] { SoundEvent.SkillTake }, sounds, "Option swap acknowledges take");
                sounds.Clear();
                Sync(1, true, 1);
                Assert.That(sounds, Is.Empty, "Duplicate state is silent");
            }
            finally
            {
                SkillTreeScreen.SoundFeedback -= Heard;
                Object.DestroyImmediate(go);
            }
        }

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
