using System.Reflection;
using BuyucuArena.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Tests
{
    public sealed class PlayerInputReaderTests
    {
        private readonly object _menu = new();
        private readonly object _settings = new();
        private GameObject _player;
        private PlayerInputReader _reader;

        [SetUp]
        public void SetUp()
        {
            // Keep inactive: exercise the public input buffer contract without devices or an action asset.
            _player = new GameObject("InputReaderTest");
            _player.SetActive(false);
            _reader = _player.AddComponent<PlayerInputReader>();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerInputReader.SetBlocked(_menu, false);
            PlayerInputReader.SetBlocked(_settings, false);
            PlayerInputReader.TreeOpen = false;
            Object.DestroyImmediate(_player);
        }

        [Test]
        public void OverlappingOwners_RequireBothReleases_AndRepeatedBlockIsIdempotent()
        {
            PlayerInputReader.SetBlocked(_menu, true);
            PlayerInputReader.SetBlocked(_menu, true);
            PlayerInputReader.SetBlocked(_settings, true);
            PlayerInputReader.SetBlocked(_menu, false);
            Assert.That(PlayerInputReader.AnyLocalBlock, Is.True);
            Assert.That(_reader.Move, Is.EqualTo(Vector2.zero));
            Assert.That(_reader.Look, Is.EqualTo(Vector2.zero));
            PlayerInputReader.SetBlocked(_settings, false);
            Assert.That(PlayerInputReader.AnyLocalBlock, Is.False);
        }

        [Test]
        public void BlockedPresses_AreDiscardedByEveryConsumer_AndDoNotReplayOnRelease()
        {
            PlayerInputReader.SetBlocked(_menu, true);
            QueueEveryPress();
            AssertNoPress();
            PlayerInputReader.SetBlocked(_menu, false);
            AssertNoPress();
            QueueEveryPress();
            AssertEveryPress();
            AssertNoPress();
        }

        [Test]
        public void BlockOpenedAndClosedBetweenReads_DiscardsPreviouslyQueuedPresses()
        {
            QueueEveryPress();
            PlayerInputReader.SetBlocked(_menu, true);
            PlayerInputReader.SetBlocked(_menu, false);
            AssertNoPress();
            QueueEveryPress();
            AssertEveryPress();
        }

        [Test]
        public void ConsumeJumpPressed_BlockedAndReplayRules()
        {
            QueueEveryPress();
            PlayerInputReader.SetBlocked(_menu, true);
            Assert.That(_reader.ConsumeJumpPressed(), Is.False);
            QueueEveryPress();
            PlayerInputReader.SetBlocked(_menu, false);
            Assert.That(_reader.ConsumeJumpPressed(), Is.False);
            QueueEveryPress();
            Assert.That(_reader.ConsumeJumpPressed(), Is.True);
            Assert.That(_reader.ConsumeJumpPressed(), Is.False);
            QueueEveryPress();
            PlayerInputReader.SetBlocked(_menu, true);
            PlayerInputReader.SetBlocked(_menu, false);
            Assert.That(_reader.ConsumeJumpPressed(), Is.False);
        }

        [Test]
        public void TreeBlocksAimAndAllSixCasts_ButPreservesJumpAndDodge()
        {
            QueueEveryPress();
            PlayerInputReader.TreeOpen = true;
            Assert.That(_reader.Look, Is.EqualTo(Vector2.zero));
            Assert.That(PlayerInputReader.AnyLocalBlock, Is.False);
            Assert.That(_reader.ConsumeJumpPressed(), Is.True);
            Assert.That(_reader.ConsumeDodgePressed(), Is.True);
            for (int slot = 0; slot < 6; slot++) Assert.That(_reader.ConsumeCastPressed(slot), Is.False);
            PlayerInputReader.TreeOpen = false;
            for (int slot = 0; slot < 6; slot++) Assert.That(_reader.ConsumeCastPressed(slot), Is.False);
        }

        [Test]
        public void TreeOpenedAndClosedBetweenTicks_DiscardsCastBuffer()
        {
            QueueEveryPress();
            PlayerInputReader.TreeOpen = true;
            PlayerInputReader.TreeOpen = false;
            for (int slot = 0; slot < 6; slot++) Assert.That(_reader.ConsumeCastPressed(slot), Is.False);
            Assert.That(_reader.ConsumeJumpPressed(), Is.True);
            Assert.That(_reader.ConsumeDodgePressed(), Is.True);
        }

        [Test]
        public void ToggleTree_IsConsumableWhileTreeOpen_AndBlockedByMenus()
        {
            PlayerInputReader.TreeOpen = true;
            var callback = typeof(PlayerInputReader).GetMethod("QueueToggleTree", BindingFlags.NonPublic | BindingFlags.Instance);
            callback.Invoke(_reader, new object[] { null });
            Assert.That(_reader.ConsumeToggleTreePressed(), Is.True);
            Assert.That(_reader.ConsumeToggleTreePressed(), Is.False);
            PlayerInputReader.SetBlocked(_menu, true);
            callback.Invoke(_reader, new object[] { null });
            Assert.That(_reader.ConsumeToggleTreePressed(), Is.False);
        }

        [TestCase("CastR", "<Keyboard>/r", "QueueCastR", 5)]
        [TestCase("CastE", "<Keyboard>/e", "QueueCastE", 3)]
        [TestCase("CastF", "<Keyboard>/f", "QueueCastF", 4)]
        public void NamedCastActions_MatchBindingsAndSlots(string actionName, string binding, string callback, int slot)
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/PlayerControls.inputactions");
            Assert.That(asset, Is.Not.Null);
            var action = asset.FindActionMap("Player", true).FindAction(actionName, true);
            Assert.That(action.bindings.Count, Is.EqualTo(1));
            Assert.That(action.bindings[0].path, Is.EqualTo(binding));
            typeof(PlayerInputReader).GetMethod(callback, BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(_reader, new object[] { null });
            for (int candidate = 0; candidate < 6; candidate++)
                Assert.That(_reader.ConsumeCastPressed(candidate), Is.EqualTo(candidate == slot));
        }

        private void QueueEveryPress()
        {
            // Invoke the action callbacks without taking ownership of global InputSystem devices.
            foreach (string callback in new[] { "QueueJump", "QueueDodge", "QueueCast0", "QueueCast1", "QueueCast2", "QueueCastR", "QueueCastE", "QueueCastF" })
                typeof(PlayerInputReader).GetMethod(callback, BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(_reader, new object[] { null });
        }

        private void AssertNoPress()
        {
            Assert.That(_reader.ConsumeJumpPressed(), Is.False);
            Assert.That(_reader.ConsumeDodgePressed(), Is.False);
            for (int slot = 0; slot < 6; slot++)
                Assert.That(_reader.ConsumeCastPressed(slot), Is.False);
        }

        private void AssertEveryPress()
        {
            Assert.That(_reader.ConsumeJumpPressed(), Is.True);
            Assert.That(_reader.ConsumeDodgePressed(), Is.True);
            for (int slot = 0; slot < 6; slot++)
                Assert.That(_reader.ConsumeCastPressed(slot), Is.True);
        }
    }
}
