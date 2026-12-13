using System;

namespace BuyucuArena.Audio
{
    public enum VolumeChannel { Master, Music, Sfx }

    public static class VolumeMath
    {
        public static float LinearToDb(float value)
        {
            if (float.IsNaN(value) || value <= 0f) return -80f;
            if (value >= 1f) return 0f;
            return Math.Max(-80f, 20f * (float)Math.Log10(value));
        }
    }
}
