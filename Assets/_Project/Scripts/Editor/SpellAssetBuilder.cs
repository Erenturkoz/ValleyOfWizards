using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>Creates or updates the spell definitions and their catalog.</summary>
    public static class SpellAssetBuilder
    {
        private const string FolderPath = "Assets/_Project/Spells";
        public const string FireBoltPath = FolderPath + "/FireBolt.asset";
        public const string BlastPath = FolderPath + "/Blast.asset";
        public const string CatalogPath = FolderPath + "/SpellCatalog.asset";

        [MenuItem("Buyucu Arena/Build Spell Assets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(FolderPath))
                AssetDatabase.CreateFolder("Assets/_Project", "Spells");

            var fireBolt = LoadOrCreate<SpellDefinition>(FireBoltPath);
            fireBolt.Id = 1;
            fireBolt.DisplayName = "Ateş Topu";
            fireBolt.Kind = SpellKind.Projectile;
            fireBolt.Damage = 20;
            fireBolt.Speed = 25f;
            fireBolt.Radius = 0.3f;
            fireBolt.Range = 40f;
            fireBolt.CooldownSeconds = 0.6f;
            fireBolt.KnockbackStrength = 4f;
            fireBolt.DelaySeconds = 0f;
            EditorUtility.SetDirty(fireBolt);

            var blast = LoadOrCreate<SpellDefinition>(BlastPath);
            blast.Id = 2;
            blast.DisplayName = "Patlama";
            blast.Kind = SpellKind.GroundArea;
            blast.Damage = 30;
            blast.Radius = 3f;
            blast.DelaySeconds = 0.6f;
            blast.Range = 25f;
            blast.CooldownSeconds = 4f;
            blast.KnockbackStrength = 9f;
            blast.Speed = 0f;
            EditorUtility.SetDirty(blast);

            var catalog = LoadOrCreate<SpellCatalog>(CatalogPath);
            catalog.SetSpells(new[] { fireBolt, blast });
            EditorUtility.SetDirty(catalog);

            AssetDatabase.SaveAssets();
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
