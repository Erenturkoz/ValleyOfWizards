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
                new SoundEntry { soundEvent = SoundEvent.PlayerHurt, layers = new[]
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
            for (int i = 0; i < 3; i++) Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False);
            Assert.That(_player.ActiveVoices(SoundEvent.PlayerHurt), Is.EqualTo(3));
            Assert.That(_go.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(24));
        }

        [Test]
        public void PoolFull_DropsWholeLayeredRequest()
        {
            _bank.entries[0].maxVoices = 100;
            for (int i = 0; i < 10; i++) Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False);
            Assert.That(_player.ActiveVoices(SoundEvent.PlayerHurt), Is.EqualTo(10));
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
            for (int i = 0; i < 10; i++) Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False);
            Assert.That(_player.TryPlay(cue), Is.True);
            Assert.That(_player.ActiveVoices(cue), Is.EqualTo(1));
            Assert.That(_player.ActiveVoices(SoundEvent.PlayerHurt), Is.EqualTo(10));
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False);
            foreach (var source in _go.GetComponentsInChildren<AudioSource>())
                Assert.That(source.dopplerLevel, Is.Zero);
        }

        [Test]
        public void MissingClip_WarnsOnceAndStartsNoPartialEvent()
        {
            _bank.entries[0].layers[1].clips[0] = null;
            LogAssert.Expect(LogType.Warning, "[SoundPlayer] Missing clip or entry for PlayerHurt.");
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False);
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False);
            Assert.That(_player.ActiveVoices(SoundEvent.PlayerHurt), Is.Zero);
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
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt, new Vector3(3, 4, 5), true), Is.True);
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
            _player.TryPlay(SoundEvent.PlayerHurt, Vector3.one);
            Assert.That(_go.GetComponentsInChildren<AudioSource>()[0].spatialBlend, Is.EqualTo(1f));
        }

        [TestCase(SoundTier.Small, 1.2f)]
        [TestCase(SoundTier.Medium, 2.5f)]
        [TestCase(SoundTier.Ultimate, 5f)]
        public void LongTail_IsCappedInWallTimeAfterPitch(SoundTier tier, float expected)
        {
            Assert.That(SoundTiming.Duration(20f, 0.95f, tier), Is.EqualTo(expected));
            Assert.That(SoundTiming.Duration(0.5f, 0.5f, tier), Is.EqualTo(1f));
            Assert.That(SoundTiming.TailGain(0.15f), Is.EqualTo(1f));
            Assert.That(SoundTiming.TailGain(0.075f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(SoundTiming.TailGain(0f), Is.Zero);
        }

        [Test]
        public void Loops_FourAcrossDifferentSpellsAndCountAgainstSharedPool()
        {
            var loop = new SoundEntry { maxVoices = 10, layers = new[] { new SoundLayer { clips = new[] { _clip } } } };
            var other = new SoundEntry { maxVoices = 10, layers = loop.layers };
            for (int i = 0; i < 4; i++) Assert.That(_player.TryPlayEntry(loop, Vector3.zero, loop: true), Is.Not.Zero);
            Assert.That(_player.ActiveLoops, Is.EqualTo(4));
            Assert.That(_player.TryPlayEntry(other, Vector3.one, loop: true), Is.Zero);
            _bank.entries[0].maxVoices = 100;
            for (int i = 0; i < 8; i++) Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.True);
            Assert.That(_player.TryPlay(SoundEvent.PlayerHurt), Is.False, "Four loops consume four of twenty combat sources");
            // EditMode does not guarantee OnDisable when enabled changes.
            _player.StopAll();
            Assert.That(_player.ActiveLoops, Is.Zero, "Scene/disable cleanup releases all loops");
            Assert.That(_player.ActiveVoices(loop), Is.Zero);
            Assert.That(_player.ActiveVoices(SoundEvent.PlayerHurt), Is.Zero);
            foreach (var source in _go.GetComponentsInChildren<AudioSource>())
            {
                Assert.That(source.clip, Is.Null);
                Assert.That(source.loop, Is.False);
                Assert.That(source.isPlaying, Is.False);
            }
            _player.StopAll(); // Disable followed by destruction must be safe.
            Assert.That(_player.TryPlayEntry(other, loop: true), Is.Not.Zero, "Released pool can be reused");
        }

        [TestCase("OnDisable")]
        [TestCase("OnDestroy")]
        public void LifecycleCleanup_ReleasesLoops(string callback)
        {
            var entry = _bank.entries[0];
            Assert.That(_player.TryPlayEntry(entry, loop: true), Is.Not.Zero);
            typeof(SoundPlayer).GetMethod(callback,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_player, null);
            Assert.That(_player.ActiveLoops, Is.Zero);
            Assert.That(_player.ActiveVoices(entry), Is.Zero);
        }

        [Test]
        public void MultiProjectileImpacts_CapAtTwoWithoutLimitingOtherSpells()
        {
            var impact = new SoundEntry { maxVoices = 2, layers = new[] { new SoundLayer { clips = new[] { _clip } } } };
            Assert.That(_player.TryPlayEntry(impact), Is.Not.Zero);
            Assert.That(_player.TryPlayEntry(impact), Is.Not.Zero);
            Assert.That(_player.TryPlayEntry(impact), Is.Zero);
            Assert.That(_player.TryPlayEntry(new SoundEntry { layers = impact.layers }), Is.Not.Zero);
        }

        [Test]
        public void LayerOffsets_UseMillisecondsAndTierCaps()
        {
            var entry = _bank.entries[0];
            entry.tier = SoundTier.Small;
            entry.layers[1].delay = 0f;
            entry.layers[1].startDelayMs = 100f;
            _player.TryPlay(SoundEvent.PlayerHurt);
            var slots = (System.Array)typeof(SoundPlayer).GetField("_slots", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_player);
            double Field(int index, string name) => (double)slots.GetValue(index).GetType().GetField(name).GetValue(slots.GetValue(index));
            Assert.That(Field(1, "Begin") - Field(0, "Begin"), Is.EqualTo(0.1d).Within(0.0001d));
            Assert.That(Field(0, "Until") - Field(0, "Begin"), Is.EqualTo(1.2d).Within(0.0001d));
        }
        [Test]
        public void Pitch_RemainsInConfiguredRange()
        {
            var entry = _bank.entries[0];
            for (int i = 0; i < 256; i++) Assert.That(entry.PickPitch(), Is.InRange(0.94f, 1.06f));
        }
    }
}
