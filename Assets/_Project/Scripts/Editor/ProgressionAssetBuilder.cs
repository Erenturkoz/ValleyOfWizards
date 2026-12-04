using BuyucuArena.Progression;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class ProgressionAssetBuilder
    {
        public const string ProgressionSettingsPath = "Assets/_Project/Progression/ProgressionSettings.asset";

        [MenuItem("Buyucu Arena/Build Progression Assets")]
        public static void Build()
        {
            const string folder = "Assets/_Project/Progression";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Project", "Progression");

            var asset = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(ProgressionSettingsPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ProgressionSettings>();
                AssetDatabase.CreateAsset(asset, ProgressionSettingsPath);
            }
            ConfigureSettings(asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureSettings(ProgressionSettings asset)
        {
            asset.XpToReach = new[] { 0, 40, 100, 200, 330, 490, 680, 900, 1150, 1450 };
            asset.DamageMultipliers = new[] { 0.5f, 0.6f, 1f, 1.04f, 1.08f, 1.12f, 1.16f, 1.22f, 1.26f, 1.30f };
            asset.MaxHealth = new[] { 150, 150, 150, 155, 160, 165, 170, 180, 185, 190 };
            asset.CooldownMultipliers = new[] { 1f, 1f, 1f, 1f, 1f, 0.97f, 0.95f, 0.80f, 0.78f, 0.75f };
            asset.ProjectileSpeedMultipliers = new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.15f, 1.15f, 1.20f };
            asset.PickLevels = new[] { 2, 4, 5, 6, 7, 9 };
            asset.UltimateLevel = 10;
            asset.PerDamage = 1f;
            asset.Kill = 60;
            asset.Assist = 30;
            asset.Reaction = 15;
            asset.PassivePerSecond = 1f;
            asset.CatchUpPerLevel = 0.25f;
            asset.CatchUpMax = 2f;
            asset.BountyPerLevel = 30;
            asset.PowerFloorGap = 2;
        }
    }
}
