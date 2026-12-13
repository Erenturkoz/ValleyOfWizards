using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public class GameSettingsTests
    {
        private struct Saved
        {
            public bool Has;
            public float Float;
            public int Int;
            public string Text;
        }

        private Saved _sensitivity, _invertY, _fullscreen, _name, _hudScale;

        [SetUp]
        public void SetUp()
        {
            _hudScale = Backup(GameSettings.Keys.HudScale);
            _sensitivity = Backup(GameSettings.Keys.MouseSensitivity);
            _invertY = Backup(GameSettings.Keys.InvertY);
            _fullscreen = Backup(GameSettings.Keys.Fullscreen);
            _name = Backup(GameSettings.Keys.PlayerName);
        }

        [TearDown]
        public void TearDown()
        {
            RestoreFloat(GameSettings.Keys.HudScale, _hudScale);
            RestoreFloat(GameSettings.Keys.MouseSensitivity, _sensitivity);
            RestoreInt(GameSettings.Keys.InvertY, _invertY);
            RestoreInt(GameSettings.Keys.Fullscreen, _fullscreen);
            RestoreString(GameSettings.Keys.PlayerName, _name);
            PlayerPrefs.Save();
        }

        [Test]
        public void Sensitivity_ClampedAndPersisted()
        {
            GameSettings.MouseSensitivity = 10f;
            Assert.That(GameSettings.MouseSensitivity, Is.EqualTo(3f));
            Assert.That(PlayerPrefs.GetFloat(GameSettings.Keys.MouseSensitivity), Is.EqualTo(3f));

            GameSettings.MouseSensitivity = 0f;
            Assert.That(GameSettings.MouseSensitivity, Is.EqualTo(0.25f));

            GameSettings.MouseSensitivity = 1.5f;
            Assert.That(GameSettings.MouseSensitivity, Is.EqualTo(1.5f));
            Assert.That(GameSettings.MouseSensitivity, Is.EqualTo(1.5f), "reading again returns the same value");

            PlayerPrefs.SetFloat(GameSettings.Keys.MouseSensitivity, 99f);
            Assert.That(GameSettings.MouseSensitivity, Is.EqualTo(3f), "clamped on read");

            PlayerPrefs.DeleteKey(GameSettings.Keys.MouseSensitivity);
            Assert.That(GameSettings.MouseSensitivity, Is.EqualTo(1f), "default");
        }

        [Test]
        public void HudScale_DefaultsClampsSnapsAndNotifies()
        {
            PlayerPrefs.DeleteKey(GameSettings.Keys.HudScale);
            Assert.That(GameSettings.HudScale, Is.EqualTo(1f), "default");

            GameSettings.HudScale = 0.85f;
            Assert.That(GameSettings.HudScale, Is.EqualTo(0.85f).Within(1e-5f));
            GameSettings.HudScale = 9f;
            Assert.That(GameSettings.HudScale, Is.EqualTo(1.2f).Within(1e-5f));
            GameSettings.HudScale = 0.1f;
            Assert.That(GameSettings.HudScale, Is.EqualTo(0.6f).Within(1e-5f));

            PlayerPrefs.SetFloat(GameSettings.Keys.HudScale, 77f);
            Assert.That(GameSettings.HudScale, Is.EqualTo(1.2f).Within(1e-5f), "clamped on read");
            PlayerPrefs.SetFloat(GameSettings.Keys.HudScale, float.NaN);
            Assert.That(GameSettings.HudScale, Is.EqualTo(1f), "corrupt value falls back");

            GameSettings.HudScale = 1f;
            int count = 0;
            void OnChanged() => count++;
            GameSettings.Changed += OnChanged;
            try
            {
                GameSettings.HudScale = 1f;
                Assert.That(count, Is.EqualTo(0));
                GameSettings.HudScale = 0.7f;
                Assert.That(count, Is.EqualTo(1));
            }
            finally
            {
                GameSettings.Changed -= OnChanged;
            }
        }

        [Test]
        public void PlayerName_DefaultsToOyuncu()
        {
            PlayerPrefs.DeleteKey(GameSettings.Keys.PlayerName);
            Assert.That(GameSettings.PlayerName, Is.EqualTo("Oyuncu"));

            GameSettings.PlayerName = "   ";
            Assert.That(GameSettings.PlayerName, Is.EqualTo("Oyuncu"));

            GameSettings.PlayerName = "  Işıl Çağrı  ";
            Assert.That(GameSettings.PlayerName, Is.EqualTo("Işıl Çağrı"));

            GameSettings.PlayerName = "abcdefghijklmnopqrstuvwxyz";
            Assert.That(GameSettings.PlayerName, Is.EqualTo("abcdefghijklmnop"));
        }

        [Test]
        public void Toggles_DefaultsAndPersist()
        {
            PlayerPrefs.DeleteKey(GameSettings.Keys.InvertY);
            PlayerPrefs.DeleteKey(GameSettings.Keys.Fullscreen);
            Assert.That(GameSettings.InvertY, Is.False);
            Assert.That(GameSettings.Fullscreen, Is.True);

            GameSettings.InvertY = true;
            GameSettings.Fullscreen = false;
            Assert.That(GameSettings.InvertY, Is.True);
            Assert.That(GameSettings.Fullscreen, Is.False);
        }

        [Test]
        public void Changed_RaisedOnlyOnRealChange()
        {
            GameSettings.MouseSensitivity = 1f;
            int count = 0;
            void OnChanged() => count++;
            GameSettings.Changed += OnChanged;
            try
            {
                GameSettings.MouseSensitivity = 1f;
                Assert.That(count, Is.EqualTo(0));
                GameSettings.MouseSensitivity = 2f;
                Assert.That(count, Is.EqualTo(1));
            }
            finally
            {
                GameSettings.Changed -= OnChanged;
            }
        }

        [Test]
        public void ClassPalette_KnownAndUnknownKits()
        {
            Assert.That(ClassPalette.NameOf(0), Is.EqualTo("Ateş"));
            Assert.That(ClassPalette.NameOf(1), Is.EqualTo("Buz"));
            Assert.That(ClassPalette.NameOf(2), Is.EqualTo("Fırtına"));
            Assert.That(ClassPalette.NameOf(7), Is.EqualTo("?"));

            Assert.That(ClassPalette.UssClassOf(0), Is.EqualTo("class-fire"));
            Assert.That(ClassPalette.UssClassOf(1), Is.EqualTo("class-frost"));
            Assert.That(ClassPalette.UssClassOf(2), Is.EqualTo("class-storm"));

            Assert.That(ColorUtility.ToHtmlStringRGB(ClassPalette.ColorOf(0)), Is.EqualTo("FF782E"));
            Assert.That(ColorUtility.ToHtmlStringRGB(ClassPalette.ColorOf(1)), Is.EqualTo("91CDFF"));
            Assert.That(ColorUtility.ToHtmlStringRGB(ClassPalette.ColorOf(2)), Is.EqualTo("A678F2"));
            Assert.That(ClassPalette.ColorOf(7), Is.Not.EqualTo(ClassPalette.ColorOf(0)));
            Assert.That(ClassPalette.ColorOf(7).r, Is.EqualTo(ClassPalette.ColorOf(7).b).Within(0.1f), "unknown is grey");
        }

        private static Saved Backup(string key)
        {
            if (!PlayerPrefs.HasKey(key)) return new Saved();
            return new Saved
            {
                Has = true,
                Float = PlayerPrefs.GetFloat(key),
                Int = PlayerPrefs.GetInt(key),
                Text = PlayerPrefs.GetString(key)
            };
        }

        private static void RestoreFloat(string key, Saved saved)
        {
            if (saved.Has) PlayerPrefs.SetFloat(key, saved.Float);
            else PlayerPrefs.DeleteKey(key);
        }

        private static void RestoreInt(string key, Saved saved)
        {
            if (saved.Has) PlayerPrefs.SetInt(key, saved.Int);
            else PlayerPrefs.DeleteKey(key);
        }

        private static void RestoreString(string key, Saved saved)
        {
            if (saved.Has) PlayerPrefs.SetString(key, saved.Text);
            else PlayerPrefs.DeleteKey(key);
        }
    }
}
