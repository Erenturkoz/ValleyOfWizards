using BuyucuArena.Pickups;

namespace BuyucuArena.Audio
{
    public static class PickupSounds
    {
        public const SoundEvent CrateBreak = SoundEvent.CrateBreak;
        public static SoundEvent ForPotion(PotionKind kind) =>
            kind == PotionKind.Health ? SoundEvent.HealthPotion : SoundEvent.EnergyPotion;
    }
}
