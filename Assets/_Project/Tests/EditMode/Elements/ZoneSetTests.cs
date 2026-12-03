using System.Collections.Generic;
using BuyucuArena.Elements;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Elements
{
    public class ZoneSetTests
    {
        [Test]
        public void Add_ThenTryFindAt_InsideRadius_True_Outside_False()
        {
            var zones = new ZoneSet(rules: ElementTestRules.ZoneRules());
            int id = zones.Add(kind: 1, center: Vector3.zero, ownerClientId: 7, tick: 0);
            Assert.That(zones.TryFindAt(new Vector3(2.9f, 5f, 0f), 1, out int found), Is.True);
            Assert.That(found, Is.EqualTo(id));
            Assert.That(zones.TryFindAt(new Vector3(3.1f, 0f, 0f), 1, out _), Is.False);
            Assert.That(zones.TryFindAt(Vector3.zero, 2, out _), Is.False);
            Assert.That(zones.TryGet(id, out var state), Is.True);
            Assert.That(state.Id, Is.EqualTo(id));
            Assert.That(state.Kind, Is.EqualTo(1));
            Assert.That(state.Center, Is.EqualTo(Vector3.zero));
            Assert.That(state.Radius, Is.EqualTo(3f));
            Assert.That(state.Owner, Is.EqualTo(7));
            Assert.That(state.EndsAtTick, Is.EqualTo(240u));
        }

        [Test]
        public void Tick_PulsesEvery30Ticks_AndExpiresAt240()
        {
            var zones = new ZoneSet(rules: ElementTestRules.ZoneRules());
            var center = new Vector3(2f, 1f, 4f);
            int id = zones.Add(kind: 1, center: center, ownerClientId: 7, tick: 0);
            var pulses = new List<ZonePulse>();
            var expired = new List<int>();
            for (uint tick = 0; tick < 240; tick++)
            {
                pulses.Clear();
                expired.Clear();
                zones.Tick(tick, pulses, expired);
                bool due = tick > 0 && tick % 30 == 0;
                Assert.That(pulses.Count, Is.EqualTo(due ? 1 : 0), $"Tick {tick}");
                Assert.That(expired, Is.Empty);
                if (due)
                {
                    Assert.That(pulses[0].ZoneId, Is.EqualTo(id));
                    Assert.That(pulses[0].Center, Is.EqualTo(center));
                    Assert.That(pulses[0].Radius, Is.EqualTo(3f));
                    Assert.That(pulses[0].Owner, Is.EqualTo(7));
                    Assert.That(pulses[0].Damage, Is.EqualTo(3));
                    Assert.That(pulses[0].AppliesStatus, Is.EqualTo(StatusKind.Burning));
                }
            }
            Assert.That(zones.TryGet(id, out _), Is.True);
            pulses.Clear();
            expired.Clear();
            zones.Tick(240, pulses, expired);
            Assert.That(pulses.Count, Is.EqualTo(1), "Eighth pulse at tick 240");
            Assert.That(pulses[0].ZoneId, Is.EqualTo(id));
            Assert.That(pulses[0].Damage, Is.EqualTo(3));
            Assert.That(expired, Is.EqualTo(new[] { id }));
            Assert.That(zones.TryGet(id, out _), Is.False);
            Assert.That(zones.TryFindAt(center, 1, out _), Is.False);
            pulses.Clear();
            expired.Clear();
            zones.Tick(270, pulses, expired);
            Assert.That(pulses, Is.Empty);
            Assert.That(expired, Is.Empty);
        }

        [Test]
        public void Upgrade_StartsFreshPulsePhaseAtUpgradeTick()
        {
            var zones = new ZoneSet(ElementTestRules.ZoneRules());
            int id = zones.Add(1, Vector3.zero, 7, 0);
            var pulses = new List<ZonePulse>();
            var expired = new List<int>();
            zones.Tick(100, pulses, expired);
            pulses.Clear();
            zones.Upgrade(id, 2, 9, 1.5f, 100);
            for (uint tick = 100; tick < 130; tick++)
                zones.Tick(tick, pulses, expired);
            Assert.That(pulses, Is.Empty);
            zones.Tick(130, pulses, expired);
            Assert.That(pulses.Count, Is.EqualTo(1));
            Assert.That(pulses[0].Owner, Is.EqualTo(9));
            Assert.That(pulses[0].Damage, Is.EqualTo(6));
        }

        [Test]
        public void TryFindAt_HidesExpiredZoneBeforeTickProcessesExpiry()
        {
            var zones = new ZoneSet(ElementTestRules.ZoneRules());
            zones.Add(1, Vector3.zero, 7, 0);
            zones.Tick(239, new List<ZonePulse>(), new List<int>());
            Assert.That(zones.TryFindAt(Vector3.zero, 1, out _), Is.True);
            zones.Add(2, new Vector3(20f, 0f, 0f), 9, 240);
            Assert.That(zones.TryFindAt(Vector3.zero, 1, out _), Is.False);
        }

        [Test]
        public void Constructor_RejectsDuplicateKinds()
        {
            var rule = ElementTestRules.ZoneRules()[0];
            Assert.Throws<System.ArgumentException>(() => new ZoneSet(new[] { rule, rule }));
        }

        [TestCase(3f, 0u)]
        [TestCase(0f, 240u)]
        [TestCase(-1f, 240u)]
        [TestCase(float.NaN, 240u)]
        [TestCase(float.PositiveInfinity, 240u)]
        [TestCase(float.NegativeInfinity, 240u)]
        public void Constructor_RejectsInvalidRules(float radius, uint duration)
        {
            var rule = new ZoneRule(1, radius, duration, 3, 30, StatusKind.Burning);
            Assert.Throws<System.ArgumentException>(() => new ZoneSet(new[] { rule }));
        }

        [Test]
        public void Constructor_RejectsCombinedAppliedStatusFlags()
        {
            var rule = new ZoneRule(1, 3f, 240, 3, 30, StatusKind.Burning | StatusKind.Wet);
            Assert.Throws<System.ArgumentException>(() => new ZoneSet(new[] { rule }));
        }

        [Test]
        public void Upgrade_ChangesKindOwnerRadius_AndResetsDuration()
        {
            var zones = new ZoneSet(rules: ElementTestRules.ZoneRules());
            var center = new Vector3(2f, 0f, 4f);
            int id = zones.Add(kind: 1, center: center, ownerClientId: 7, tick: 0);
            zones.Upgrade(zoneId: id, newKind: 2, newOwner: 9, radiusMultiplier: 1.5f, tick: 100);
            Assert.That(zones.TryGet(id, out var state), Is.True);
            Assert.That(state.Id, Is.EqualTo(id));
            Assert.That(state.Kind, Is.EqualTo(2));
            Assert.That(state.Owner, Is.EqualTo(9));
            Assert.That(state.Center, Is.EqualTo(center));
            Assert.That(state.Radius, Is.EqualTo(4.5f).Within(0.0001f));
            Assert.That(state.EndsAtTick, Is.EqualTo(340u));
            Assert.That(zones.TryFindAt(center + new Vector3(4.4f, 5f, 0f), 2,
                out int found), Is.True);
            Assert.That(found, Is.EqualTo(id));
            var pulses = new List<ZonePulse>();
            var expired = new List<int>();
            zones.Tick(240, pulses, expired);
            Assert.That(expired, Is.Empty);
            Assert.That(zones.TryGet(id, out _), Is.True);
            pulses.Clear();
            zones.Tick(340, pulses, expired);
            Assert.That(expired, Is.EqualTo(new[] { id }));
            Assert.That(zones.TryGet(id, out _), Is.False);
        }

        [Test]
        public void TryFindAt_OverlappingZones_ReturnsNewestMatch()
        {
            var zones = new ZoneSet(rules: ElementTestRules.ZoneRules());
            int older = zones.Add(kind: 1, center: Vector3.zero, ownerClientId: 7, tick: 0);
            int newer = zones.Add(kind: 1, center: Vector3.zero, ownerClientId: 9, tick: 10);
            Assert.That(newer, Is.Not.EqualTo(older));
            Assert.That(zones.TryFindAt(Vector3.zero, 1, out int found), Is.True);
            Assert.That(found, Is.EqualTo(newer));
        }

        [Test]
        public void Tick_Firestorm_EmitsSixDamageAndBurning()
        {
            var zones = new ZoneSet(rules: ElementTestRules.ZoneRules());
            int id = zones.Add(kind: 2, center: Vector3.zero, ownerClientId: 9, tick: 0);
            var pulses = new List<ZonePulse>();
            zones.Tick(30, pulses, new List<int>());
            Assert.That(pulses.Count, Is.EqualTo(1));
            Assert.That(pulses[0].ZoneId, Is.EqualTo(id));
            Assert.That(pulses[0].Owner, Is.EqualTo(9));
            Assert.That(pulses[0].Damage, Is.EqualTo(6));
            Assert.That(pulses[0].AppliesStatus, Is.EqualTo(StatusKind.Burning));
        }
    }
}
