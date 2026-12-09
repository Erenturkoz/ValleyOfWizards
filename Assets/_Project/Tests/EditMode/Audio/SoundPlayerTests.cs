using BuyucuArena.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BuyucuArena.Tests.Audio
{
    public sealed class SoundPlayerTests
    {
        private GameObject _go;
        private SoundPlayer _player;
        private SoundBank _bank;
        private AudioClip _clip;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Sound test");
            _player = _go.AddComponent<SoundPlayer>();
            _bank = ScriptableObject.CreateInstance<SoundBank>();
            _clip = AudioClip.Create("Test", 441000, 1, 44100, false);
            _bank.entries = new[]
            {
                new SoundEntry { soundEvent = SoundEvent.CastFire, layers = new[]
                {
                    new SoundLayer { clips = new[] { _clip } },
                    new SoundLayer { clips = new[] { _clip }, volumeDb = -8f, delay = 0.15f }
                } }
            };
            _player.bank = _bank;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_bank);
            Object.DestroyImmediate(_clip);
        }

        [Test]
        public void MaxVoices_DropsExtraRequests()
        {
            for (int i = 0; i < 3; i++) Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.False);
            Assert.That(_player.ActiveVoices(SoundEvent.CastFire), Is.EqualTo(3));
            Assert.That(_go.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(24));
        }

        [Test]
        public void PoolFull_DropsWholeLayeredRequest()
        {
            _bank.entries[0].maxVoices = 100;
            for (int i = 0; i < 10; i++) Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.False);
            Assert.That(_player.ActiveVoices(SoundEvent.CastFire), Is.EqualTo(10));
        }

        [TestCase(SoundEvent.Victory, false)]
        [TestCase(SoundEvent.MatchStart, false)]
        [TestCase(SoundEvent.CountdownBeep, false)]
        [TestCase(SoundEvent.SkillTake, false)]
        [TestCase(SoundEvent.SkillRelease, false)]
        [TestCase(SoundEvent.SkillLocked, false)]
        [TestCase(SoundEvent.UiClick, true)]
        public void CombatSaturated_PriorityCueStillPlays(SoundEvent cue, bool ui)
        {
            _bank.entries[0].maxVoices = 100;
            _bank.entries = new[] { _bank.entries[0], new SoundEntry
            {
                soundEvent = cue, ui = ui,
                layers = new[]
                {
                    new SoundLayer { clips = new[] { _clip } },
                    new SoundLayer { clips = new[] { _clip } },
                    new SoundLayer { clips = new[] { _clip } },
                    new SoundLayer { clips = new[] { _clip } }
                }
            } };
            for (int i = 0; i < 10; i++) Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.False);
            Assert.That(_player.TryPlay(cue), Is.True);
            Assert.That(_player.ActiveVoices(cue), Is.EqualTo(1));
            Assert.That(_player.ActiveVoices(SoundEvent.CastFire), Is.EqualTo(10));
            Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.False);
            foreach (var source in _go.GetComponentsInChildren<AudioSource>())
                Assert.That(source.dopplerLevel, Is.Zero);
        }

        [Test]
        public void MissingClip_WarnsOnceAndStartsNoPartialEvent()
        {
            _bank.entries[0].layers[1].clips[0] = null;
            LogAssert.Expect(LogType.Warning, "[SoundPlayer] Missing clip or entry for CastFire.");
            Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.False);
            Assert.That(_player.TryPlay(SoundEvent.CastFire), Is.False);
            Assert.That(_player.ActiveVoices(SoundEvent.CastFire), Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MissingEntry_WarnsOnceAndDoesNotThrow()
        {
            LogAssert.Expect(LogType.Warning, "[SoundPlayer] Missing clip or entry for Steam.");
            Assert.That(_player.TryPlay(SoundEvent.Steam), Is.False);
            Assert.That(_player.TryPlay(SoundEvent.Steam), Is.False);
        }

        [Test]
        public void Layers_SharePitchAndUseIndividualGainAndLocalSpatialBlend()
        {
            Assert.That(_player.TryPlay(SoundEvent.CastFire, new Vector3(3, 4, 5), true), Is.True);
            var sources = _go.GetComponentsInChildren<AudioSource>();
            Assert.That(sources[0].pitch, Is.InRange(0.94f, 1.06f));
            Assert.That(sources[1].pitch, Is.EqualTo(sources[0].pitch));
            Assert.That(sources[1].volume / sources[0].volume, Is.EqualTo(Mathf.Pow(10, -8f / 20f)).Within(0.0001));
            Assert.That(sources[0].spatialBlend, Is.LessThanOrEqualTo(0.3f));
            Assert.That(sources[0].transform.position, Is.EqualTo(new Vector3(3, 4, 5)));
        }

        [Test]
        public void RemoteSpatialBlend_IsFully3D()
        {
            _player.TryPlay(SoundEvent.CastFire, Vector3.one);
            Assert.That(_go.GetComponentsInChildren<AudioSource>()[0].spatialBlend, Is.EqualTo(1f));
        }

        [Test]
        public void Pitch_RemainsInConfiguredRange()
        {
            var entry = _bank.entries[0];
            for (int i = 0; i < 256; i++) Assert.That(entry.PickPitch(), Is.InRange(0.94f, 1.06f));
        }
    }
}
