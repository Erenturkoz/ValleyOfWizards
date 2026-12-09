using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public sealed class SpellKitTests
    {
        [Test]
        public void UltimateSpellId_ReadsSerializedDefinition()
        {
            var kit = ScriptableObject.CreateInstance<SpellKit>();
            try
            {
                var serialized = new SerializedObject(kit);
                serialized.FindProperty("ultimateSpellId").intValue = 9;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(kit.UltimateSpellId, Is.EqualTo(9));
            }
            finally { Object.DestroyImmediate(kit); }
        }
    }
}
