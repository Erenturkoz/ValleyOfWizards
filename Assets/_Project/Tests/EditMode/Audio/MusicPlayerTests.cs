using System.Reflection;
using BuyucuArena.Audio;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Audio
{
    public sealed class MusicPlayerTests
    {
        [Test]
        public void CrossfadeAndStop_UseTwoSourcesAndPreserveLoopPitch()
        {
            var go = new GameObject("Music test");
            var menu = AudioClip.Create("Menu", 441000, 1, 44100, false);
            var next = AudioClip.Create("Next", 441000, 1, 44100, false);
            try
            {
                var music = go.AddComponent<MusicPlayer>();
                music.menuTrack = menu;
                music.PlayMenu();
                var sources = go.GetComponentsInChildren<AudioSource>();
                Assert.That(sources.Length, Is.EqualTo(2));
                Tick(music, 0.5f);
                Assert.That(sources[0].volume, Is.EqualTo(0.5f).Within(0.001f));
                Tick(music, 0.5f);
                music.Play(next, 1f);
                Tick(music, 0.5f);
                Assert.That(sources[0].volume, Is.EqualTo(0.5f).Within(0.001f));
                Assert.That(sources[1].volume, Is.EqualTo(0.5f).Within(0.001f));
                Tick(music, 0.5f);
                Assert.That(sources[0].volume, Is.Zero);
                Assert.That(sources[1].volume, Is.EqualTo(1f));
                foreach (var source in sources)
                {
                    Assert.That(source.loop, Is.True);
                    Assert.That(source.pitch, Is.EqualTo(1f));
                    Assert.That(source.spatialBlend, Is.Zero);
                    Assert.That(source.dopplerLevel, Is.Zero);
                }
                music.Stop(1f);
                Tick(music, 0.5f);
                Assert.That(sources[1].volume, Is.EqualTo(0.5f).Within(0.001f));
                music.Stop(0f);
                Assert.That(sources[0].volume, Is.Zero);
                Assert.That(sources[1].volume, Is.Zero);
                Assert.That(sources[1].isPlaying, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(menu);
                Object.DestroyImmediate(next);
            }
        }

        private static void Tick(MusicPlayer music, float seconds) =>
            typeof(MusicPlayer).GetMethod("TickFade", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(music, new object[] { seconds });
    }
}
