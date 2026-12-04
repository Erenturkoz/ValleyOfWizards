using BuyucuArena.Combat;
using NUnit.Framework;

namespace BuyucuArena.Tests.EditMode.Combat
{
    public sealed class VolleyReactionHistoryTests
    {
        [Test]
        public void ReactedVolley_RemainsBlockedAcrossInterleavedCasts()
        {
            var history = new VolleyReactionHistory();
            Assert.IsFalse(history.Contains(1));
            history.Record(1);
            history.Record(2);
            Assert.IsTrue(history.Contains(1));
            Assert.IsTrue(history.Contains(2));
            Assert.IsFalse(history.Contains(3));
        }

        [Test]
        public void History_IsPerVictim_AndZeroIsUntracked()
        {
            var first = new VolleyReactionHistory();
            var second = new VolleyReactionHistory();
            first.Record(1);
            first.Record(0);
            Assert.IsFalse(first.Contains(0));
            Assert.IsFalse(second.Contains(1));
            first.Clear();
            Assert.IsFalse(first.Contains(1));
        }

        [Test]
        public void RepeatedHits_DoNotEvictOtherRecentVolleys()
        {
            var history = new VolleyReactionHistory();
            history.Record(1);
            for (int i = 0; i < 100; i++) history.Record(2);
            Assert.IsTrue(history.Contains(1));
            for (ulong id = 3; id <= 65; id++) history.Record(id);
            Assert.IsFalse(history.Contains(1));
            Assert.IsTrue(history.Contains(65));
        }
    }
}
