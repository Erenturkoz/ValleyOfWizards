using System.Linq;
using System.Reflection;
using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Networking;
using BuyucuArena.Steam;
using BuyucuArena.Spells;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Object;
using Unity.Cinemachine;
using FishNet.Transporting.Tugboat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the development arena scene from code so it can be regenerated at any time.
    /// Menu: Buyucu Arena → Build Arena_Dev Scene. Batch: -executeMethod BuyucuArena.Editor.ArenaDevSceneBuilder.Build
    /// </summary>
    public static class ArenaDevSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Arena_Dev.unity";
        private const float ArenaHalfSize = 20f;

        [MenuItem("Buyucu Arena/Build Arena_Dev Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            SpellAssetBuilder.Build();
            FeedbackAssetBuilder.Build();
            var playerPrefab = PlayerPrefabBuilder.Build();

            CreateGround();
            CreateObstacles();
            var spawnPoints = CreateSpawnPoints();
            CreateThirdPersonCamera();
            var networkManager = CreateNetworkManager(playerPrefab.GetComponent<NetworkObject>(), spawnPoints);
            CreateBootstrap(networkManager);
            BuyucuArena.Editor.HudSetup.ConfigureScene();
            FeedbackAssetBuilder.ConfigureScene();

            // FishNet needs the saved scene path before it can assign scene object IDs.
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            AssignSceneIdsAndSave(scene);
            AddSceneToBuildSettingsFirst(ScenePath);
            Debug.Log($"[ArenaDevSceneBuilder] Saved {ScenePath}");
        }

        private static void CreateGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(ArenaHalfSize / 5f, 1f, ArenaHalfSize / 5f);
        }

        private static void AssignSceneIdsAndSave(Scene scene)
        {
            var createSceneId = typeof(NetworkObject).GetMethod("CreateSceneId",
                BindingFlags.Static | BindingFlags.NonPublic, null,
                new[] { typeof(Scene), typeof(bool), typeof(int).MakeByRefType() }, null)
                ?? throw new System.MissingMethodException(typeof(NetworkObject).FullName, "CreateSceneId");
            object[] arguments = { scene, true, 0 };
            createSceneId.Invoke(null, arguments);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException($"Could not save scene IDs in {ScenePath}.");

            var sceneId = typeof(NetworkObject).GetField("SceneId", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new System.MissingFieldException(typeof(NetworkObject).FullName, "SceneId");
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var networkObject in root.GetComponentsInChildren<NetworkObject>(true))
                {
                    if ((ulong)sceneId.GetValue(networkObject) == 0UL)
                        throw new System.InvalidOperationException(
                            $"NetworkObject '{networkObject.name}' in {scene.path} still has SceneId 0 after saving.");
                }
            }
        }

        private static void CreateObstacles()
        {
            var parent = new GameObject("Obstacles").transform;
            Vector3[] positions =
            {
                new(6f, 1f, 6f), new(-6f, 1f, 6f), new(6f, 1f, -6f), new(-6f, 1f, -6f), new(0f, 1.5f, 0f),
            };
            foreach (var position in positions)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Obstacle";
                cube.transform.SetParent(parent);
                cube.transform.position = position;
                cube.transform.localScale = new Vector3(2f, position.y * 2f, 2f);
            }
        }

        private static Transform[] CreateSpawnPoints()
        {
            var parent = new GameObject("SpawnPoints").transform;
            const float distance = ArenaHalfSize * 0.75f;
            Vector3[] positions =
            {
                new(distance, 0f, 0f), new(-distance, 0f, 0f), new(0f, 0f, distance), new(0f, 0f, -distance),
            };
            for (int i = 0; i < positions.Length; i++)
            {
                var point = new GameObject($"SpawnPoint_{i + 1}").transform;
                point.SetParent(parent);
                point.position = positions[i];
                point.LookAt(Vector3.zero);
            }
            return parent.Cast<Transform>().ToArray();
        }

        private static void CreateThirdPersonCamera()
        {
            Camera.main.gameObject.AddComponent<CinemachineBrain>();

            var vcam = new GameObject("PlayerCamera");
            vcam.AddComponent<CinemachineCamera>();
            var follow = vcam.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.6f, 0.2f, 0f);
            follow.VerticalArmLength = 0.3f;
            follow.CameraDistance = 4.5f;
            follow.CameraSide = 1f;
            FeedbackAssetBuilder.ConfigureCamera(vcam);
        }

        /// <summary>
        /// The NetworkManager object is saved inactive: TransportSelector picks the transport
        /// and then activates it, because FishNet initializes its transport only once.
        /// </summary>
        private static NetworkManager CreateNetworkManager(NetworkObject playerPrefab, Transform[] spawnPoints)
        {
            var go = new GameObject("NetworkManager");
            var networkManager = go.AddComponent<NetworkManager>();
            var tugboat = go.AddComponent<Tugboat>();
            go.AddComponent<FishySteamworks.FishySteamworks>();
            var transportManager = go.GetComponent<TransportManager>();
            if (transportManager == null)
                transportManager = go.AddComponent<TransportManager>();
            transportManager.Transport = tugboat;
            go.AddComponent<SteamLobbyService>();
            go.AddComponent<ConnectionMenu>();
            go.AddComponent<DisconnectHandler>();

            var steam = new SerializedObject(go.GetComponent<FishySteamworks.FishySteamworks>());
            steam.FindProperty("_peerToPeer").boolValue = true;
            steam.ApplyModifiedPropertiesWithoutUndo();

            var spawner = go.AddComponent<PlayerSpawner>();
            var eventsObject = new GameObject("MatchEvents");
            eventsObject.AddComponent<NetworkObject>();
            var matchEvents = eventsObject.AddComponent<MatchEvents>();
            var reactionsObject = new GameObject("ReactionEvents");
            reactionsObject.AddComponent<NetworkObject>();
            var reactionEvents = reactionsObject.AddComponent<ReactionEvents>();
            const string elementCatalogPath = "Assets/_Project/Elements/ElementCatalog.asset";
            var elementCatalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(elementCatalogPath);
            if (elementCatalog == null)
                throw new System.InvalidOperationException($"Missing element catalog: {elementCatalogPath}.");
            var zonesObject = new GameObject("ZoneWorld");
            zonesObject.AddComponent<NetworkObject>();
            var zoneWorld = zonesObject.AddComponent<ZoneWorld>();
            var zonesSerialized = new SerializedObject(zoneWorld);
            zonesSerialized.FindProperty("catalog").objectReferenceValue = elementCatalog;
            zonesSerialized.FindProperty("spawner").objectReferenceValue = spawner;
            zonesSerialized.ApplyModifiedPropertiesWithoutUndo();
            var spellsObject = new GameObject("SpellWorld");
            spellsObject.AddComponent<NetworkObject>();
            var spellWorld = spellsObject.AddComponent<SpellWorld>();
            var spellsSerialized = new SerializedObject(spellWorld);
            spellsSerialized.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpellCatalog>("Assets/_Project/Spells/SpellCatalog.asset");
            spellsSerialized.ApplyModifiedPropertiesWithoutUndo();
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("playerPrefab").objectReferenceValue = playerPrefab;
            serialized.FindProperty("combatSettings").objectReferenceValue = PlayerPrefabBuilder.LoadOrCreateCombatSettings();
            serialized.FindProperty("matchEvents").objectReferenceValue = matchEvents;
            serialized.FindProperty("reactionEvents").objectReferenceValue = reactionEvents;
            var points = serialized.FindProperty("spawnPoints");
            points.arraySize = spawnPoints.Length;
            for (int i = 0; i < spawnPoints.Length; i++)
                points.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(false);
            return networkManager;
        }

        private static void CreateBootstrap(NetworkManager networkManager)
        {
            var go = new GameObject("Bootstrap");
            var steamBootstrap = go.AddComponent<SteamBootstrap>();
            var selector = go.AddComponent<TransportSelector>();

            var serialized = new SerializedObject(selector);
            serialized.FindProperty("networkManager").objectReferenceValue = networkManager;
            serialized.FindProperty("localTransport").objectReferenceValue = networkManager.GetComponent<Tugboat>();
            serialized.FindProperty("steamTransport").objectReferenceValue = networkManager.GetComponent<FishySteamworks.FishySteamworks>();
            serialized.FindProperty("steamBootstrap").objectReferenceValue = steamBootstrap;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSceneToBuildSettingsFirst(string path)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

