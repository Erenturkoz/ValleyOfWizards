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
            bank.TryGet(SoundEvent.CastFire, out var fire);
            Assert.That(fire.layers.Length, Is.EqualTo(2));
            Assert.That(fire.layers[1].volumeDb, Is.EqualTo(-8f));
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
