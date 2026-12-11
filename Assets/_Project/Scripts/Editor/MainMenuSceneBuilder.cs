using System.Linq;
using BuyucuArena.Networking;
using BuyucuArena.Steam;
using FishNet.Component.Scenes;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Transporting.Tugboat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class MainMenuSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("Buyucu Arena/Build MainMenu Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            // Both builders can be invoked independently, including on a fresh checkout.
            SpellAssetBuilder.Build();
            FeedbackAssetBuilder.Build();
            PlayerPrefabBuilder.Build();
            DummyPrefabBuilder.Build();

            var go = new GameObject("NetworkManager");
            go.SetActive(false);
            var manager = go.AddComponent<NetworkManager>();
            var local = go.AddComponent<Tugboat>();
            var steam = go.AddComponent<FishySteamworks.FishySteamworks>();
            var transports = go.GetComponent<TransportManager>() ?? go.AddComponent<TransportManager>();
            transports.Transport = local;
            manager.SpawnablePrefabs = AssetDatabase.LoadAssetAtPath<FishNet.Managing.Object.DefaultPrefabObjects>(
                DummyPrefabBuilder.PrefabCollectionPath);
            var settings = new SerializedObject(manager);
            settings.FindProperty("_dontDestroyOnLoad").boolValue = true;
            settings.FindProperty("_persistence").intValue = (int)NetworkManager.PersistenceType.DestroyNewest;
            settings.ApplyModifiedPropertiesWithoutUndo();
            settings = new SerializedObject(steam);
            settings.FindProperty("_peerToPeer").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<SteamLobbyService>();
            go.AddComponent<ConnectionService>();
            go.AddComponent<DisconnectHandler>();
            var defaults = go.AddComponent<DefaultScene>();
            defaults.SetOfflineScene(ScenePath);
            defaults.SetOnlineScene(ArenaDevSceneBuilder.ScenePath);
            settings = new SerializedObject(defaults);
            settings.FindProperty("_enableGlobalScenes").boolValue = true;
            settings.FindProperty("_startInOffline").boolValue = false;
            settings.FindProperty("_replaceScenes").intValue = (int)FishNet.Managing.Scened.ReplaceOption.All;
            settings.ApplyModifiedPropertiesWithoutUndo();

            // Kept inactive until MainMenuBootstrap rules out an existing persistent manager.
            var bootstrap = new GameObject("Bootstrap");
            bootstrap.SetActive(false);
            var steamBootstrap = bootstrap.AddComponent<SteamBootstrap>();
            var selector = bootstrap.AddComponent<TransportSelector>();
            settings = new SerializedObject(selector);
            settings.FindProperty("networkManager").objectReferenceValue = manager;
            settings.FindProperty("localTransport").objectReferenceValue = local;
            settings.FindProperty("steamTransport").objectReferenceValue = steam;
            settings.FindProperty("steamBootstrap").objectReferenceValue = steamBootstrap;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var entry = new GameObject("MainMenuBootstrap").AddComponent<MainMenuBootstrap>();
            settings = new SerializedObject(entry);
            settings.FindProperty("bootstrap").objectReferenceValue = bootstrap;
            settings.FindProperty("networkManager").objectReferenceValue = manager;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var menuUi = new GameObject("MainMenuUI");
            MainMenuUiSetup.AddTo(menuUi);
            // Data for the dev-only screenshot tool (MenuCapture): in-match screens with sample values.
            var samples = menuUi.AddComponent<BuyucuArena.UI.MenuCaptureSamples>();
            samples.hud = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(UiAssetBuilder.UiFolder + "/Hud.uxml");
            samples.skillTree = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(HudSetup.SkillTreeUxmlPath);
            samples.spells = AssetDatabase.LoadAssetAtPath<BuyucuArena.Spells.SpellCatalog>(SpellAssetBuilder.CatalogPath);
            samples.sampleKit = AssetDatabase.LoadAssetAtPath<BuyucuArena.Spells.SpellKit>("Assets/_Project/Spells/Kits/FireKit.asset");
            string[] kitNames = { "FireKit", "FrostKit", "StormKit", "WaterKit", "EarthKit" };
            samples.kits = new BuyucuArena.Spells.SpellKit[kitNames.Length];
            for (int i = 0; i < kitNames.Length; i++)
                samples.kits[i] = AssetDatabase.LoadAssetAtPath<BuyucuArena.Spells.SpellKit>($"Assets/_Project/Spells/Kits/{kitNames[i]}.asset");
            samples.lobby = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(UiAssetBuilder.UiFolder + "/Lobby.uxml");
            samples.results = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(UiAssetBuilder.UiFolder + "/Results.uxml");

            // Live dungeon vignette behind the menu (plain GameObjects; DefaultGameObjects gave us the camera).
            MainMenuVignetteBuilder.ConfigureSceneLighting(Object.FindFirstObjectByType<Camera>());
            MainMenuVignetteBuilder.CreateVignette();
            AudioAssetBuilder.ConfigureScene(true);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            ConfigureBuildSettings();
            MainMenuPlayModeStart.Configure();
            Debug.Log($"[MainMenuSceneBuilder] Saved {ScenePath}");
        }

        internal static void ConfigureBuildSettings()
        {
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath &&
                s.path != ArenaDevSceneBuilder.ScenePath && s.path != "Assets/Scenes/SampleScene.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(ArenaDevSceneBuilder.ScenePath, true),
            }.Concat(others).ToArray();
        }
    }

    // Relative asset paths also resolve in Multiplayer Play Mode clone projects.
    [InitializeOnLoad]
    internal static class MainMenuPlayModeStart
    {
        static MainMenuPlayModeStart()
        {
            EditorApplication.delayCall += Configure;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) Configure();
            };
        }

        internal static void Configure()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuSceneBuilder.ScenePath);
            if (scene != null) EditorSceneManager.playModeStartScene = scene;
        }
    }
}
