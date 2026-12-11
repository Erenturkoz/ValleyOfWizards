using System.Linq;
using BuyucuArena.Match;
using NUnit.Framework;

namespace BuyucuArena.Tests.Match
{
    public class LobbyRosterTests
    {
        [Test]
        public void SanitizeName_DropsUnpairedSurrogatesAndPreservesValidPairs()
        {
            Assert.That(LobbyRoster.SanitizeName("\uD800E\uDC00ren\uD800", 0), Is.EqualTo("Eren"));
            Assert.That(LobbyRoster.SanitizeName("\uDC00\uD800", 0), Is.EqualTo("Oyuncu 1"));
            Assert.That(LobbyRoster.SanitizeName("\uD800\U0001F600\uDC00", 0), Is.EqualTo("\U0001F600"));
        }

        [Test]
        public void Leave_ReturnsTrueOnlyWhenMemberWasRemoved()
        {
            var roster = new LobbyRoster();
            Assert.That(roster.Leave(1), Is.False);
            roster.TryJoin(1);
            Assert.That(roster.Leave(1), Is.True);
            Assert.That(roster.Leave(1), Is.False);
            Assert.That(roster.Members, Is.Empty);
        }

        [Test]
        public void CountdownRejoin_DoesNotInheritParticipantSeat()
        {
            var roster = new LobbyRoster();
            roster.TryJoin(1);
            roster.Locked = true;
            roster.MarkAllInMatch();
            Assert.That(roster.Leave(1), Is.True);
            Assert.That(roster.TryJoin(1), Is.True);
            Assert.That(roster.TryGet(1, out var member), Is.True);
            Assert.That(member.InMatch, Is.False);
        }

        [Test]
        public void SanitizeName_DropsUnicodeFormatCharacters()
        {
            Assert.That(LobbyRoster.SanitizeName("E\u200Br\u202Een\uFEFF", 0), Is.EqualTo("Eren"));
            Assert.That(LobbyRoster.SanitizeName("\u200B\u202E\uFEFF", 0), Is.EqualTo("Oyuncu 1"));
            Assert.That(LobbyRoster.SanitizeName("E\U000E0001ren", 0), Is.EqualTo("Eren"));
        }

        [Test]
        public void SanitizeName_LimitDoesNotSplitSurrogatePair()
        {
            string prefix = new string('a', 15);
            Assert.That(LobbyRoster.SanitizeName(prefix + "\U0001F600", 0), Is.EqualTo(prefix));
            string fits = new string('a', 14) + "\U0001F600";
            Assert.That(LobbyRoster.SanitizeName(fits + "extra", 0), Is.EqualTo(fits));
        }

        [Test]
        public void ClearInMatch_ResetsParticipantsAndPreservesKitAndName()
        {
            var roster = new LobbyRoster();
            roster.TryJoin(1);
            roster.SetKit(1, 2);
            roster.SetName(1, "Eren");
            roster.MarkAllInMatch();
            roster.TryJoin(2);
            roster.ClearInMatch();
            Assert.That(roster.Members.All(member => !member.InMatch), Is.True);
            Assert.That(roster.Members[0].Kit, Is.EqualTo(2));
            Assert.That(roster.Members[0].Name, Is.EqualTo("Eren"));
        }

        [Test]
        public void Join_NinthPlayer_Rejected()
        {
            var roster = new LobbyRoster();
            for (int id = 0; id < 8; id++)
                Assert.That(roster.TryJoin(id), Is.True);
            Assert.That(roster.TryJoin(8), Is.False);
            Assert.That(roster.TryJoin(0), Is.False);
            Assert.That(roster.Members.Select(member => member.ClientId), Is.EqualTo(Enumerable.Range(0, 8)));
        }

        [Test]
        public void Join_WhileLocked_IsSpectator()
        {
            var roster = new LobbyRoster();
            roster.TryJoin(1);
            roster.MarkAllInMatch();
            roster.Locked = true;
            Assert.That(roster.TryJoin(2), Is.True);
            Assert.That(roster.TryGet(2, out var spectator), Is.True);
            Assert.That(spectator.InMatch, Is.False);
            Assert.That(roster.Members[0].InMatch, Is.True);
            Assert.That(roster.SetKit(2, 1), Is.False);
            Assert.That(roster.SetReady(2, true), Is.False);
            Assert.That(roster.CanStart(1), Is.False);
        }

