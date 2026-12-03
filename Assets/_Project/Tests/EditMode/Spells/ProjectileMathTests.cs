using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public class ProjectileMathTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void PositionAt_MovesAlongDirection()
        {
            var origin = new Vector3(2f, 3f, 4f);
            var position = ProjectileMath.PositionAt(origin, Vector3.forward, 25f, 0.4f);
            Assert.That(position.x, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(position.y, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(position.z, Is.EqualTo(14f).Within(Tolerance));
            Assert.That(Vector3.Distance(origin, position), Is.EqualTo(10f).Within(Tolerance));
        }

        [Test]
        public void IsExpired_AtRange()
        {
            Assert.That(ProjectileMath.IsExpired(1.59f, 25f, 40f), Is.False);
            Assert.That(ProjectileMath.IsExpired(1.6f, 25f, 40f), Is.True);
            Assert.That(ProjectileMath.IsExpired(1.61f, 25f, 40f), Is.True);
        }
    }
}
