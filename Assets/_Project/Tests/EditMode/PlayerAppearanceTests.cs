using System.Reflection;
using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Player;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests
{
    public sealed class PlayerAppearanceTests
    {
        private GameObject _player;
        private GameObject _model;
        private PlayerAppearance _appearance;
        private Renderer _body;
        private Material _original;
        private Material _flashMaterial;
        private Material[] _classes;

        [SetUp]
        public void SetUp()
        {
            _player = new GameObject("AppearanceTest");
            _player.SetActive(false);
            _appearance = _player.AddComponent<PlayerAppearance>();
            _model = new GameObject("Body");
            _body = _model.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            Assert.That(shader, Is.Not.Null);
            _original = new Material(shader);
            _flashMaterial = new Material(shader);
            _classes = new Material[ClassPalette.KitCount];
            for (byte kit = 0; kit < _classes.Length; kit++)
            {
                _classes[kit] = new Material(shader);
                _classes[kit].SetColor("_BaseColor", ClassPalette.ColorOf(kit));
            }
            _body.sharedMaterial = _original;
            SetField(_appearance, "body", _body);
            SetField(_appearance, "classMaterials", _classes);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_model);
            Object.DestroyImmediate(_original);
            Object.DestroyImmediate(_flashMaterial);
            foreach (var material in _classes) Object.DestroyImmediate(material);
        }

        [Test]
        public void Flash_CapturesClassAtPlayTime_AndRecapturesForNextFlash()
        {
            var flash = _model.AddComponent<DamageFlash>();
            SetField(flash, "renderers", new[] { _body });
            SetField(flash, "flashMaterial", _flashMaterial);
            Invoke(flash, "Awake");

            for (byte kit = 0; kit < _classes.Length; kit++)
            {
                Invoke(_appearance, "ApplyMaterial", kit);
                Assert.That(_body.sharedMaterial, Is.SameAs(_classes[kit]));
                Assert.That(_body.HasPropertyBlock(), Is.False);
                flash.Play(1f);
                Assert.That(_body.sharedMaterial, Is.SameAs(_flashMaterial));
                flash.Play(1f); // Extending must not capture the flash itself as the original.
                Invoke(flash, "OnDisable");
                Assert.That(_body.sharedMaterial, Is.SameAs(_classes[kit]));
            }
        }

        [TestCase(StatusKind.Chilled)]
        [TestCase(StatusKind.Frozen)]
        public void StatusTint_ClearRevealsCurrentClassMaterial(StatusKind kind)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>("Assets/_Project/Elements/ElementCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGetStatus(kind, out var definition), Is.True);
            var statusVisuals = _player.AddComponent<StatusVisuals>();
            SetField(statusVisuals, "catalog", catalog);
            SetField(statusVisuals, "tintRenderers", new[] { _body });
            SetField(statusVisuals, "_block", new MaterialPropertyBlock());
            Invoke(_appearance, "ApplyMaterial", (byte)0);
            Invoke(statusVisuals, "ApplyTint", kind);
            var block = new MaterialPropertyBlock();
            _body.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(definition.Tint));

            // A kit snapshot arriving under a status must leave that status block intact.
            Invoke(_appearance, "ApplyMaterial", (byte)1);
            _body.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(definition.Tint));
            Invoke(statusVisuals, "ApplyTint", StatusKind.None);
            Assert.That(_body.HasPropertyBlock(), Is.False);
            Assert.That(_body.sharedMaterial, Is.SameAs(_classes[1]));
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private static void Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    }
}
