using BuyucuArena.Elements;
using BuyucuArena.Progression;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.Editor
{
    /// <summary>Adds the match HUD, kill feed, name tags, crosshair and ESC menu to the open scene.</summary>
    public static class HudSetup
    {
        public const string HudUxmlPath = UiAssetBuilder.UiFolder + "/Hud.uxml";
        public const string PauseUxmlPath = UiAssetBuilder.UiFolder + "/PauseMenu.uxml";
        public const int HudSortingOrder = 5;
        public const int PauseSortingOrder = 50;

        private const string ProgressionPath = "Assets/_Project/Progression/ProgressionSettings.asset";
        private const string CatalogPath = "Assets/_Project/Elements/ElementCatalog.asset";

        public static void ConfigureScene()
        {
            UiAssetBuilder.Build();
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UiAssetBuilder.PanelSettingsPath)
                ?? throw new System.InvalidOperationException($"Missing {UiAssetBuilder.PanelSettingsPath}");
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(CatalogPath)
                ?? throw new System.InvalidOperationException($"Missing {CatalogPath}.");
            var progression = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(ProgressionPath)
                ?? throw new System.InvalidOperationException($"Missing {ProgressionPath}.");

            RemoveOld("DevHud");
            RemoveOld("Hud");
            RemoveOld("PauseMenu");

            var hudGo = new GameObject("Hud");
            AddDocument(hudGo, panelSettings, HudUxmlPath, HudSortingOrder);
            var hud = hudGo.AddComponent<HudScreen>();
            hudGo.AddComponent<KillFeedView>();
            hudGo.AddComponent<Crosshair>();
            var labels = hudGo.AddComponent<OverheadLabels>();

            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("catalog").objectReferenceValue = catalog;
            hudSo.FindProperty("progression").objectReferenceValue = progression;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var labelsSo = new SerializedObject(labels);
            labelsSo.FindProperty("catalog").objectReferenceValue = catalog;
            labelsSo.ApplyModifiedPropertiesWithoutUndo();

            var pauseGo = new GameObject("PauseMenu");
            AddDocument(pauseGo, panelSettings, PauseUxmlPath, PauseSortingOrder);
            pauseGo.AddComponent<PauseMenu>();
        }

        private static void AddDocument(GameObject host, PanelSettings panelSettings, string uxmlPath, int sortingOrder)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath)
                ?? throw new System.InvalidOperationException($"Missing {uxmlPath}");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.visualTreeAsset = uxml;
            document.sortingOrder = sortingOrder;
        }

        private static void RemoveOld(string name)
        {
            GameObject old;
            while ((old = GameObject.Find(name)) != null)
                Object.DestroyImmediate(old);
        }
    }
}