        [Test]
        public void CanStart_NeedsEveryoneButHostReady()
        {
            var roster = new LobbyRoster();
            Assert.That(roster.CanStart(1), Is.False);
            roster.TryJoin(1);
            Assert.That(roster.CanStart(1), Is.True);
            roster.TryJoin(2);
            roster.TryJoin(3);
            roster.SetReady(2, true);
            Assert.That(roster.CanStart(1), Is.False);
            roster.SetReady(3, true);
            Assert.That(roster.CanStart(1), Is.True);
            Assert.That(roster.CanStart(99), Is.False);
        }

        [Test]
        public void SanitizeName_TrimsLimitsAndDefaults()
        {
            Assert.That(LobbyRoster.SanitizeName("  Eren  ", 2), Is.EqualTo("Eren"));
            Assert.That(LobbyRoster.SanitizeName(new string('a', 20), 2), Is.EqualTo(new string('a', 16)));
            Assert.That(LobbyRoster.SanitizeName("\n\t", 2), Is.EqualTo("Oyuncu 3"));
            Assert.That(LobbyRoster.SanitizeName(null, 2), Is.EqualTo("Oyuncu 3"));
            Assert.That(LobbyRoster.SanitizeName("E\0r\nen", 2), Is.EqualTo("Eren"));
            var roster = new LobbyRoster();
            roster.TryJoin(2);
            Assert.That(roster.SetName(2, "  Eren  "), Is.True);
            Assert.That(roster.Members[0].Name, Is.EqualTo("Eren"));
            Assert.That(roster.SetName(99, "Unknown"), Is.False);
        }

        [Test]
        public void SetKit_RejectsOutOfRange_KeepsReady()
        {
            var roster = new LobbyRoster();
            roster.TryJoin(1);
            roster.SetReady(1, true);
            Assert.That(roster.SetKit(1, 5), Is.False);
            Assert.That(roster.Members[0].Kit, Is.Zero);
            for (byte kit = 0; kit < BuyucuArena.UI.ClassPalette.KitCount; kit++)
            {
                Assert.That(roster.SetKit(1, kit), Is.True);
                Assert.That(roster.Members[0].Kit, Is.EqualTo(kit));
            }
            Assert.That(roster.SetKit(1, 255), Is.False);
            Assert.That(roster.SetKit(1, 1), Is.True);
            Assert.That(roster.Members[0].Ready, Is.True);
            Assert.That(roster.SetKit(99, 1), Is.False);
            Assert.That(roster.SetReady(99, true), Is.False);
            roster.Locked = true;
            Assert.That(roster.SetKit(1, 2), Is.False);
            Assert.That(roster.SetReady(1, false), Is.False);
            roster.ClearReady();
            Assert.That(roster.Members[0].Ready, Is.False);
        }

        [Test]
        public void Leave_ThenRejoinSameId_StartsFresh()
        {
            var roster = new LobbyRoster();
            roster.TryJoin(1);
            roster.TryJoin(2);
            roster.SetName(1, "Eren");
            roster.SetKit(1, 2);
            roster.SetReady(1, true);
            roster.MarkAllInMatch();
            roster.Leave(1);
            roster.Leave(99);
            Assert.That(roster.TryGet(1, out _), Is.False);
            Assert.That(roster.TryJoin(1), Is.True);
            Assert.That(roster.TryGet(1, out var member), Is.True);
            Assert.That(member.Name, Is.EqualTo("Oyuncu 2"));
            Assert.That(member.Kit, Is.Zero);
            Assert.That(member.Ready, Is.False);
            Assert.That(member.InMatch, Is.False);
            Assert.That(roster.Members.Select(value => value.ClientId), Is.EqualTo(new[] { 2, 1 }));
        }

        [Test]
        public void MatchOptions_ExactValuesAndValidation()
        {
            Assert.That(MatchOptions.Stocks, Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            Assert.That(MatchOptions.DurationsSeconds, Is.EqualTo(new[] { 300, 480, 600, 900 }));
            Assert.That(MatchOptions.Default.Stocks, Is.EqualTo(3));
            Assert.That(MatchOptions.Default.DurationSeconds, Is.EqualTo(480));
            foreach (int stocks in MatchOptions.Stocks)
                foreach (int duration in MatchOptions.DurationsSeconds)
                    Assert.That(MatchOptions.IsValid(new MatchConfig(stocks, duration)), Is.True);
            Assert.That(MatchOptions.IsValid(new MatchConfig(0, 480)), Is.False);
            Assert.That(MatchOptions.IsValid(new MatchConfig(6, 480)), Is.False);
            Assert.That(MatchOptions.IsValid(new MatchConfig(3, 301)), Is.False);
        }
    }
}
