using System;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BuyucuArena.Editor
{
    /// <summary>Adds the lobby/countdown and results UIDocuments to the open scene.</summary>
    public static class LobbyUiSetup
    {
        public const string LobbyUxmlPath = UiAssetBuilder.UiFolder + "/Lobby.uxml";
        public const string ResultsUxmlPath = UiAssetBuilder.UiFolder + "/Results.uxml";
        private const string CatalogPath = "Assets/_Project/Spells/SpellCatalog.asset";
        private const string ProgressionPath = "Assets/_Project/Progression/ProgressionSettings.asset";
        private const int LobbySortingOrder = 20;
        private const int ResultsSortingOrder = 21;

        public static void ConfigureScene()
        {
            UiAssetBuilder.Build();
            var panelSettings = Load<PanelSettings>(UiAssetBuilder.PanelSettingsPath);
            var lobbyUxml = Load<VisualTreeAsset>(LobbyUxmlPath);
            var resultsUxml = Load<VisualTreeAsset>(ResultsUxmlPath);
            var catalog = Load<SpellCatalog>(CatalogPath);
            var progression = Load<ProgressionSettings>(ProgressionPath);
            var kits = new SpellKit[ClassPalette.KitCount];
            string[] names = { "FireKit", "FrostKit", "StormKit", "WaterKit", "EarthKit" };
            for (int i = 0; i < kits.Length; i++)
                kits[i] = Load<SpellKit>($"Assets/_Project/Spells/Kits/{names[i]}.asset");

            var scene = SceneManager.GetActiveScene();
            Remove(scene, "Lobby UI");
            Remove(scene, "Results UI");

            var lobby = new GameObject("Lobby UI");
            AddDocument(lobby, panelSettings, lobbyUxml, LobbySortingOrder);
            var screen = lobby.AddComponent<LobbyScreen>();
            lobby.AddComponent<CountdownView>();
            var serialized = new SerializedObject(screen);
            serialized.FindProperty("catalog").objectReferenceValue = catalog;
            serialized.FindProperty("progression").objectReferenceValue = progression;
            var kitsProperty = serialized.FindProperty("kits");
            kitsProperty.arraySize = kits.Length;
            for (int i = 0; i < kits.Length; i++)
                kitsProperty.GetArrayElementAtIndex(i).objectReferenceValue = kits[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var results = new GameObject("Results UI");
            AddDocument(results, panelSettings, resultsUxml, ResultsSortingOrder);
            results.AddComponent<ResultsScreen>();
        }

        private static void AddDocument(GameObject host, PanelSettings panelSettings, VisualTreeAsset uxml, int sortingOrder)
        {
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.visualTreeAsset = uxml;
            document.sortingOrder = sortingOrder;
        }

        private static void Remove(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == name) UnityEngine.Object.DestroyImmediate(root);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException($"Missing {path}");
            return asset;
        }
    }
}
