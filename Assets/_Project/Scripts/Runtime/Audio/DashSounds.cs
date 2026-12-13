namespace BuyucuArena.Audio
{
    /// <summary>Which sound a class dash makes. Kits as in ClassPalette: 0 Ateş, 1 Buz, 2 Fırtına, 3 Su, 4 Toprak.</summary>
    public static class DashSounds
    {
        public const SoundEvent Slam = SoundEvent.DashSlam;

        /// <summary>An unknown kit falls back to the generic dodge whoosh.</summary>
        public static SoundEvent StartOf(byte kit)
        {
            switch (kit)
            {
                case 0: return SoundEvent.DashFire;
                case 1: return SoundEvent.DashFrost;
                case 2: return SoundEvent.DashStorm;
                case 3: return SoundEvent.DashWater;
                case 4: return SoundEvent.DashEarth;
                default: return SoundEvent.Dodge;
            }
        }
    }
}
