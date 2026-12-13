using System;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class KitSetup
    {
        public static void ConfigurePlayer(GameObject root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var loadout = root.GetComponent<SpellLoadout>();
            if (loadout == null)
                throw new InvalidOperationException("Player root is missing SpellLoadout.");

            string[] names = { "FireKit", "FrostKit", "StormKit", "WaterKit", "EarthKit" };
            var kits = new SpellKit[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"Assets/_Project/Spells/Kits/{names[i]}.asset";
                kits[i] = AssetDatabase.LoadAssetAtPath<SpellKit>(path);
                if (kits[i] == null)
                    throw new InvalidOperationException($"Missing spell kit at {path}.");
            }

            var serialized = new SerializedObject(loadout);
            var property = serialized.FindProperty("Kits");
            property.arraySize = kits.Length;
            for (int i = 0; i < kits.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = kits[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
