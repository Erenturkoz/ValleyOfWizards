using BuyucuArena.Feedback;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    public sealed class DashVisualMathTests
    {
        [Test]
        public void Heading_IsTheFlatDirectionOfTheFirstStep()
        {
            var heading = DashVisualMath.Heading(new Vector3(1f, 0f, 1f), new Vector3(1f, 0.4f, 3f), Vector3.right);
            Assert.That(heading.x, Is.Zero.Within(1e-5f));
            Assert.That(heading.y, Is.Zero);
            Assert.That(heading.z, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void BlockedFirstStep_FallsBackToTheBodyForward()
        {
            var heading = DashVisualMath.Heading(Vector3.zero, Vector3.zero, new Vector3(0f, 0.5f, -2f));
            Assert.That(Vector3.Distance(heading, Vector3.back), Is.LessThan(1e-5f));
        }

        [Test]
        public void StraightUpBody_FallsBackToWorldForward()
        {
            var heading = DashVisualMath.Heading(Vector3.zero, Vector3.up * 0.0001f, Vector3.up);
            Assert.That(Vector3.Distance(heading, Vector3.forward), Is.LessThan(1e-5f));
        }

        [Test]
        public void Along_IsTheFlatDistanceTravelledOnTheHeading()
        {
            Assert.That(DashVisualMath.Along(new Vector3(0.5f, 9f, 3f), Vector3.zero, Vector3.forward), Is.EqualTo(3f).Within(1e-5f));
            Assert.That(DashVisualMath.Along(new Vector3(0f, 0f, -1f), Vector3.zero, Vector3.forward), Is.EqualTo(-1f).Within(1e-5f));
        }

        [Test]
        public void Blink_GraphicsStillAtTheStart_HasNotArrived_EvenWhenTheRootHasNotMovedEither()
        {
            // Pure client: event received, body root and graphics both still at the start point.
            var from = new Vector3(1f, 0f, 1f);
            Assert.That(DashVisualMath.BodyArrived(from, from, Vector3.forward, 4.5f, 0.5f), Is.False);
            Assert.That(DashVisualMath.BodyArrived(from + Vector3.forward * 3f, from, Vector3.forward, 4.5f, 0.5f), Is.False);
            Assert.That(DashVisualMath.BodyArrived(from + Vector3.forward * 4.2f, from, Vector3.forward, 4.5f, 0.5f), Is.True);
        }

        [Test]
        public void BlockedBlink_CountsAsArrivedAtOnce() =>
            Assert.That(DashVisualMath.BodyArrived(Vector3.zero, Vector3.zero, Vector3.forward, 0f, 0.5f), Is.True);

        [Test]
        public void Blink_BodyStaysHiddenForTheMinimumEvenIfAlreadyArrived()
        {
            Assert.That(DashVisualMath.BodyMayReturn(0.05f, 0.1f, 0.6f, true), Is.False);
            Assert.That(DashVisualMath.BodyMayReturn(0.1f, 0.1f, 0.6f, true), Is.True);
        }

        [Test]
        public void Blink_BodyWaitsForArrival_ButNeverPastTheCap()
        {
            Assert.That(DashVisualMath.BodyMayReturn(0.3f, 0.1f, 0.6f, false), Is.False);
            Assert.That(DashVisualMath.BodyMayReturn(0.59f, 0.1f, 0.6f, false), Is.False);
            Assert.That(DashVisualMath.BodyMayReturn(0.6f, 0.1f, 0.6f, false), Is.True);
        }

        [Test]
        public void RemoteDashLook_WaitsForTheBodyToMove_ThenTimesOut()
        {
            var gate = DashStartGate.Armed();
            Assert.That(gate.ShouldStart(0.1f, 0f), Is.False);
            Assert.That(gate.ShouldStart(0.1f, 0.19f), Is.False);
            Assert.That(gate.ShouldStart(0.1f, 0.25f), Is.True);

            gate = DashStartGate.Armed();
            Assert.That(gate.ShouldStart(0.49f, -1f), Is.False);
            Assert.That(gate.ShouldStart(0.5f, -1f), Is.True);
        }

        [Test]
        public void RemoteDashLook_RunningIntoTheDash_StartsPastTheStartPoint()
        {
            var gate = DashStartGate.Armed();
            Assert.That(gate.ShouldStart(0.0f, -1.5f), Is.False);
            Assert.That(gate.ShouldStart(0.1f, -0.5f), Is.False, "Still running towards the start point");
            Assert.That(gate.ShouldStart(0.2f, 0.1f), Is.False);
            Assert.That(gate.ShouldStart(0.25f, 0.5f), Is.True);
        }

        [Test]
        public void RemoteDashLook_DashingBackOrAgainstAKnockback_WaitsForTheTurn()
        {
            var gate = DashStartGate.Armed();
            Assert.That(gate.ShouldStart(0.0f, 1.8f), Is.False, "The lagging body is still ahead of the start point");
            Assert.That(gate.ShouldStart(0.1f, 1.0f), Is.False);
            Assert.That(gate.ShouldStart(0.2f, 0.1f), Is.False);
            Assert.That(gate.ShouldStart(0.25f, 0.2f), Is.False);
            Assert.That(gate.ShouldStart(0.3f, 0.6f), Is.True);
        }

        [Test]
        public void ArcOffset_IsDeterministicAndBounded()
        {
            for (int i = 0; i < 64; i++)
            {
                float a = DashVisualMath.ArcOffset(7, i, 0);
                Assert.That(a, Is.InRange(-1f, 1f));
                Assert.That(DashVisualMath.ArcOffset(7, i, 0), Is.EqualTo(a));
            }
            Assert.That(DashVisualMath.ArcOffset(7, 3, 0), Is.Not.EqualTo(DashVisualMath.ArcOffset(8, 3, 0)));
        }

        [Test]
        public void ArcKeepsItsEndsOnTheLine()
        {
            var go = new GameObject("arc");
            try
            {
                var line = go.AddComponent<LineRenderer>();
                DashVisuals.PlaceArc(line, 4.5f, 11);
                Assert.That(line.positionCount, Is.EqualTo(DashVisuals.ArcPoints));
                Assert.That(line.GetPosition(0).x, Is.Zero.Within(1e-5f));
                Assert.That(line.GetPosition(0).z, Is.Zero.Within(1e-5f));
                Assert.That(line.GetPosition(DashVisuals.ArcPoints - 1).z, Is.EqualTo(4.5f).Within(1e-4f));
                Assert.That(line.GetPosition(DashVisuals.ArcPoints - 1).x, Is.Zero.Within(1e-4f));
                Assert.That(line.useWorldSpace, Is.False);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
