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
            asset.XpToReach = new[] { 0, 40, 100, 200, 330, 490, 680, 850, 1020, 1190, 1360, 1530, 1700, 1870, 2040, 2200, 2350, 2500, 2750, 3000 };
            asset.DamageMultipliers = new[] { 0.5f, 0.55f, 0.6f, 0.8f, 1f, 1.02f, 1.04f, 1.06f, 1.08f, 1.10f, 1.12f, 1.14f, 1.16f, 1.19f, 1.22f, 1.24f, 1.26f, 1.28f, 1.30f, 1.30f };
            asset.MaxHealth = new[] { 150, 150, 150, 150, 150, 153, 155, 158, 160, 163, 165, 168, 170, 175, 180, 183, 185, 188, 190, 190 };
            asset.CooldownMultipliers = new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0.985f, 0.97f, 0.96f, 0.95f, 0.875f, 0.80f, 0.79f, 0.78f, 0.765f, 0.75f, 0.75f };
            asset.ProjectileSpeedMultipliers = new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.075f, 1.15f, 1.15f, 1.15f, 1.175f, 1.20f, 1.20f };
            asset.PickLevels = new[] { 2, 4, 5, 6, 7, 9 };
            asset.UltimateLevel = 15;
            asset.PerDamage = 1f;
            asset.Kill = 60;
            asset.Assist = 30;
            asset.Reaction = 15;
            asset.PassivePerSecond = 1f;
            asset.CatchUpPerLevel = 0.25f;
            asset.CatchUpMax = 2f;
            asset.BountyPerLevel = 30;
            asset.PowerFloorGap = 3;
        }
    }
}
