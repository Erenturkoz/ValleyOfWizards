using System.Collections.Generic;
using System.Linq;
using BuyucuArena.Match;
using NUnit.Framework;

namespace BuyucuArena.Tests.Match
{
    public class MatchRulesTests
    {
        [TestCase(1, 1, false)]
        [TestCase(1, 0, false)]
        [TestCase(2, 1, true)]
        [TestCase(3, 2, false)]
        [TestCase(2, 0, true)]
        public void EndEarly_OnlyWhenStartedWithTwoOrMore(int started, int remaining, bool expected)
        {
            Assert.That(MatchRules.ShouldEndEarly(started, remaining), Is.EqualTo(expected));
        }

        [Test]
        public void Winners_StocksThenKillsThenDamage()
        {
            var tallies = new[]
            {
                new PlayerTally { ClientId = 1, Stocks = 2, Kills = 99, DamageDealt = 9999 },
                new PlayerTally { ClientId = 2, Stocks = 3, Kills = 1, DamageDealt = 9999 },
                new PlayerTally { ClientId = 3, Stocks = 3, Kills = 2, DamageDealt = 100 },
                new PlayerTally { ClientId = 4, Stocks = 3, Kills = 2, DamageDealt = 101 },
                new PlayerTally { ClientId = 5, Stocks = 5, Left = true }
            };
            var winners = new List<int> { 99 };
            MatchRules.DecideWinners(tallies, winners);
            Assert.That(winners, Is.EqualTo(new[] { 4 }));
        }

        [Test]
        public void Winners_FullTie_AllShare()
        {
            var tallies = new[]
            {
                new PlayerTally { ClientId = 1, Stocks = 2, Kills = 3, DamageDealt = 100, Assists = 8 },
                new PlayerTally { ClientId = 2, Stocks = 2, Kills = 3, DamageDealt = 100, Deaths = 1 }
            };
            var winners = new List<int>();
            MatchRules.DecideWinners(tallies, winners);
            Assert.That(winners, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void Winners_NobodyLeft_LastEliminatedShare()
        {
            var tallies = new[]
            {
                new PlayerTally { ClientId = 1, EliminationOrder = 1, Kills = 99 },
                new PlayerTally { ClientId = 2, EliminationOrder = 2 },
                new PlayerTally { ClientId = 3, EliminationOrder = 2 },
                new PlayerTally { ClientId = 4, EliminationOrder = 3, Left = true }
            };
            var winners = new List<int>();
            MatchRules.DecideWinners(tallies, winners);
            Assert.That(winners, Is.EqualTo(new[] { 2, 3 }));
            MatchRules.DecideWinners(new[] { tallies[3] }, winners);
            Assert.That(winners, Is.Empty);
            MatchRules.DecideWinners(new PlayerTally[0], winners);
            Assert.That(winners, Is.Empty);
        }

        [Test]
        public void Rank_WinnersAliveEliminatedThenLeft()
        {
            var tallies = new[]
            {
                new PlayerTally { ClientId = 1, Left = true, EliminationOrder = 8 },
                new PlayerTally { ClientId = 2, EliminationOrder = 3 },
                new PlayerTally { ClientId = 3, Stocks = 1, Kills = 4, DamageDealt = 10 },
                new PlayerTally { ClientId = 4, Stocks = 3 },
                new PlayerTally { ClientId = 5, Stocks = 1, Kills = 4, DamageDealt = 11 },
                new PlayerTally { ClientId = 6, Left = true, EliminationOrder = 9 },
                new PlayerTally { ClientId = 7, EliminationOrder = 4 },
                new PlayerTally { ClientId = 8, Stocks = 2, Kills = 99 },
                new PlayerTally { ClientId = 9, Stocks = 1, Kills = 3, DamageDealt = 999 }
            };
            var ranked = new List<PlayerTally> { new PlayerTally { ClientId = 99 } };
            MatchRules.Rank(tallies, new[] { 4 }, ranked);
            Assert.That(ranked.Select(player => player.ClientId), Is.EqualTo(new[] { 4, 8, 5, 3, 9, 7, 2, 6, 1 }));
            Assert.That(tallies[0].ClientId, Is.EqualTo(1));
        }

        [Test]
        public void Rank_EliminatedWinnersFirst_ExactTiesKeepInputOrder()
        {
            var tallies = new[]
            {
                new PlayerTally { ClientId = 3, EliminationOrder = 1 },
                new PlayerTally { ClientId = 2, EliminationOrder = 2 },
                new PlayerTally { ClientId = 1, EliminationOrder = 2 }
            };
            var ranked = new List<PlayerTally>();
            MatchRules.Rank(tallies, new[] { 2, 1 }, ranked);
            Assert.That(ranked.Select(player => player.ClientId), Is.EqualTo(new[] { 2, 1, 3 }));
            MatchRules.Rank(new PlayerTally[0], new int[0], ranked);
            Assert.That(ranked, Is.Empty);
        }
    }
}
