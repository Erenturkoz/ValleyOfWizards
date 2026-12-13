namespace BuyucuArena.Progression
{
    /// <summary>Taken bits 0..47; option bits 0..2 select the second Q/E/F candidate.</summary>
    public struct SkillTreeState
    {
        public ulong Taken;
        public ulong OptionBits;
    }
}
