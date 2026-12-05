using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.Editor
{
    /// <summary>Adds the main menu UIDocument and controller to the MainMenu scene.</summary>
    public static class MainMenuUiSetup
    {
        public const string UxmlPath = UiAssetBuilder.UiFolder + "/MainMenu.uxml";

        public static void AddTo(GameObject host)
        {
            UiAssetBuilder.Build();
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(UiAssetBuilder.PanelSettingsPath);
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (panelSettings == null) throw new System.InvalidOperationException($"Missing {UiAssetBuilder.PanelSettingsPath}");
            if (uxml == null) throw new System.InvalidOperationException($"Missing {UxmlPath}");

            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.visualTreeAsset = uxml;
            host.AddComponent<MainMenuScreen>();
        }
    }
}
