using BuyucuArena.Progression;
using NUnit.Framework;

namespace BuyucuArena.Tests.Progression
{
    public class PickBookTests
    {
        [Test] public void TryChoose_RequiresUnlockedPick()
        {
            var book = new PickBook(3, 6);
            Assert.That(book.OptionAt(0, 0), Is.EqualTo(-1));
            Assert.That(book.TryChoose(0, 1, 0), Is.False);
            Assert.That(book.TryChoose(0, 1, 1), Is.True);
            Assert.That(book.OptionAt(0, 0), Is.EqualTo(1));
            Assert.That(book.TryChoose(0, 0, 1), Is.False);
        }

        [Test] public void Kits_AreIndependent()
        {
            var book = new PickBook(3, 6);
            Assert.That(book.TryChoose(0, 1, 1), Is.True);
            Assert.That(book.TryChoose(1, 0, 1), Is.True);
            Assert.That(book.ChosenCount(2), Is.Zero);
            Assert.That(book.OptionAt(0, 0), Is.EqualTo(1));
            Assert.That(book.OptionAt(1, 0), Is.Zero);
            Assert.That(book.TryChoose(0, 0, 1), Is.False);
            Assert.That(book.ChosenCount(0), Is.EqualTo(1));
        }

        [Test] public void TryChoose_RejectsOptionOutsideZeroOne()
        {
            var book = new PickBook(3, 6);
            Assert.That(book.TryChoose(0, -1, 6), Is.False);
            Assert.That(book.TryChoose(0, 2, 6), Is.False);
            Assert.That(book.TryChoose(-1, 0, 6), Is.False);
            Assert.That(book.TryChoose(3, 0, 6), Is.False);
            Assert.That(book.ChosenCount(0), Is.Zero);
        }

        [Test] public void Encode_Decode_RoundTrips()
        {
            var book = new PickBook(3, 6);
            int[] options = { 1, 0, 1 };
            foreach (int option in options) book.TryChoose(0, option, 6);
            ushort bits = book.Encode(0);
            Assert.That(bits, Is.EqualTo(55));
            Assert.That(PickBook.DecodeCount(bits), Is.EqualTo(3));
            for (int i = 0; i < options.Length; i++)
                Assert.That(PickBook.DecodeOption(bits, i), Is.EqualTo(options[i]));
            Assert.That(PickBook.DecodeOption(bits, 3), Is.EqualTo(-1));
        }

        [Test] public void IndependentKitBooks_PreserveOrderAndNeverExceedUnlockedCount()
        {
            var book = new PickBook(3, 6);
            for (int i = 0; i < 6; i++)
            {
                Assert.That(book.TryChoose(0, i % 2, i + 1), Is.True);
                Assert.That(book.TryChoose(1, 1, i + 1), Is.True);
                Assert.That(book.TryChoose(0, 0, i + 1), Is.False);
                Assert.That(book.ChosenCount(0), Is.EqualTo(i + 1));
                Assert.That(book.OptionAt(0, i), Is.EqualTo(i % 2));
            }
            Assert.That(book.TryChoose(0, 0, 99), Is.False);
            Assert.That(book.ChosenCount(2), Is.Zero);
        }
    }
}
