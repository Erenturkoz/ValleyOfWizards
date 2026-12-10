using System.Collections.Generic;
using BuyucuArena.Match;
using NUnit.Framework;

namespace BuyucuArena.Tests.Match
{
    public sealed class ScoreboardRulesTests
    {
        private static ScoreEntry Row(int id, int kills, int deaths, int stocks = 2, int level = 1) => new()
        {
            ClientId = id, Name = "P" + id, Kills = (ushort)kills, Deaths = (ushort)deaths,
            Stocks = (byte)stocks, Level = (byte)level
        };

        [Test]
        public void Order_MostKillsFirst_ThenFewestDeaths()
        {
            var rows = new List<ScoreEntry> { Row(1, 2, 1), Row(2, 5, 4), Row(3, 5, 2), Row(4, 0, 0) };

            ScoreboardRules.Order(rows);

            Assert.That(rows.ConvertAll(r => r.ClientId), Is.EqualTo(new[] { 3, 2, 1, 4 }));
        }

        [Test]
        public void Order_FullTie_AliveBeforeEliminated_ThenLowestClientId()
        {
            var rows = new List<ScoreEntry> { Row(7, 1, 1, stocks: 0), Row(9, 1, 1), Row(3, 1, 1) };

            ScoreboardRules.Order(rows);

            Assert.That(rows.ConvertAll(r => r.ClientId), Is.EqualTo(new[] { 3, 9, 7 }));
        }

        [Test]
        public void RankOfClient_MatchesOrderedPosition_WithoutSorting()
        {
            var rows = new List<ScoreEntry> { Row(1, 2, 1), Row(2, 5, 4), Row(3, 5, 2), Row(4, 0, 0) };

            Assert.That(ScoreboardRules.RankOfClient(rows, 3), Is.EqualTo(1));
            Assert.That(ScoreboardRules.RankOfClient(rows, 2), Is.EqualTo(2));
            Assert.That(ScoreboardRules.RankOfClient(rows, 4), Is.EqualTo(4));
            Assert.That(ScoreboardRules.RankOfClient(rows, 99), Is.Zero);
        }

        [Test]
        public void RankOf_OrderedList_IsOneBased()
        {
            var rows = new List<ScoreEntry> { Row(5, 3, 0), Row(6, 1, 0) };
            Assert.That(ScoreboardRules.RankOf(rows, 6), Is.EqualTo(2));
            Assert.That(ScoreboardRules.RankOf(rows, 1), Is.Zero);
        }

        [TestCase(2, 8, "2/8")]
        [TestCase(0, 8, "-")]
        [TestCase(1, 0, "-")]
        public void RankLabel(int rank, int total, string text) =>
            Assert.That(ScoreboardRules.RankLabel(rank, total), Is.EqualTo(text));

        [Test]
        public void AliveCount_SkipsEliminatedAndDeparted()
        {
            var left = Row(3, 0, 0);
            left.Left = true;
            var rows = new List<ScoreEntry> { Row(1, 0, 0), Row(2, 0, 3, stocks: 0), left, Row(4, 0, 0) };

            Assert.That(ScoreboardRules.AliveCount(rows), Is.EqualTo(2));
        }

        [Test]
        public void KillsOf_ReturnsZeroForUnknownClient()
        {
            var rows = new List<ScoreEntry> { Row(1, 6, 0) };
            Assert.That(ScoreboardRules.KillsOf(rows, 1), Is.EqualTo(6));
            Assert.That(ScoreboardRules.KillsOf(rows, 2), Is.Zero);
        }
    }
}
