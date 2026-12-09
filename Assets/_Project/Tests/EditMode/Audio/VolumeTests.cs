using BuyucuArena.Audio;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.Tests.Audio
{
    public sealed class VolumeTests
    {
        private readonly string[] _keys = { GameSettings.Keys.VolumeMaster, GameSettings.Keys.VolumeMusic, GameSettings.Keys.VolumeSfx };
        private readonly bool[] _existed = new bool[3];
        private readonly float[] _saved = new float[3];

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < 3; i++)
            {
                _existed[i] = PlayerPrefs.HasKey(_keys[i]);
                _saved[i] = PlayerPrefs.GetFloat(_keys[i]);
                PlayerPrefs.DeleteKey(_keys[i]);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < 3; i++)
                if (_existed[i]) PlayerPrefs.SetFloat(_keys[i], _saved[i]);
                else PlayerPrefs.DeleteKey(_keys[i]);
            PlayerPrefs.Save();
        }

        [TestCase(0f, -80f)]
        [TestCase(1f, 0f)]
        [TestCase(0.1f, -20f)]
        [TestCase(-1f, -80f)]
        [TestCase(2f, 0f)]
        public void LinearToDb(float linear, float db) =>
            Assert.That(VolumeMath.LinearToDb(linear), Is.EqualTo(db).Within(0.0001f));

        [Test]
        public void Volumes_DefaultPersistClampAndNotify()
        {
            Assert.That(GameSettings.GetVolume(VolumeChannel.Master), Is.EqualTo(0.8f));
            Assert.That(GameSettings.GetVolume(VolumeChannel.Music), Is.EqualTo(0.6f));
            Assert.That(GameSettings.GetVolume(VolumeChannel.Sfx), Is.EqualTo(0.8f));
            int changes = 0;
            void Changed() => changes++;
            GameSettings.Changed += Changed;
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    var channel = (VolumeChannel)i;
                    GameSettings.SetVolume(channel, 0.25f);
                    GameSettings.SetVolume(channel, 0.25f);
                    GameSettings.Save();
                    Assert.That(PlayerPrefs.GetFloat(_keys[i]), Is.EqualTo(0.25f));
                    Assert.That(GameSettings.GetVolume(channel), Is.EqualTo(0.25f));
                }
                Assert.That(changes, Is.EqualTo(3));
                GameSettings.SetVolume(VolumeChannel.Master, -1f);
                GameSettings.SetVolume(VolumeChannel.Music, 2f);
                GameSettings.SetVolume(VolumeChannel.Sfx, float.NaN);
                Assert.That(GameSettings.GetVolume(VolumeChannel.Master), Is.Zero);
                Assert.That(GameSettings.GetVolume(VolumeChannel.Music), Is.EqualTo(1f));
                Assert.That(GameSettings.GetVolume(VolumeChannel.Sfx), Is.EqualTo(0.8f));
                PlayerPrefs.SetFloat(_keys[0], float.PositiveInfinity);
                Assert.That(GameSettings.GetVolume(VolumeChannel.Master), Is.EqualTo(0.8f));
            }
            finally { GameSettings.Changed -= Changed; }
        }
    }
}
