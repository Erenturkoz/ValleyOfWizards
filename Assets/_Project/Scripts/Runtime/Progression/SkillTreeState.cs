namespace BuyucuArena.Progression
{
    /// <summary>One taken bit and one option bit per node. A clear option bit means option zero.</summary>
    public struct SkillTreeState
    {
        public ulong Taken;
        public ulong OptionBits;
    }
}
