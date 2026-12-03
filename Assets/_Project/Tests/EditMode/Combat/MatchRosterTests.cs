using BuyucuArena.Combat;
using NUnit.Framework;

namespace BuyucuArena.Tests.Combat
{
    public class MatchRosterTests
    {
        [Test]
        public void Join_StartsWithStocks()
        {
            var roster = new MatchRoster(3);

            roster.Join(1);

            Assert.That(roster.StocksOf(1), Is.EqualTo(3));
            Assert.That(roster.IsEliminated(1), Is.False);
        }

        [Test]
        public void LoseStock_Third_Eliminates()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);

            Assert.That(roster.LoseStock(1), Is.False);
            Assert.That(roster.StocksOf(1), Is.EqualTo(2));
            Assert.That(roster.IsEliminated(1), Is.False);

            Assert.That(roster.LoseStock(1), Is.False);
            Assert.That(roster.StocksOf(1), Is.EqualTo(1));
            Assert.That(roster.IsEliminated(1), Is.False);

            Assert.That(roster.LoseStock(1), Is.True);
            Assert.That(roster.StocksOf(1), Is.Zero);
            Assert.That(roster.IsEliminated(1), Is.True);
        }

        [Test]
        public void Join_Twice_DoesNotReset()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);
            roster.LoseStock(1);
            roster.RecordKill(1, 2);

            roster.Join(1);

            Assert.That(roster.StocksOf(1), Is.EqualTo(2));
            Assert.That(roster.KillsOf(1), Is.EqualTo(1));
            Assert.That(roster.IsEliminated(1), Is.False);
        }

        [Test]
        public void RecordKill_CountsForKiller()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);
            Assert.That(roster.KillsOf(1), Is.Zero);

            roster.RecordKill(1, 2);

            Assert.That(roster.KillsOf(1), Is.EqualTo(1));
            Assert.That(roster.KillsOf(2), Is.Zero);

            roster.RecordKill(1, 2);

            Assert.That(roster.KillsOf(1), Is.EqualTo(2));
            Assert.That(roster.KillsOf(2), Is.Zero);
        }

        [Test]
        public void RecordKill_SelfOrUnknown_NotCounted()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);

            roster.RecordKill(1, 1);

            Assert.That(roster.KillsOf(1), Is.Zero);

            roster.RecordKill(HitInfo.NoAttacker, 1);

            Assert.That(roster.KillsOf(HitInfo.NoAttacker), Is.Zero);
            Assert.That(roster.KillsOf(1), Is.Zero);
            Assert.That(roster.KillsOf(2), Is.Zero);
        }

        [Test]
        public void Leave_ThenStocksOf_ReturnsZero()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);
            Assert.That(roster.StocksOf(1), Is.EqualTo(3));

            roster.Leave(1);

            Assert.That(roster.StocksOf(1), Is.Zero);
            Assert.That(roster.StocksOf(2), Is.EqualTo(3));
        }

        [Test]
        public void LoseStock_UnknownClient_ReturnsFalse()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);

            Assert.That(roster.LoseStock(99), Is.False);
            Assert.That(roster.StocksOf(99), Is.Zero);
            Assert.That(roster.StocksOf(1), Is.EqualTo(3));
        }
    }
}
