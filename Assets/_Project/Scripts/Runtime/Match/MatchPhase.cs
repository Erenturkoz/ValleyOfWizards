namespace BuyucuArena.Match
{
    public enum MatchPhase : byte { Lobby, Countdown, Playing, Results }
    public enum MatchEndReason : byte { None, LastStanding, TimeUp, HostEnded }
}
