using BuyucuArena.Player;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.Editor
{
    /// <summary>Adds the spectator camera and its caption UI to the open scene.</summary>
    public static class SpectatorSetup
    {
        public const string UxmlPath = UiAssetBuilder.UiFolder + "/Spectator.uxml";
        private const int SortingOrder = 30;

        public static void ConfigureScene()
        {
            var existing = Object.FindFirstObjectByType<SpectatorCamera>();
            var go = existing != null ? existing.gameObject : new GameObject("Spectator");
            if (existing == null) go.AddComponent<SpectatorCamera>();

            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UiAssetBuilder.PanelSettingsPath)
                ?? throw new System.InvalidOperationException($"Missing {UiAssetBuilder.PanelSettingsPath}");
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath)
                ?? throw new System.InvalidOperationException($"Missing {UxmlPath}");

            var document = go.GetComponent<UIDocument>();
            if (document == null) document = go.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.visualTreeAsset = uxml;
            document.sortingOrder = SortingOrder;
            if (go.GetComponent<SpectatorView>() == null) go.AddComponent<SpectatorView>();
        }
    }
}
