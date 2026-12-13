using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.UI;
using NUnit.Framework;

namespace BuyucuArena.Tests.UI
{
    public sealed class LobbyViewRulesTests
    {
        private static LobbyEntry Entry(int id, bool ready = false) => new LobbyEntry { ClientId = id, Name = "P" + id, Ready = ready };

        [TestCase(0, 8)]
        [TestCase(3, 5)]
        [TestCase(8, 0)]
        [TestCase(12, 0)]
        [TestCase(-1, 8)]
        public void EmptySlotsFillTheEightCards(int players, int expected) =>
            Assert.AreEqual(expected, LobbyViewRules.EmptySlots(players));

        [Test]
        public void FirstFourSlotsAreLeftAndLastFourRight()
        {
            Assert.IsFalse(LobbyViewRules.IsRightColumn(3));
            Assert.IsTrue(LobbyViewRules.IsRightColumn(4));
        }

        [Test]
        public void HostComesFirstThenJoinOrder()
        {
            var entries = new List<LobbyEntry> { Entry(5), Entry(2), Entry(9), Entry(7) };
            var order = new List<int>();
            LobbyViewRules.CardOrder(entries, 9, order);
            CollectionAssert.AreEqual(new[] { 2, 0, 1, 3 }, order);
        }

        [Test]
        public void MissingHostKeepsJoinOrder()
        {
            var entries = new List<LobbyEntry> { Entry(5), Entry(2) };
            var order = new List<int>();
            LobbyViewRules.CardOrder(entries, 99, order);
            CollectionAssert.AreEqual(new[] { 0, 1 }, order);
        }

        [Test]
        public void HostCountsAsReady()
        {
            var entries = new List<LobbyEntry> { Entry(1), Entry(2, true), Entry(3), Entry(4, true) };
            Assert.AreEqual(3, LobbyViewRules.ReadyCount(entries, 1));
        }

        [Test]
        public void StartReasonNamesTheReadyCountOrIsEmpty()
        {
            Assert.AreEqual("3/5 oyuncu hazır", LobbyViewRules.StartReason(3, 5));
            Assert.AreEqual(string.Empty, LobbyViewRules.StartReason(5, 5));
            Assert.AreEqual(string.Empty, LobbyViewRules.StartReason(1, 1));
        }

        [TestCase(1, 1, true)]
        [TestCase(5, 5, true)]
        [TestCase(3, 5, false)]
        public void CanStartOnlyWhenEveryoneIsReady(int ready, int players, bool expected) =>
            Assert.AreEqual(expected, LobbyViewRules.CanStart(ready, players));

        [Test]
        public void UpperUsesTurkishCasing()
        {
            Assert.AreEqual("NİŞAN AL, YAVAŞLAT, KIR", LobbyViewRules.Upper("Nişan al, yavaşlat, kır"));
            Assert.AreEqual("FIRTINA", LobbyViewRules.Upper("Fırtına"));
        }

        [Test]
        public void FivePlayableClasses()
        {
            var options = LobbyViewRules.ClassOptions;
            Assert.AreEqual(5, options.Length);
            for (int i = 0; i < ClassPalette.KitCount; i++)
            {
                Assert.IsFalse(options[i].Locked);
                Assert.AreEqual(ClassPalette.NameOf(options[i].Kit), options[i].Name);
            }
            Assert.AreEqual("AKINTIYLA SÜRÜKLE, ISLAT", options[3].Tagline);
            Assert.AreEqual("KAÇIŞI KES, AĞIR VUR", options[4].Tagline);
        }
    }
}
