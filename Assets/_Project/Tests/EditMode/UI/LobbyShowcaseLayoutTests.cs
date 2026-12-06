using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public sealed class LobbyShowcaseLayoutTests
    {
        [Test]
        public void SingleSlotSitsAtOrigin() =>
            Assert.AreEqual(Vector2.zero, LobbyShowcaseLayout.Slot(0, 1, 4.5f, 14f));

        [Test]
        public void SlotsAreSymmetricAndOpenTowardCamera()
        {
            var first = LobbyShowcaseLayout.Slot(0, 8, 4.5f, 14f);
            var last = LobbyShowcaseLayout.Slot(7, 8, 4.5f, 14f);
            Assert.AreEqual(-first.x, last.x, 1e-4f);
            Assert.AreEqual(first.y, last.y, 1e-4f);
            Assert.Greater(first.y, 0f);
        }

        [Test]
        public void MiddleSlotOfOddCountIsCentred()
        {
            var middle = LobbyShowcaseLayout.Slot(1, 3, 4.5f, 14f);
            Assert.AreEqual(0f, middle.x, 1e-4f);
            Assert.AreEqual(0f, middle.y, 1e-4f);
        }
    }
}
