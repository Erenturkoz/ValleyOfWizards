using BuyucuArena.Combat;
using NUnit.Framework;

namespace BuyucuArena.Tests.Combat
{
    public class StockCounterTests
    {
        [Test]
        public void LoseStock_ThreeTimes_Eliminates()
        {
            var stocks = new StockCounter(3);
            Assert.That(stocks.Remaining, Is.EqualTo(3));
            Assert.That(stocks.IsEliminated, Is.False);
            Assert.That(stocks.LoseStock(), Is.False);
            Assert.That(stocks.Remaining, Is.EqualTo(2));
            Assert.That(stocks.IsEliminated, Is.False);
            Assert.That(stocks.LoseStock(), Is.False);
            Assert.That(stocks.Remaining, Is.EqualTo(1));
            Assert.That(stocks.IsEliminated, Is.False);
            Assert.That(stocks.LoseStock(), Is.True);
            Assert.That(stocks.Remaining, Is.EqualTo(0));
            Assert.That(stocks.IsEliminated, Is.True);
        }

        [Test]
        public void LoseStock_WhenEliminated_DoesNothing()
        {
            var stocks = new StockCounter(1);
            Assert.That(stocks.LoseStock(), Is.True);
            Assert.That(stocks.LoseStock(), Is.False);
            Assert.That(stocks.Remaining, Is.EqualTo(0));
            Assert.That(stocks.IsEliminated, Is.True);
            Assert.That(stocks.LoseStock(), Is.False);
            Assert.That(stocks.Remaining, Is.EqualTo(0));
        }
    }
}
