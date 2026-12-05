using System.Collections.Generic;
using BuyucuArena.Match;
using NUnit.Framework;

namespace BuyucuArena.Tests.Match
{
    public class MatchFlowTests
    {
        [Test]
        public void StartCountdown_OnlyFromLobby()
        {
            var flow = new MatchFlow();
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Lobby));
            Assert.That(flow.SecondsRemaining, Is.Zero);
            Assert.That(flow.TryStartCountdown(480), Is.True);
            Assert.That(flow.TryStartCountdown(300), Is.False);
            flow.Tick(3f);
            Assert.That(flow.TryStartCountdown(300), Is.False);
            flow.TryEnd(MatchEndReason.HostEnded);
            Assert.That(flow.TryStartCountdown(300), Is.False);
        }

        [Test]
        public void Countdown_ThreeSeconds_ThenPlaying()
        {
            var flow = new MatchFlow();
            flow.TryStartCountdown(480);
            flow.Tick(2.9f);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Countdown));
            flow.Tick(0.2f);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Playing));
            Assert.That(flow.SecondsRemaining, Is.EqualTo(480f));
        }

        [Test]
        public void TimeUp_EndsWithTimeUp_ThenTenSecondResults()
        {
            var flow = new MatchFlow();
            flow.TryStartCountdown(480);
            flow.Tick(3f);
            flow.Tick(480f);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Results));
            Assert.That(flow.EndReason, Is.EqualTo(MatchEndReason.TimeUp));
            Assert.That(flow.SecondsRemaining, Is.EqualTo(10f));
            flow.Tick(9f);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Results));
            flow.Tick(1f);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Lobby));
            Assert.That(flow.SecondsRemaining, Is.Zero);
            Assert.That(flow.EndReason, Is.EqualTo(MatchEndReason.None));
        }

        [Test]
        public void TryEnd_OnlyWhilePlaying_FiresOnce()
        {
            var flow = new MatchFlow();
            int resultsEvents = 0;
            flow.PhaseChanged += phase => { if (phase == MatchPhase.Results) resultsEvents++; };
            Assert.That(flow.TryEnd(MatchEndReason.HostEnded), Is.False);
            flow.TryStartCountdown(480);
            Assert.That(flow.TryEnd(MatchEndReason.HostEnded), Is.False);
            flow.Tick(3f);
            Assert.That(flow.TryEnd(MatchEndReason.LastStanding), Is.True);
            Assert.That(flow.TryEnd(MatchEndReason.HostEnded), Is.False);
            Assert.That(flow.EndReason, Is.EqualTo(MatchEndReason.LastStanding));
            Assert.That(resultsEvents, Is.EqualTo(1));
        }

        [Test]
        public void Flow_FullCycleTwice()
        {
            var flow = new MatchFlow();
            var phases = new List<MatchPhase>();
            flow.PhaseChanged += phases.Add;
            foreach (int duration in new[] { 480, 300 })
            {
                Assert.That(flow.TryStartCountdown(duration), Is.True);
                Assert.That(flow.EndReason, Is.EqualTo(MatchEndReason.None));
                flow.Tick(3f);
                Assert.That(flow.SecondsRemaining, Is.EqualTo(duration));
                flow.Tick(duration);
                flow.Tick(10f);
            }
            Assert.That(phases, Is.EqualTo(new[]
            {
                MatchPhase.Countdown, MatchPhase.Playing, MatchPhase.Results, MatchPhase.Lobby,
                MatchPhase.Countdown, MatchPhase.Playing, MatchPhase.Results, MatchPhase.Lobby
            }));
        }

        [Test]
        public void CustomTimers_AndInvalidInputs_DoNotCorruptFlow()
        {
            var flow = new MatchFlow(1f, 2f);
            Assert.That(flow.TryStartCountdown(0), Is.False);
            flow.TryStartCountdown(300);
            flow.Tick(-1f);
            flow.Tick(float.NaN);
            flow.Tick(float.PositiveInfinity);
            Assert.That(flow.SecondsRemaining, Is.EqualTo(1f));
            flow.Tick(1f);
            Assert.That(flow.TryEnd(MatchEndReason.None), Is.False);
            Assert.That(flow.TryEnd((MatchEndReason)255), Is.False);
            flow.TryEnd(MatchEndReason.HostEnded);
            Assert.That(flow.SecondsRemaining, Is.EqualTo(2f));
            flow.Tick(2f);
            Assert.That(flow.Phase, Is.EqualTo(MatchPhase.Lobby));
        }
    }
}
