namespace BuyucuArena.Match
{
    public enum KillFeedKind : byte { Kill, Died, Left }

    public struct KillFeedEntry
    {
        public KillFeedKind Kind;
        public string ActorName;
        public byte ActorKit;
        public string TargetName;
        public byte TargetKit;
        public bool Eliminated;
        /// <summary>Spell that landed the killing blow; 0 for periodic damage, falls and departures.</summary>
        public byte SpellId;
    }
}
