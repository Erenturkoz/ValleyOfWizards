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
            asset.ResetLevelTables();
            asset.PickLevels = new[] { 2, 4, 5, 6, 7, 9 };
            asset.UltimateLevel = ProgressionRules.UltimateLevel;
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
