using BuyucuArena.Movement;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Movement
{
    public class DashTreeEditTests
    {
        [TestCase(72u, 54u)]
        [TestCase(54u, 72u)]
        public void CooldownEditsPreserveSpentChargesAndBoundNextRecharge(uint before, uint after)
        {
            for (int charges = 1; charges <= 3; charges++)
            for (int spent = 0; spent <= charges; spent++)
            for (uint elapsed = 0; elapsed < before * 3; elapsed++)
            {
                var clock = new DashChargeClock();
                for (int i = 0; i < spent; i++) Assert.IsTrue(clock.TrySpend(100, charges, before));
                uint tick = 100 + elapsed;
                int available = clock.Available(tick, charges, before);
                DashState.ReconfigureClock(ref clock, tick, charges, before, charges, after);
                Assert.That(clock.Available(tick, charges, after), Is.EqualTo(available));
                Assert.That(clock.NextChargeTicks(tick, charges, after), Is.LessThanOrEqualTo(after));
                DashState.ReconfigureClock(ref clock, tick, charges, after, charges, before);
                Assert.That(clock.Available(tick, charges, before), Is.EqualTo(available));
            }
        }

        [Test]
        public void RemovingAndRetakingThirdChargeNeverRefunds_AndNeverStarves()
        {
            for (int spent = 0; spent <= 3; spent++)
            for (uint elapsed = 0; elapsed < 216; elapsed++)
            {
                var clock = new DashChargeClock();
                for (int i = 0; i < spent; i++) clock.TrySpend(0, 3, 72);
                int available = clock.Available(elapsed, 3, 72);
                for (int edit = 0; edit < 100; edit++)
                {
                    DashState.ReconfigureClock(ref clock, elapsed, 3, 72, 2, 54);
                    Assert.That(clock.NextChargeTicks(elapsed, 2, 54), Is.LessThanOrEqualTo(54));
                    DashState.ReconfigureClock(ref clock, elapsed, 2, 54, 3, 72);
                    Assert.That(clock.Available(elapsed, 3, 72), Is.LessThanOrEqualTo(available));
                    Assert.That(clock.NextChargeTicks(elapsed, 3, 72), Is.LessThanOrEqualTo(72));
                }
                Assert.That(clock.Available(elapsed + 72, 3, 72), Is.GreaterThanOrEqualTo(1));
            }
        }

        [Test]
        public void AddedCapacityStartsEmpty_AndClockOffsetsIncludingWrapAgree()
        {
            var predicted = new DashChargeClock();
            var server = new DashChargeClock();
            uint p = uint.MaxValue - 10, s = 900;
            predicted.TrySpend(p, 2, 72);
            server.TrySpend(s, 2, 72);
            p = unchecked(p + 20); s += 20;
            DashState.ReconfigureClock(ref predicted, p, 2, 72, 3, 54);
            DashState.ReconfigureClock(ref server, s, 2, 72, 3, 54);
            Assert.That(predicted.Available(p, 3, 54), Is.EqualTo(1));
            for (uint i = 0; i <= 162; i++)
            {
                Assert.That(predicted.Available(unchecked(p + i), 3, 54), Is.EqualTo(server.Available(s + i, 3, 54)));
                Assert.That(predicted.NextChargeTicks(unchecked(p + i), 3, 54), Is.EqualTo(server.NextChargeTicks(s + i, 3, 54)));
            }
        }

        [Test]
        public void ServerToleranceDebtSurvivesEdit_AndRepeatedConfigurationIsIdempotent()
        {
            var clock = new DashChargeClock();
            Assert.IsTrue(clock.TrySpend(0, 2, 72));
            Assert.IsTrue(clock.TrySpend(0, 2, 72));
            Assert.IsTrue(clock.TrySpend(69, 2, 72, 3));
            DashState.ReconfigureClock(ref clock, 69, 2, 72, 3, 54);
            Assert.That(clock.Available(69, 3, 54), Is.Zero);
            Assert.That(clock.NextChargeTicks(69, 3, 54), Is.LessThanOrEqualTo(54));
            var snapshot = clock;
            for (int i = 0; i < 100; i++)
                DashState.ReconfigureClock(ref clock, 69, 3, 54, 3, 54);
            Assert.That(clock, Is.EqualTo(snapshot));
        }

        [Test]
        public void EditDuringDashPreservesDistance_AndRestoredSnapshotReplaysIdentically()
        {
            var definition = ScriptableObject.CreateInstance<DashDefinition>();
            try
            {
                definition.Distance = 3.5f;
                definition.DurationSeconds = 0.2f;
                definition.CooldownSeconds = 2.4f;
                definition.Charges = 2;
                const float delta = 1f / 30;
                var state = new DashState();
                state.BeginTick(true, 4);
                Assert.IsTrue(state.TryStart(Vector3.forward, definition, delta));
                float distance = state.Velocity(definition, Vector3.zero, delta).magnitude * delta;
                state.FinishTick();
                uint remaining = state.RemainingTicks;
                DashState.ReconfigureClock(ref state.Clock, state.SimulationTick, 2, 72, 3, 54);
                Assert.That(state.RemainingTicks, Is.EqualTo(remaining));
                var replay = state; // motor reconcile copies the entire DashState and effective settings.
                while (state.RemainingTicks > 0)
                {
                    state.BeginTick(false, 4); replay.BeginTick(false, 4);
                    var velocity = state.Velocity(definition, Vector3.zero, delta);
                    Assert.That(replay.Velocity(definition, Vector3.zero, delta), Is.EqualTo(velocity));
                    distance += velocity.magnitude * delta;
                    Assert.That(replay.FinishTick(), Is.EqualTo(state.FinishTick()));
                    Assert.That(replay, Is.EqualTo(state));
                }
                Assert.That(distance, Is.EqualTo(3.5f).Within(0.001f));
                Assert.That(state.Clock.Available(state.SimulationTick, 3, 54), Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(definition); }
        }
    }
}
