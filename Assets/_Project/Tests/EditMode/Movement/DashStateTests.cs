using BuyucuArena.Common;
using BuyucuArena.Movement;
using BuyucuArena.Player;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Tests.Movement
{
    public class DashStateTests
    {
        private DashDefinition _definition;
        [SetUp] public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<DashDefinition>();
            _definition.Distance = 3.5f;
            _definition.DurationSeconds = 0.2f;
            _definition.CooldownSeconds = 2.4f;
            _definition.Charges = 2;
        }
        [TearDown] public void TearDown() => Object.DestroyImmediate(_definition);

        private static uint Buffer(float delta) => (uint)Mathf.FloorToInt(0.15f / delta + 0.0001f);

        [TestCase(30)] [TestCase(60)]
        public void EveryClassTravelsExactDistance_AndCompletesOnce(int rate)
        {
            float delta = 1f / rate;
            float[] distances = { 5f, 7.5f, 4.5f, 3.5f, 3.5f };
            float[] durations = { 0.2f, 0.4f, 0f, 0.2f, 0.25f };
            for (int kit = 0; kit < 5; kit++)
            {
                _definition.Distance = distances[kit];
                _definition.DurationSeconds = durations[kit];
                _definition.Kind = kit == 2 ? DashKind.Blink : kit == 1 ? DashKind.Slide : DashKind.Dash;
                var state = new DashState();
                state.BeginTick(true, Buffer(delta));
                Assert.That(state.TryStart(Vector3.forward, _definition, delta), Is.True);
                float travelled = 0f;
                int completions = 0;
                for (int i = 0; i < rate; i++)
                {
                    travelled += state.Velocity(_definition, Vector3.zero, delta).magnitude * delta;
                    if (state.FinishTick()) completions++;
                    state.BeginTick(false, Buffer(delta));
                }
                Assert.That(travelled, Is.EqualTo(distances[kit]).Within(0.001f), $"Kit {kit}, {rate} Hz");
                Assert.That(completions, Is.EqualTo(1));
            }
        }

        [TestCase(0f)] [TestCase(90f)]
        public void SteeringIsBoundedAndPreservesSpeed(float steer)
        {
            const float delta = 1f / 30f;
            _definition.SteerDegreesPerSecond = steer;
            var state = new DashState();
            state.BeginTick(true, Buffer(delta));
            state.TryStart(Vector3.forward, _definition, delta);
            while (state.RemainingTicks > 0)
            {
                Vector3 before = state.Direction;
                Vector3 velocity = state.Velocity(_definition, Vector3.right, delta);
                Assert.That(Vector3.Angle(before, state.Direction), Is.LessThanOrEqualTo(steer * delta + 0.001f));
                Assert.That(velocity.magnitude, Is.EqualTo(_definition.Distance / (_definition.DurationTicks(delta) * delta)).Within(0.0001f));
                state.FinishTick();
                state.BeginTick(false, Buffer(delta));
            }
        }

        [TestCase(30)] [TestCase(60)]
        public void PressDuringDashStartsOnFirstFreeTick(int rate)
        {
            float delta = 1f / rate;
            var state = new DashState();
            state.BeginTick(true, Buffer(delta));
            state.TryStart(Vector3.forward, _definition, delta);
            while (state.RemainingTicks > 0)
            {
                state.BeginTick(state.RemainingTicks == 2, Buffer(delta));
                Assert.That(state.TryStart(Vector3.right, _definition, delta), Is.False);
                state.FinishTick();
            }
            state.BeginTick(false, Buffer(delta));
            Assert.That(state.TryStart(Vector3.right, _definition, delta), Is.True);
        }

        [TestCase(30)] [TestCase(60)]
        public void CooldownBufferExpiresAfterPointOneFiveSeconds(int rate)
        {
            float delta = 1f / rate;
            _definition.Charges = 1;
            var state = new DashState();
            state.BeginTick(true, Buffer(delta));
            state.TryStart(Vector3.forward, _definition, delta);
            state.Cancel();
            uint ready = state.Clock.FullAtTick;
            while (state.SimulationTick < ready - 2) state.BeginTick(false, Buffer(delta));
            state.BeginTick(true, Buffer(delta));
            Assert.That(state.TryStart(Vector3.forward, _definition, delta), Is.False);
            state.BeginTick(false, Buffer(delta));
            Assert.That(state.TryStart(Vector3.forward, _definition, delta), Is.True);
            state.Cancel();
            state.BeginTick(true, Buffer(delta));
            for (int i = 0; i <= Buffer(delta); i++) state.BeginTick(false, Buffer(delta));
            Assert.That(state.BufferTicks, Is.Zero);
            while (state.SimulationTick < state.Clock.FullAtTick) state.BeginTick(false, Buffer(delta));
            Assert.That(state.TryStart(Vector3.forward, _definition, delta), Is.False);
        }

        [Test]
        public void CancelClearsBufferAndCompletionWithoutRefund_AndSnapshotRestoresAllState()
        {
            const float delta = 1f / 30f;
            var state = new DashState();
            state.BeginTick(true, Buffer(delta));
            state.TryStart(Vector3.forward, _definition, delta);
            state.FinishTick();
            state.BeginTick(true, Buffer(delta));
            DashState snapshot = state;
            DashState replay = snapshot;
            for (int i = 0; i < 10; i++)
            {
                Assert.That(replay.Velocity(_definition, Vector3.right, delta), Is.EqualTo(state.Velocity(_definition, Vector3.right, delta)));
                Assert.That(replay.FinishTick(), Is.EqualTo(state.FinishTick()));
                state.BeginTick(false, Buffer(delta));
                replay.BeginTick(false, Buffer(delta));
                Assert.That(replay, Is.EqualTo(state));
            }
            state = snapshot;
            state.Cancel();
            Assert.That(state.Clock, Is.EqualTo(snapshot.Clock));
            Assert.That(state.BufferTicks, Is.Zero);
            for (int i = 0; i < 20; i++)
            {
                state.BeginTick(false, Buffer(delta));
                Assert.That(state.TryStart(Vector3.forward, _definition, delta), Is.False);
                Assert.That(state.FinishTick(), Is.False);
            }
        }

        [Test]
        public void ToleranceUsesSecondsAtBothTickRates()
        {
            Assert.That(TickMath.SecondsToTicks(0.1f, 1f / 30f), Is.EqualTo(3));
            Assert.That(TickMath.SecondsToTicks(0.1f, 1f / 60f), Is.EqualTo(6));
        }

        [Test]
        public void ClearedBufferNeverStartsADash_AndKeepsTheCharge()
        {
            // A jump on the same tick clears the press, so the dash cannot erase the launch a tick later.
            var state = new DashState();
            state.BeginTick(true, 4);
            state.ClearBuffer();
            for (int i = 0; i < 6; i++)
            {
                Assert.IsFalse(state.CanStart(1, 60));
                state.BeginTick(false, 4);
            }
            Assert.AreEqual(1, state.Clock.Available(state.SimulationTick, 1, 60));
        }
    }

    // Real physics queries, without spawning FishNet or running a scene. The conductor
    // runs these in Unity; reflection keeps the blink implementation private to the motor.
    public class DashBlinkTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<GameObject> _objects = new();
        private NetworkPlayerMotor _motor;
        private CharacterController _controller;
        private readonly Vector3 _origin = new(2000f, 1000f, 2000f);

        [SetUp]
        public void SetUp()
        {
            var player = new GameObject("Blink test player");
            _objects.Add(player);
            player.SetActive(false);
            player.transform.position = _origin;
            _controller = player.AddComponent<CharacterController>();
            _controller.height = 2f;
            _controller.radius = 0.4f;
            _controller.center = Vector3.up;
            _controller.stepOffset = 0.3f;
            var input = player.AddComponent<PlayerInputReader>();
            typeof(PlayerInputReader).GetField("actions", Private).SetValue(input,
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/PlayerControls.inputactions"));
            _motor = player.AddComponent<NetworkPlayerMotor>();
            typeof(NetworkPlayerMotor).GetField("_controller", Private).SetValue(_motor, _controller);
            player.SetActive(true);
            typeof(NetworkPlayerMotor).GetMethod("PrepareBlinkProbe", Private).Invoke(_motor, null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects) Object.DestroyImmediate(go);
            _objects.Clear();
        }

        private BoxCollider Box(Vector3 center, Vector3 size, bool trigger = false)
        {
            var go = new GameObject("Blink solid");
            _objects.Add(go);
            go.transform.position = _origin + center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = trigger;
            return box;
        }

        private Vector3 Blink(Vector3 direction, bool grounded = false)
        {
            Physics.SyncTransforms();
            typeof(NetworkPlayerMotor).GetField("_grounded", Private).SetValue(_motor, grounded);
            return (Vector3)typeof(NetworkPlayerMotor).GetMethod("BlinkDestination", Private)
                .Invoke(_motor, new object[] { _origin, direction, 4.5f });
        }

        [Test]
        public void OwnCollidersAndTriggersDoNotShortenBlink_AndReplayIsIdentical()
        {
            var child = new GameObject("Own collider");
            child.transform.SetParent(_motor.transform, false);
            child.AddComponent<BoxCollider>().size = Vector3.one * 3f;
            Box(new Vector3(0, 1, 2), Vector3.one, true);
            Vector3 end = Blink(Vector3.forward);
            Assert.That(end.z - _origin.z, Is.EqualTo(4.5f).Within(0.001f));
            Assert.That(Blink(Vector3.forward), Is.EqualTo(end));
        }

        [TestCase(2f)] [TestCase(0.9f)]
        public void WallOrInitialWallContactNeverAllowsTunnelling(float wallCenter)
        {
            Box(new Vector3(0, 1, wallCenter), new Vector3(10, 4, 1));
            Vector3 end = Blink(Vector3.forward);
            Assert.That(end.z - _origin.z, Is.LessThanOrEqualTo(wallCenter - 0.5f - _controller.radius + 0.001f));
            Assert.That(end.z, Is.GreaterThanOrEqualTo(_origin.z));
            Assert.That(Blink(Vector3.back).z - _origin.z, Is.EqualTo(-4.5f).Within(0.001f));
        }

        [Test]
        public void CornerAndCrateSizedObstacleStopBeforeTheFirstSolid()
        {
            Box(new Vector3(0, 1, 2), new Vector3(5, 2, 1));
            Box(new Vector3(2, 1, 0), new Vector3(1, 2, 5));
            Vector3 end = Blink(new Vector3(1, 0, 1).normalized);
            Assert.That(end.x - _origin.x, Is.LessThan(1.2f));
            Assert.That(end.z - _origin.z, Is.LessThan(1.2f));
        }

        [Test]
        public void LowStepIsTraversed()
        {
            Box(new Vector3(0, -0.5f, 0), new Vector3(20, 1, 20));
            Box(new Vector3(0, 0.1f, 2), new Vector3(4, 0.2f, 1));
            Assert.That(Blink(Vector3.forward, true).z - _origin.z, Is.EqualTo(4.5f).Within(0.001f));
            // The backward path has no step or obstacle.
            Assert.That(Blink(Vector3.back, true).y, Is.EqualTo(_origin.y).Within(0.001f));
        }

        [Test]
        public void BlinkOffLedgeKeepsHeightAndFullDistance()
        {
            Box(new Vector3(0, -0.5f, 0), new Vector3(2, 1, 2));
            Vector3 end = Blink(Vector3.forward, true);
            Assert.That(end.z - _origin.z, Is.EqualTo(4.5f).Within(0.001f));
            Assert.That(end.y, Is.EqualTo(_origin.y).Within(0.001f));
        }
    }
}
