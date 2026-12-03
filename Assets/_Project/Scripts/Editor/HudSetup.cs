using BuyucuArena.Combat;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class HudSetup
    {
        private const string SettingsPath = "Assets/_Project/Settings/CombatSettings.asset";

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
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
