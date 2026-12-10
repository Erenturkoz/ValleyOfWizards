namespace BuyucuArena.Match
{
    /// <summary>One scoreboard row replicated by MatchDirector; rewritten on every death, forfeit and match start.</summary>
    public struct ScoreEntry
    {
        public int ClientId;
        public string Name;
        public byte Kit;
        public byte Level;
        public ushort Kills;
        public ushort Deaths;
        public byte Stocks;
        public bool Left;

        public bool Eliminated => Stocks == 0;
    }
}
