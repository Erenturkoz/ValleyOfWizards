using BuyucuArena.Combat;
using BuyucuArena.Match;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace BuyucuArena.Tests.Combat
{
    public class MatchRosterTests
    {
        [Test]
        public void Snapshot_PreservesJoinOrderAfterLeaveAndRejoin()
        {
            var roster = new MatchRoster(3);
            roster.Join(9);
            roster.Join(2);
            roster.Join(7);
            roster.Leave(2);
            roster.Join(5);
            roster.Join(2);
            roster.Join(9);
            var snapshot = new List<PlayerTally>();
            roster.Snapshot(snapshot);
            Assert.That(snapshot.Select(player => player.ClientId), Is.EqualTo(new[] { 9, 7, 5, 2 }));
            var winners = new List<int>();
            var ranked = new List<PlayerTally>();
            MatchRules.DecideWinners(snapshot, winners);
            MatchRules.Rank(snapshot, winners, ranked);
            Assert.That(ranked.Select(player => player.ClientId), Is.EqualTo(new[] { 9, 7, 5, 2 }));
        }

        [Test]
        public void Forfeit_CountsAsElimination()
        {
            var roster = new MatchRoster(1);
            roster.Join(1);
            roster.Join(2);
            roster.Join(3);
            roster.LoseStock(1);
            roster.Forfeit(2);
            roster.Forfeit(2);
            roster.Forfeit(99);
            roster.Join(2);
            Assert.That(roster.ParticipantCount, Is.EqualTo(3));
            Assert.That(roster.PlayersWithStocks, Is.EqualTo(1));
            Assert.That(roster.StocksOf(2), Is.Zero);
            Assert.That(roster.DeathsOf(2), Is.Zero);
            var snapshot = new List<PlayerTally>();
            roster.Snapshot(snapshot);
            var forfeited = snapshot.Single(player => player.ClientId == 2);
            Assert.That(forfeited.Left, Is.True);
            Assert.That(forfeited.EliminationOrder, Is.EqualTo(2));
            Assert.That(snapshot.Single(player => player.ClientId == 1).EliminationOrder, Is.EqualTo(1));
            roster.LoseStock(3);
            roster.Snapshot(snapshot);
            Assert.That(snapshot.Single(player => player.ClientId == 3).EliminationOrder, Is.EqualTo(3));
            Assert.That(roster.PlayersWithStocks, Is.Zero);
        }

        [Test]
        public void Damage_AndDeaths_AreTallied()
        {
            var roster = new MatchRoster(2);
            roster.Join(1);
            roster.Join(2);
            roster.RecordDamage(1, 25);
            roster.RecordDamage(1, 35);
            roster.RecordDamage(1, -5);
            roster.RecordDamage(1, 0);
            roster.RecordDamage(99, 100);
            roster.RecordDamage(HitInfo.NoAttacker, 100);
            roster.RecordKill(1, 2);
            roster.RecordAssist(1, 2);
            roster.LoseStock(2);
            Assert.That(roster.DeathsOf(2), Is.EqualTo(1));
            roster.LoseStock(2);
            roster.LoseStock(2);
            roster.LoseStock(99);
            Assert.That(roster.DamageOf(1), Is.EqualTo(60));
            Assert.That(roster.DamageOf(99), Is.Zero);
            Assert.That(roster.DeathsOf(2), Is.EqualTo(2));
            Assert.That(roster.DeathsOf(99), Is.Zero);
            var snapshot = new List<PlayerTally> { new PlayerTally { ClientId = 99 } };
            roster.Snapshot(snapshot);
            Assert.That(snapshot.Count, Is.EqualTo(2));
            var attacker = snapshot.Single(player => player.ClientId == 1);
            Assert.That(attacker.DamageDealt, Is.EqualTo(60));
            Assert.That(attacker.Kills, Is.EqualTo(1));
            Assert.That(attacker.Assists, Is.EqualTo(1));
            Assert.That(attacker.Stocks, Is.EqualTo(2));
            Assert.That(attacker.Left, Is.False);
            var victim = snapshot.Single(player => player.ClientId == 2);
            Assert.That(victim.Deaths, Is.EqualTo(2));
            Assert.That(victim.Stocks, Is.Zero);
            Assert.That(victim.EliminationOrder, Is.EqualTo(1));
            roster.RecordDamage(1, 10);
            Assert.That(attacker.DamageDealt, Is.EqualTo(60));
        }

        [Test]
        public void Forfeit_AlreadyEliminated_OrdersDepartureWithoutAddingDeath()
        {
            var roster = new MatchRoster(1);
            roster.Join(1);
            roster.Join(2);
            roster.LoseStock(1);
            roster.Forfeit(2);
            roster.Forfeit(1);
            roster.Leave(1);
            var snapshot = new List<PlayerTally>();
            roster.Snapshot(snapshot);
            var departed = snapshot.Single(player => player.ClientId == 1);
            Assert.That(departed.Left, Is.True);
            Assert.That(departed.EliminationOrder, Is.EqualTo(3));
            Assert.That(departed.Deaths, Is.EqualTo(1));
            Assert.That(roster.ParticipantCount, Is.EqualTo(2));
        }

        [Test]
        public void Leave_ActiveThenRejoin_ResetsAllTallies()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);
            roster.RecordDamage(1, 50);
            roster.RecordKill(1, 2);
            roster.RecordAssist(1, 2);
            roster.LoseStock(1);
            roster.Leave(1);
            Assert.That(roster.ParticipantCount, Is.EqualTo(1));
            Assert.That(roster.PlayersWithStocks, Is.EqualTo(1));
            roster.Join(1);
            Assert.That(roster.DamageOf(1), Is.Zero);
            Assert.That(roster.DeathsOf(1), Is.Zero);
            Assert.That(roster.KillsOf(1), Is.Zero);
            Assert.That(roster.AssistsOf(1), Is.Zero);
        }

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
        public void RecordAssist_CountsForAssister()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);

            roster.RecordAssist(1, 2);
            roster.RecordAssist(1, 2);

            Assert.That(roster.AssistsOf(1), Is.EqualTo(2));
            Assert.That(roster.AssistsOf(2), Is.Zero);
        }

        [Test]
        public void RecordAssist_SelfOrUnknown_NotCounted()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.Join(2);

            roster.RecordAssist(1, 1);
            roster.RecordAssist(HitInfo.NoAttacker, 1);
            roster.RecordAssist(99, 1);
            roster.RecordAssist(1, 99);

            Assert.That(roster.AssistsOf(1), Is.Zero);
            Assert.That(roster.AssistsOf(2), Is.Zero);
            Assert.That(roster.AssistsOf(99), Is.Zero);
            Assert.That(roster.AssistsOf(HitInfo.NoAttacker), Is.Zero);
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
        public void Leave_Eliminated_ThenJoin_StaysEliminated()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.LoseStock(1);
            roster.LoseStock(1);
            roster.LoseStock(1);

            roster.Leave(1);

            Assert.That(roster.StocksOf(1), Is.Zero);
            Assert.That(roster.IsEliminated(1), Is.True);

            roster.Join(1);

            Assert.That(roster.StocksOf(1), Is.Zero);
            Assert.That(roster.IsEliminated(1), Is.True);
        }

        [Test]
        public void Leave_NotEliminated_ThenJoin_GetsFullStocks()
        {
            var roster = new MatchRoster(3);
            roster.Join(1);
            roster.LoseStock(1);

            roster.Leave(1);

            Assert.That(roster.StocksOf(1), Is.Zero);
            Assert.That(roster.IsEliminated(1), Is.False);

            roster.Join(1);

            Assert.That(roster.StocksOf(1), Is.EqualTo(3));
            Assert.That(roster.IsEliminated(1), Is.False);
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
