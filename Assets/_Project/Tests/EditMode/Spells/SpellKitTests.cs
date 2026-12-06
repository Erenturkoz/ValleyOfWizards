using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public sealed class SpellKitTests
    {
        [Test]
        public void SpellIds_ModifyingCopy_DoesNotChangeKit()
        {
            var kit = ScriptableObject.CreateInstance<SpellKit>();
            try
            {
                var serialized = new SerializedObject(kit);
                var ids = serialized.FindProperty("spellIds");
                ids.arraySize = 2;
                ids.GetArrayElementAtIndex(0).intValue = 1;
                ids.GetArrayElementAtIndex(1).intValue = 2;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var copy = kit.SpellIds;
                copy[0] = 99;
                Assert.That(kit.SpellIds, Is.EqualTo(new byte[] { 1, 2 }));
            }
            finally { Object.DestroyImmediate(kit); }
        }
    }
}
