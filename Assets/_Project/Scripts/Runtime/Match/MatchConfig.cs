using System;

namespace BuyucuArena.Match
{
    public readonly struct MatchConfig
    {
        public int Stocks { get; }
        public int DurationSeconds { get; }

        public MatchConfig(int stocks, int durationSeconds)
        {
            Stocks = stocks;
            DurationSeconds = durationSeconds;
        }
    }

    public static class MatchOptions
    {
        // Return copies so callers cannot alter the server's allowed options.
        public static int[] Stocks => new[] { 1, 2, 3, 4, 5 };
        public static int[] DurationsSeconds => new[] { 300, 480, 600, 900 };
        public static MatchConfig Default => new MatchConfig(3, 480);

        public static bool IsValid(MatchConfig config) =>
            Array.IndexOf(Stocks, config.Stocks) >= 0 &&
            Array.IndexOf(DurationsSeconds, config.DurationSeconds) >= 0;
    }
}
