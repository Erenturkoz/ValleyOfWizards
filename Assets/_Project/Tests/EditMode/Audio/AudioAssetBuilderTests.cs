using System;
using System.Linq;
using BuyucuArena.Audio;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace BuyucuArena.Tests.Audio
{
    public sealed class AudioAssetBuilderTests
    {
        [Test]
        public void Build_AllEventsHaveClipsAndMixerRoutingSurvivesRebuild()
        {
            AudioAssetBuilder.Build();
            string mixerGuid = AssetDatabase.AssetPathToGUID(AudioAssetBuilder.MixerPath);
            AudioAssetBuilder.Build();
            Assert.That(AssetDatabase.AssetPathToGUID(AudioAssetBuilder.MixerPath), Is.EqualTo(mixerGuid));
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioAssetBuilder.BankPath);
            Assert.That(bank.entries.Length, Is.EqualTo(Enum.GetValues(typeof(SoundEvent)).Length));
            foreach (SoundEvent e in Enum.GetValues(typeof(SoundEvent)))
            {
                Assert.That(bank.TryGet(e, out var entry), Is.True, e.ToString());
                Assert.That(entry.layers, Is.Not.Empty, e.ToString());
                foreach (var layer in entry.layers)
                    Assert.That(layer.clips.All(c => c != null), Is.True, e.ToString());
            }
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioAssetBuilder.MixerPath);
            foreach (string group in new[] { "Master", "Music", "SFX", "UI" })
                Assert.That(mixer.FindMatchingGroups(group).Count(g => g.name == group), Is.EqualTo(1));
            foreach (string parameter in new[] { "MasterVolume", "MusicVolume", "SfxVolume" })
                Assert.That(mixer.GetFloat(parameter, out _), Is.True, parameter);
            bank.TryGet(SoundEvent.PlayerDeath, out var death);
            Assert.That(death.layers[2].delay, Is.EqualTo(0.15f));
            bank.TryGet(SoundEvent.LevelUp, out var localLevel);
            bank.TryGet(SoundEvent.LevelUpRemote, out var remoteLevel);
            Assert.That(localLevel.ui, Is.True);
            Assert.That(localLevel.spatialBlend, Is.Zero);
            Assert.That(remoteLevel.ui, Is.False);
            Assert.That(remoteLevel.spatialBlend, Is.EqualTo(1f));
            Assert.That(remoteLevel.volumeDb, Is.LessThan(localLevel.volumeDb));
            Assert.That(remoteLevel.layers.Length, Is.EqualTo(localLevel.layers.Length));
            for (int i = 0; i < localLevel.layers.Length; i++)
                CollectionAssert.AreEqual(localLevel.layers[i].clips, remoteLevel.layers[i].clips);
        }

        [Test]
        public void SpellLookup_EveryDefinitionHasCastAndImpactOrElementFallback()
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            try
            {
                bank.spells = AudioAssetBuilder.BuildSpellEntries();
                Assert.That(bank.spells.Length, Is.GreaterThanOrEqualTo(16));
                Assert.That(bank.spells.Select(s => s.spellId).Distinct().Count(), Is.EqualTo(bank.spells.Length));
                foreach (byte id in Enumerable.Range(1, 16).Select(i => (byte)i))
                {
                    Assert.That(bank.TryGetSpell(id, out var sound), Is.True, $"Spell {id}");
                    foreach (var cue in new[] { sound.cast, sound.impact })
                    {
                        Assert.That(cue.layers, Is.Not.Empty, $"Spell {id}");
                        foreach (var layer in cue.layers)
                        {
                            Assert.That(layer.clips, Is.Not.Empty);
                            Assert.That(layer.clips.All(c => c != null), Is.True);
                            Assert.That(layer.clips.All(c => AssetDatabase.GetAssetPath(c).Contains("/MagicSpellSFX/")), Is.True);
                        }
                    }
                    Assert.That(sound.cast.pitchRange, Is.EqualTo(new Vector2(0.95f, 1.05f)));
                }
                foreach (var guid in AssetDatabase.FindAssets("t:SpellDefinition", new[] { "Assets/_Project" }))
                {
                    var spell = AssetDatabase.LoadAssetAtPath<BuyucuArena.Spells.SpellDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                    Assert.That(bank.TryGetSpell(spell, out _), Is.True, spell.name);
                }
                Assert.That(bank.TryGetSpell(0, out _), Is.False);
                Assert.That(bank.spells.Count(s => s.loop != null), Is.GreaterThanOrEqualTo(5));
                foreach (var sound in bank.spells.Where(s => s.loop != null))
                    foreach (var clip in sound.loop.layers.SelectMany(layer => layer.clips))
                    {
                        var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                        Assert.That(importer.forceToMono, Is.True, clip.name);
                        Assert.That(importer.defaultSampleSettings.loadType,
                            Is.EqualTo(AudioImportPostprocessor.LoadTypeFor(clip.length, true)), clip.name);
                    }
                bank.TryGetSpell(8, out var meteor);
                Assert.That(meteor.cast.layers.Length, Is.EqualTo(2));
                Assert.That(meteor.cast.layers[1].volumeDb, Is.Zero);
                foreach (byte id in new byte[] { 9, 13 })
                {
                    bank.TryGetSpell(id, out var swell);
                    Assert.That(swell.impactAtCastMs, Is.Zero);
                }
                foreach (byte id in new byte[] { 11, 14 })
                {
                    bank.TryGetSpell(id, out var volley);
                    Assert.That(volley.throttleImpacts, Is.True);
                    Assert.That(volley.impact.maxVoices, Is.EqualTo(2));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(bank); }
        }

        [TestCase(3f, false, AudioClipLoadType.DecompressOnLoad)]
        [TestCase(3.01f, false, AudioClipLoadType.CompressedInMemory)]
        [TestCase(6f, false, AudioClipLoadType.CompressedInMemory)]
        [TestCase(6.01f, false, AudioClipLoadType.Streaming)]
        [TestCase(1f, true, AudioClipLoadType.CompressedInMemory)]
        public void ImportRules_RespectDurationAndLoops(float seconds, bool loop, AudioClipLoadType expected) =>
            Assert.That(AudioImportPostprocessor.LoadTypeFor(seconds, loop), Is.EqualTo(expected));
        [TestCase("Assets/_Project/Audio/Generated/fire_cast.wav", AudioClipLoadType.DecompressOnLoad, true)]
        [TestCase("Assets/ThirdParty/Audio/Music/The_Old_Tower_Inn.mp3", AudioClipLoadType.Streaming, false)]
        public void Build_UsesAppropriateImportSettings(string path, AudioClipLoadType load, bool mono)
        {
            AudioAssetBuilder.Build();
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(load));
            Assert.That(importer.forceToMono, Is.EqualTo(mono));
        }
    }
}
