using BuyucuArena.Feedback;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    public sealed class CharacterMotionSamplerTests
    {
        private const float MoveSpeed = 6f;
        private const float Gravity = -20f;

        private CharacterMotionSampler _sampler;
        private Vector3 _position;
        private Vector3 _velocity;
        private float _time;
        private float _dt;

        [SetUp]
        public void SetUp()
        {
            _sampler = new CharacterMotionSampler(MoveSpeed);
            _position = Vector3.zero;
            _velocity = Vector3.zero;
            _time = 0f;
            _dt = 1f / 60f;
            _sampler.Push(_position, _time);
        }

        private void Step(int frames, bool grounded, bool gravity)
        {
            for (int i = 0; i < frames; i++)
            {
                if (gravity) _velocity.y += Gravity * _dt;
                _position += _velocity * _dt;
                _time += _dt;
                _sampler.Grounded = grounded;
                _sampler.Push(_position, _time);
            }
        }

        [Test]
        public void PlanarSpeed_FromSamples()
        {
            var sampler = new CharacterMotionSampler(MoveSpeed);
            sampler.Push(new Vector3(0f, 0f, 0f), 0f);
            sampler.Push(new Vector3(2f, 0f, 0f), 0.5f);
            Assert.That(sampler.PlanarSpeed, Is.EqualTo(4f).Within(1e-4f));
            Assert.That(sampler.VerticalSpeed, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void DoubleJump_DetectedOnAirborneUpwardSpike()
        {
            _velocity = new Vector3(0f, 2f, 0f);
            Step(18, grounded: false, gravity: true);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False);

            _velocity.y = 6.32f;
            Step(1, grounded: false, gravity: false);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.True);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False, "An event is consumed once.");

            Step(30, grounded: false, gravity: true);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False, "Falling after the jump is not another jump.");
        }

        [Test]
        public void DoubleJump_NotOnGroundJump()
        {
            Step(10, grounded: true, gravity: false);
            _velocity.y = 6.93f;
            Step(2, grounded: true, gravity: true);
            Step(40, grounded: false, gravity: true);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False);

            // Landing stops the fall abruptly; that is not an upward jump either.
            _velocity = Vector3.zero;
            Step(5, grounded: false, gravity: false);
            Step(5, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False);
        }

        [Test]
        public void DoubleJump_DetectedWhenPressedShortlyAfterGroundJump()
        {
            Step(10, grounded: true, gravity: false);
            _velocity.y = 6.93f;
            // Remote ground probes lag takeoff by a couple of frames; 6 frames = 0.1 s after launch.
            Step(2, grounded: true, gravity: true);
            Step(4, grounded: false, gravity: true);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False);

            _velocity.y = 6.32f;
            Step(1, grounded: false, gravity: false);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.True);
        }

        [Test]
        public void Dodge_DetectedOnPlanarSpike()
        {
            _velocity = new Vector3(MoveSpeed, 0f, 0f);
            Step(20, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDodge(), Is.False);

            _velocity = new Vector3(MoveSpeed * CharacterMotionSampler.DodgeSpeedFactor + 1f, 0f, 0f);
            Step(4, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDodge(), Is.True);
            Assert.That(_sampler.ConsumeDodge(), Is.False);

            Step(6, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDodge(), Is.False, "One burst is one dodge.");

            _velocity = new Vector3(MoveSpeed, 0f, 0f);
            Step(10, grounded: true, gravity: false);
            _velocity = new Vector3(25f, 0f, 0f);
            Step(4, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDodge(), Is.True, "Slowing down re-arms the next dodge.");
        }

        [Test]
        public void NoiseBelowThreshold_NoEvents()
        {
            var random = new System.Random(7);
            for (int i = 0; i < 300; i++)
            {
                float jitter = (float)(random.NextDouble() * 2.0 - 1.0);
                _velocity = new Vector3(MoveSpeed + jitter, (float)(random.NextDouble() - 0.5) * 0.6f, jitter * 0.5f);
                Step(1, grounded: i % 50 < 25, gravity: false);
            }

            // A single-frame hitch above the dodge speed is not a dodge.
            _velocity = new Vector3(MoveSpeed * 2.2f, 0f, 0f);
            Step(1, grounded: true, gravity: false);
            _velocity = new Vector3(MoveSpeed, 0f, 0f);
            Step(5, grounded: true, gravity: false);

            Assert.That(_sampler.ConsumeDoubleJump(), Is.False);
            Assert.That(_sampler.ConsumeDodge(), Is.False);
            Assert.That(_sampler.PlanarSpeed, Is.EqualTo(MoveSpeed).Within(1.5f));
        }

        [Test]
        public void NoiseBelowThreshold_At30Fps_NoEvents()
        {
            _dt = 1f / 30f;
            var random = new System.Random(11);
            for (int i = 0; i < 150; i++)
            {
                float jitter = (float)(random.NextDouble() * 2.0 - 1.0);
                _velocity = new Vector3(MoveSpeed + jitter, (float)(random.NextDouble() - 0.5) * 0.6f, jitter * 0.5f);
                Step(1, grounded: i % 25 < 12, gravity: false);
            }

            _velocity = new Vector3(MoveSpeed * 2.2f, 0f, 0f);
            Step(1, grounded: true, gravity: false);
            _velocity = new Vector3(MoveSpeed, 0f, 0f);
            Step(3, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDoubleJump(), Is.False);
            Assert.That(_sampler.ConsumeDodge(), Is.False, "A one-frame hitch at 30 fps is not a dodge.");

            _velocity = new Vector3(25f, 0f, 0f);
            Step(1, grounded: true, gravity: false);
            Assert.That(_sampler.ConsumeDodge(), Is.True, "A real dodge covers enough distance in one 30 fps frame.");
        }

        [Test]
        public void Teleport_ResetsWithoutEvents()
        {
            _velocity = new Vector3(MoveSpeed, 0f, 0f);
            Step(10, grounded: true, gravity: false);
            _sampler.Push(_position + new Vector3(30f, 0f, 0f), _time + _dt);
            Assert.That(_sampler.ConsumeDodge(), Is.False);
            Assert.That(_sampler.PlanarSpeed, Is.EqualTo(0f));
        }
    }
}
