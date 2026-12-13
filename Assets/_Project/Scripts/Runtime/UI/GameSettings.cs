using System;
using BuyucuArena.Audio;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Local player preferences stored in PlayerPrefs. Values are clamped when read and when written,
    /// so a hand-edited or corrupt pref never reaches gameplay code.
    /// </summary>
    public static class GameSettings
    {
        public const float MinSensitivity = 0.25f;
        public const float MaxSensitivity = 3f;
        public const float DefaultSensitivity = 1f;
        public const string DefaultPlayerName = "Oyuncu";
        public const int MaxPlayerNameLength = 16;

        /// <summary>PlayerPrefs keys (public so tests can back them up and restore them).</summary>
        public static class Keys
        {
            public const string MouseSensitivity = "BuyucuArena.MouseSensitivity";
            public const string InvertY = "BuyucuArena.InvertY";
            public const string Fullscreen = "BuyucuArena.Fullscreen";
            public const string PlayerName = "BuyucuArena.PlayerName";
            public const string VolumeMaster = "BuyucuArena.Volume.Master";
            public const string VolumeMusic = "BuyucuArena.Volume.Music";
            public const string VolumeSfx = "BuyucuArena.Volume.Sfx";
            public const string HudScale = "BuyucuArena.HudScale";
        }

        /// <summary>Raised after any setting actually changes value.</summary>
        public static event Action Changed;

        public static float GetVolume(VolumeChannel channel)
        {
            float fallback = channel == VolumeChannel.Music ? 0.6f : 0.8f;
            return ClampVolume(PlayerPrefs.GetFloat(VolumeKey(channel), fallback), fallback);
        }

        public static void SetVolume(VolumeChannel channel, float value)
        {
            string key = VolumeKey(channel);
            float clamped = ClampVolume(value, channel == VolumeChannel.Music ? 0.6f : 0.8f);
            if (PlayerPrefs.HasKey(key) && Mathf.Approximately(GetVolume(channel), clamped)) return;
            PlayerPrefs.SetFloat(key, clamped);
            Changed?.Invoke();
        }

        private static float ClampVolume(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);

        private static string VolumeKey(VolumeChannel channel) => channel switch
        {
            VolumeChannel.Master => Keys.VolumeMaster,
            VolumeChannel.Music => Keys.VolumeMusic,
            VolumeChannel.Sfx => Keys.VolumeSfx,
            _ => throw new ArgumentOutOfRangeException(nameof(channel))
        };

        public static float MouseSensitivity
        {
            get => ClampSensitivity(PlayerPrefs.GetFloat(Keys.MouseSensitivity, DefaultSensitivity));
            set
            {
                float clamped = ClampSensitivity(value);
                if (PlayerPrefs.HasKey(Keys.MouseSensitivity) && Mathf.Approximately(MouseSensitivity, clamped)) return;
                PlayerPrefs.SetFloat(Keys.MouseSensitivity, clamped);
                Changed?.Invoke();
            }
        }

        /// <summary>HUD size, 0.6..1.2 in steps of 0.05 (default 1); clamped and snapped when read and written.</summary>
        public static float HudScale
        {
            get => HudScaleRules.Normalize(PlayerPrefs.GetFloat(Keys.HudScale, HudScaleRules.Default));
            set
            {
                float clamped = HudScaleRules.Normalize(value);
                if (PlayerPrefs.HasKey(Keys.HudScale) && Mathf.Approximately(HudScale, clamped)) return;
                PlayerPrefs.SetFloat(Keys.HudScale, clamped);
                Changed?.Invoke();
            }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(Keys.InvertY, 0) != 0;
            set => SetBool(Keys.InvertY, value, InvertY);
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(Keys.Fullscreen, 1) != 0;
            set => SetBool(Keys.Fullscreen, value, Fullscreen);
        }

        /// <summary>Trimmed, at most 16 characters; empty falls back to "Oyuncu".</summary>
        public static string PlayerName
        {
            get => SanitizeName(PlayerPrefs.GetString(Keys.PlayerName, DefaultPlayerName));
            set
            {
                string clean = SanitizeName(value);
                if (PlayerPrefs.HasKey(Keys.PlayerName) && PlayerName == clean) return;
                PlayerPrefs.SetString(Keys.PlayerName, clean);
                Changed?.Invoke();
            }
        }

        /// <summary>Writes pending prefs to disk. Called when the settings panel closes.</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>Applies the fullscreen/windowed choice to the game window (no-op in the editor).</summary>
        public static void ApplyDisplay()
        {
            if (Application.isEditor) return;
            bool want = Fullscreen;
            var display = Screen.currentResolution;
            if (want)
            {
                if (Screen.fullScreenMode == FullScreenMode.FullScreenWindow) return;
                Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                if (Screen.fullScreenMode == FullScreenMode.Windowed) return;
                // A window as large as the desktop looks like a broken fullscreen; use 75% of it.
                int width = Mathf.Max(960, Mathf.RoundToInt(display.width * 0.75f));
                int height = Mathf.Max(540, Mathf.RoundToInt(display.height * 0.75f));
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStartup() => ApplyDisplay();

        public static float ClampSensitivity(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return DefaultSensitivity;
            return Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
        }

        public static string SanitizeName(string value)
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0) return DefaultPlayerName;
            if (trimmed.Length > MaxPlayerNameLength) trimmed = trimmed.Substring(0, MaxPlayerNameLength).TrimEnd();
            return trimmed;
        }

        private static void SetBool(string key, bool value, bool current)
        {
            if (PlayerPrefs.HasKey(key) && current == value) return;
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            Changed?.Invoke();
        }
    }
}
