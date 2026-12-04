using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public sealed class SpellKitTests
    {
        private SpellKit _kit;
        private SpellModifier _modifier;

        [SetUp]
        public void SetUp()
        {
            _kit = ScriptableObject.CreateInstance<SpellKit>();
            _modifier = ScriptableObject.CreateInstance<SpellModifier>();
            var serialized = new SerializedObject(_kit);
            var ids = serialized.FindProperty("spellIds");
            ids.arraySize = 2;
            ids.GetArrayElementAtIndex(0).intValue = 1;
            ids.GetArrayElementAtIndex(1).intValue = 2;
            var options = serialized.FindProperty("pickOptions");
            options.arraySize = 12;
            options.GetArrayElementAtIndex(0).objectReferenceValue = _modifier;
            options.GetArrayElementAtIndex(11).objectReferenceValue = _modifier;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_kit);
            Object.DestroyImmediate(_modifier);
        }

        [TestCase(-1, 0)]
        [TestCase(6, 0)]
        [TestCase(int.MaxValue, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 2)]
        public void TryGetPickOption_OutOfRange_ReturnsFalse(int pick, int option)
        {
            Assert.That(_kit.TryGetPickOption(pick, option, out var modifier), Is.False);
            Assert.That(modifier, Is.Null);
        }

        [TestCase(0, 0)]
        [TestCase(5, 1)]
        public void TryGetPickOption_UsesPickThenOptionOrder(int pick, int option)
        {
            Assert.That(_kit.TryGetPickOption(pick, option, out var modifier), Is.True);
            Assert.That(modifier, Is.SameAs(_modifier));
        }

        [Test]
        public void TryGetPickOption_EmptyOption_ReturnsFalse()
        {
            Assert.That(_kit.TryGetPickOption(0, 1, out var modifier), Is.False);
            Assert.That(modifier, Is.Null);
        }

        [Test]
        public void SpellIds_ModifyingCopy_DoesNotChangeKit()
        {
            var copy = _kit.SpellIds;
            copy[0] = 99;
            Assert.That(_kit.SpellIds, Is.EqualTo(new byte[] { 1, 2 }));
        }
    }
}
