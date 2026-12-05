using System;

namespace BuyucuArena.Match
{
    /// <summary>Server-driven phase timers. Each tick advances at most one phase.</summary>
    public sealed class MatchFlow
    {
        private readonly float _countdownSeconds;
        private readonly float _resultsSeconds;
        private int _matchDurationSeconds;

        public MatchPhase Phase { get; private set; }
        public float SecondsRemaining { get; private set; }
        public MatchEndReason EndReason { get; private set; }
        public event Action<MatchPhase> PhaseChanged;

        public MatchFlow(float countdownSeconds = 3f, float resultsSeconds = 10f)
        {
            if (!IsFinite(countdownSeconds) || countdownSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(countdownSeconds));
            if (!IsFinite(resultsSeconds) || resultsSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(resultsSeconds));
            _countdownSeconds = countdownSeconds;
            _resultsSeconds = resultsSeconds;
        }

        public bool TryStartCountdown(int matchDurationSeconds)
        {
            if (Phase != MatchPhase.Lobby || matchDurationSeconds <= 0)
                return false;
            _matchDurationSeconds = matchDurationSeconds;
            EndReason = MatchEndReason.None;
            Enter(MatchPhase.Countdown, _countdownSeconds);
            return true;
        }

        public bool TryEnd(MatchEndReason reason)
        {
            if (Phase != MatchPhase.Playing || reason < MatchEndReason.LastStanding || reason > MatchEndReason.HostEnded)
                return false;
            EndReason = reason;
            Enter(MatchPhase.Results, _resultsSeconds);
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            if (Phase == MatchPhase.Lobby || !IsFinite(deltaSeconds) || deltaSeconds < 0f)
                return;

            SecondsRemaining = Math.Max(0f, SecondsRemaining - deltaSeconds);
            if (SecondsRemaining > 0f)
                return;

            // A newly entered phase always gets its full duration, including after a long tick.
            switch (Phase)
            {
                case MatchPhase.Countdown:
                    Enter(MatchPhase.Playing, _matchDurationSeconds);
                    break;
                case MatchPhase.Playing:
                    TryEnd(MatchEndReason.TimeUp);
                    break;
                case MatchPhase.Results:
                    EndReason = MatchEndReason.None;
                    Enter(MatchPhase.Lobby, 0f);
                    break;
            }
        }

        private void Enter(MatchPhase phase, float secondsRemaining)
        {
            Phase = phase;
            SecondsRemaining = secondsRemaining;
            PhaseChanged?.Invoke(phase);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
