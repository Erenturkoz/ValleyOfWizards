using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Progression;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class HudSetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/CombatSettings.asset";
        private const string ProgressionPath = "Assets/_Project/Progression/ProgressionSettings.asset";
        private const string CatalogPath = "Assets/_Project/Elements/ElementCatalog.asset";

        public static void ConfigureScene()
        {
            var existing = Object.FindFirstObjectByType<DevHud>();
            GameObject go = existing != null ? existing.gameObject : new GameObject("DevHud");

            var hud = go.GetComponent<DevHud>();
            if (hud == null)
                hud = go.AddComponent<DevHud>();
            if (go.GetComponent<Crosshair>() == null)
                go.AddComponent<Crosshair>();

            var settings = AssetDatabase.LoadAssetAtPath<CombatSettings>(SettingsPath);
            var so = new SerializedObject(hud);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ElementCatalog>(CatalogPath)
                ?? throw new System.InvalidOperationException($"Missing {CatalogPath}.");
            so.FindProperty("progression").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(ProgressionPath)
                ?? throw new System.InvalidOperationException($"Missing {ProgressionPath}.");
            so.ApplyModifiedPropertiesWithoutUndo();

            var labels = go.GetComponent<OverheadLabels>();
            if (labels == null)
                labels = go.AddComponent<OverheadLabels>();
            var labelsSo = new SerializedObject(labels);
            labelsSo.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ElementCatalog>(CatalogPath);
            labelsSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
