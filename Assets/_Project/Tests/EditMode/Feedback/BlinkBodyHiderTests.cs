using BuyucuArena.Feedback;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    public sealed class BlinkBodyHiderTests
    {
        private GameObject _root;
        private Transform _graphics;
        private MeshRenderer _body, _hat;
        private BlinkBodyHider _hider;
        private static readonly Vector3 From = new(0f, 0f, 0f);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Player");
            _graphics = new GameObject("Graphics").transform;
            _graphics.SetParent(_root.transform, false);
            var model = new GameObject("Model").transform;
            model.SetParent(_graphics, false);
            _body = Mesh("Body", model);
            _hat = Mesh("Hat", model);
            _hider = new BlinkBodyHider();
        }

        [TearDown]
        public void TearDown()
        {
            _hider.RestoreAll();
            if (_root != null) Object.DestroyImmediate(_root);
        }

        private static MeshRenderer Mesh(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            return go.AddComponent<MeshRenderer>();
        }

        private void Hide(float now, float distance = 4.5f) =>
            _hider.Hide(_root.transform, _graphics, From, Vector3.forward, distance, now);

        [Test]
        public void BodyIsDisabledWhileHidden_AndOnlyThoseRenderersComeBack()
        {
            _hat.enabled = false;
            Hide(0f);
            Assert.That(_body.enabled, Is.False);
            _graphics.position = Vector3.forward * 4.5f;
            _hider.Tick(0.2f);
            Assert.That(_body.enabled, Is.True);
            Assert.That(_hat.enabled, Is.False, "a renderer that was off before the blink stays off");
            Assert.That(_hider.HiddenCount, Is.Zero);
        }

        [Test]
        public void BodyStaysHiddenWhileTheGraphicsStillSitAtTheStart_UntilTheCap()
        {
            Hide(0f);
            _hider.Tick(0.3f);
            Assert.That(_body.enabled, Is.False, "graphics have not left the start");
            _hider.Tick(0.6f);
            Assert.That(_body.enabled, Is.True, "safety cap");
        }

        [Test]
        public void BlockedBlink_ShowsAtTheMinimumTime()
        {
            Hide(0f, distance: 0f);
            _hider.Tick(0.05f);
            Assert.That(_body.enabled, Is.False);
            _hider.Tick(0.1f);
            Assert.That(_body.enabled, Is.True);
        }

        [Test]
        public void TwoBlinksInARow_RestoreEverythingOnce()
        {
            Hide(0f);
            Hide(0.05f);
            Assert.That(_hider.HiddenCount, Is.EqualTo(1));
            _graphics.position = Vector3.forward * 4.5f;
            _hider.Tick(0.14f);
            Assert.That(_body.enabled, Is.False, "the second blink restarted the minimum");
            _hider.Tick(0.2f);
            Assert.That(_body.enabled, Is.True);
            Hide(1f);
            Assert.That(_body.enabled, Is.False, "a blink after a restore hides again");
        }

        [Test]
        public void InactiveGraphics_RestoresAtOnce()
        {
            Hide(0f);
            _graphics.gameObject.SetActive(false);
            _hider.Tick(0.01f);
            Assert.That(_hider.HiddenCount, Is.Zero);
            _graphics.gameObject.SetActive(true);
            Assert.That(_body.enabled, Is.True);
        }

        [Test]
        public void RestoreAll_ShowsTheBody()
        {
            Hide(0f);
            _hider.RestoreAll();
            Assert.That(_body.enabled, Is.True);
            Assert.That(_hider.HiddenCount, Is.Zero);
        }

        [Test]
        public void DestroyedPlayer_IsDroppedWithoutErrors()
        {
            Hide(0f);
            Object.DestroyImmediate(_root);
            Assert.DoesNotThrow(() => _hider.Tick(0.2f));
            Assert.That(_hider.HiddenCount, Is.Zero);
        }
    }
}
