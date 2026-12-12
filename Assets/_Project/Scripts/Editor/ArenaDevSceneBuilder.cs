using System.Linq;
using System.Reflection;
using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Networking;
using BuyucuArena.Player;
using BuyucuArena.Match;
using BuyucuArena.Spells;
using BuyucuArena.Training;
using FishNet.Object;
using Unity.Cinemachine;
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
        public const string TrainingAreaName = "TrainingArea";
        private const float ArenaHalfSize = 35f;
        private const float WallHeight = 4f;
        private const float WallThickness = 1f;

        [MenuItem("Buyucu Arena/Build Arena_Dev Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            SpellAssetBuilder.Build();
            FeedbackAssetBuilder.Build();
            var playerPrefab = PlayerPrefabBuilder.Build();
            var dummyPrefab = DummyPrefabBuilder.Build();

            var ground = CreateGround();
            var walls = CreateWalls();
            var obstacles = CreateObstacles();
            DungeonDressing.Dress(ground, walls, obstacles);
            ConfigureLighting();
            var dummyAnchors = CreateTrainingArea();
            var spawnPoints = CreateSpawnPoints();
            CreateThirdPersonCamera();
            var systems = CreateArenaSystems(playerPrefab.GetComponent<NetworkObject>(), spawnPoints);
            ConfigureDummies(systems, dummyPrefab.GetComponent<NetworkObject>(), dummyAnchors);
            systems.AddComponent<NetworkObject>();
            systems.AddComponent<MatchDirector>();
            PickupSceneBuilder.ConfigureScene(systems);
            BuyucuArena.Editor.HudSetup.ConfigureScene();
            LobbyUiSetup.ConfigureScene();
            SpectatorSetup.ConfigureScene();
            LobbyShowcaseSetup.ConfigureScene();
            FeedbackAssetBuilder.ConfigureScene();
            AudioAssetBuilder.ConfigureScene(false);

            // FishNet needs the saved scene path before it can assign scene object IDs.
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException($"Could not save {ScenePath}.");
            AssignSceneIdsAndSave(scene);
            MainMenuSceneBuilder.ConfigureBuildSettings();
            Debug.Log($"[ArenaDevSceneBuilder] Saved {ScenePath}");
        }

        private static void ConfigureLighting()
        {
            var dark = new Color(0.07f, 0.08f, 0.11f);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.23f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = dark;
            RenderSettings.fogDensity = 0.012f;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                light.color = new Color(0.72f, 0.79f, 1f);
                light.intensity = 0.55f;
                light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = dark;
            }
        }

        private static Transform CreateGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(ArenaHalfSize / 5f, 1f, ArenaHalfSize / 5f);
            return ground.transform;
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

        private static Transform CreateWalls()
        {
            var parent = new GameObject("Walls").transform;
            const float length = ArenaHalfSize * 2f + WallThickness * 2f;
            const float offset = ArenaHalfSize + WallThickness * 0.5f;
            (string name, Vector3 position, Vector3 scale)[] walls =
            {
                ("Wall_North", new Vector3(0f, WallHeight * 0.5f, offset), new Vector3(length, WallHeight, WallThickness)),
                ("Wall_South", new Vector3(0f, WallHeight * 0.5f, -offset), new Vector3(length, WallHeight, WallThickness)),
                ("Wall_East", new Vector3(offset, WallHeight * 0.5f, 0f), new Vector3(WallThickness, WallHeight, length)),
                ("Wall_West", new Vector3(-offset, WallHeight * 0.5f, 0f), new Vector3(WallThickness, WallHeight, length)),
            };
            foreach (var (name, position, scale) in walls)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = name;
                cube.transform.SetParent(parent);
                cube.transform.position = position;
                cube.transform.localScale = scale;
            }
            return parent;
        }

        /// <summary>x, z, height, footprint width (X), footprint depth (Z).</summary>
        public static readonly (float x, float z, float height, float width, float depth)[] Obstacles =
        {
            (15f, 15f, 4f, 2f, 2f), (-12f, -12f, 3.5f, 2f, 2f), (15f, -15f, 3f, 2f, 2f),
            (22f, 6f, 4f, 2f, 2f), (-24f, -4f, 3.5f, 2f, 2f), (5f, -24f, 3f, 2f, 2f),
            (10f, 0f, 1.2f, 4f, 1.2f), (0f, 12f, 1.2f, 4f, 1.2f), (-10f, 0f, 1.2f, 1.2f, 4f),
            (0f, -10f, 1.2f, 4f, 1.2f), (22f, -8f, 1.2f, 1.2f, 4f), (8f, 22f, 1.2f, 4f, 1.2f),
            (-22f, -18f, 1.2f, 4f, 1.2f), (-6f, -20f, 1.2f, 1.2f, 4f),
        };

        private static Transform CreateObstacles()
        {
            var parent = new GameObject("Obstacles").transform;
            foreach (var (x, z, height, width, depth) in Obstacles)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Obstacle";
                cube.transform.SetParent(parent);
                cube.transform.position = new Vector3(x, height * 0.5f, z);
                cube.transform.localScale = new Vector3(width, height, depth);
            }
            return parent;
        }

        private static Transform[] CreateTrainingArea()
        {
            var area = new GameObject(TrainingAreaName).transform;
            area.position = new Vector3(-19.5f, 0f, 30f);

            // World x: statics -32, -28, -24, -20; strafers -14, -6 sweep local X +/-3 m.
            // Adjacent sweep endpoints stay at least 2 m apart; all anchors face south.
            float[] anchorX = { -12.5f, -8.5f, -4.5f, -0.5f, 5.5f, 13.5f };
            var anchors = new Transform[anchorX.Length];
            for (int i = 0; i < anchorX.Length; i++)
            {
                var anchor = new GameObject($"DummyAnchor_{i + 1}").transform;
                anchor.SetParent(area, false);
                anchor.localPosition = new Vector3(anchorX[i], 0f, 0f);
                anchor.localRotation = Quaternion.Euler(0f, 180f, 0f);
                anchors[i] = anchor;
            }

            float[] distances = { 8f, 14f, 20f, 26f };
            foreach (float distance in distances)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = $"DistanceMarker_{distance:0}m";
                Object.DestroyImmediate(marker.GetComponent<Collider>());
                marker.transform.SetParent(area, false);
                marker.transform.localPosition = new Vector3(0f, 0.01f, -distance);
                marker.transform.localScale = new Vector3(30f, 0.02f, 0.3f);
            }
            return anchors;
        }

        private static void ConfigureDummies(GameObject systems, NetworkObject prefab, Transform[] anchors)
        {
            var spawner = systems.AddComponent<DummySpawner>();
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("dummyPrefab").objectReferenceValue = prefab;
            serialized.FindProperty("grantsXp").boolValue = true;
            var points = serialized.FindProperty("anchors");
            points.arraySize = anchors.Length;
            for (int i = 0; i < anchors.Length; i++)
                points.GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static readonly Vector3[] SpawnPositions =
        {
            new(29f, 0f, 0f), new(28f, 0f, 28f), new(12f, 0f, 29f), new(28f, 0f, -28f),
            new(0f, 0f, -29f), new(-28f, 0f, -28f), new(-29f, 0f, -12f), new(-16f, 0f, -18f),
        };

        private static Transform[] CreateSpawnPoints()
        {
            var parent = new GameObject("SpawnPoints").transform;
            var positions = SpawnPositions;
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
            // PlayerCameraBinder reshapes distance/shoulder on mouse-wheel zoom; these are its defaults.
            follow.ShoulderOffset = CameraZoomRules.ShoulderOffset(CameraZoomRules.DefaultDistance);
            follow.VerticalArmLength = 0.3f;
            follow.CameraDistance = CameraZoomRules.DefaultDistance;
            follow.CameraSide = 1f;
            // Pull in in front of walls and pillars; players (tagged Player) never push the camera.
            var avoid = follow.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CollisionFilter = Physics.DefaultRaycastLayers;
            avoid.IgnoreTag = PlayerPrefabBuilder.PlayerTag;
            avoid.CameraRadius = 0.25f;
            avoid.DampingIntoCollision = 0f;
            avoid.DampingFromCollision = 0.4f;
            follow.AvoidObstacles = avoid;
            FeedbackAssetBuilder.ConfigureCamera(vcam);
        }

        private static GameObject CreateArenaSystems(NetworkObject playerPrefab, Transform[] spawnPoints)
        {
            var go = new GameObject("ArenaSystems");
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
            serialized.FindProperty("progressionSettings").objectReferenceValue = PlayerPrefabBuilder.LoadProgressionSettings();
            serialized.FindProperty("matchEvents").objectReferenceValue = matchEvents;
            serialized.FindProperty("reactionEvents").objectReferenceValue = reactionEvents;
            var points = serialized.FindProperty("spawnPoints");
            points.arraySize = spawnPoints.Length;
            for (int i = 0; i < spawnPoints.Length; i++)
                points.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return go;
        }
    }
}
