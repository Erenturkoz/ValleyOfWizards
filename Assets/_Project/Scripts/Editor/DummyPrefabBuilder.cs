using System.Reflection;
using BuyucuArena.Elements;
using BuyucuArena.Movement;
using BuyucuArena.Player;
using BuyucuArena.Training;
using FishNet.Component.Transforming;
using FishNet.Managing.Object;
using FishNet.Object;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class DummyPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/TrainingDummy.prefab";
        public const string PrefabCollectionPath = "Assets/DefaultPrefabObjects.asset";

        [MenuItem("Buyucu Arena/Build Training Dummy Prefab")]
        public static GameObject Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>("Assets/_Project/Elements/ElementCatalog.asset");
            if (catalog == null)
                throw new System.InvalidOperationException("Run SpellAssetBuilder before building training dummies.");
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(PlayerPrefabBuilder.SettingsPath);
            if (movement == null)
                throw new System.InvalidOperationException("Build the player movement settings before training dummies.");
            var root = new GameObject("TrainingDummy");
            try
            {
                var body = root.AddComponent<CharacterController>();
                body.height = 2f;
                body.radius = 0.4f;
                body.center = Vector3.up;
                root.AddComponent<NetworkObject>();
                var sync = root.AddComponent<NetworkTransform>();
                SetField(sync, "_clientAuthoritative", p => p.boolValue = false);
                SetField(sync, "_synchronizeScale", p => p.boolValue = false);
                // Keep the controller collider on observers for local aim queries. Only the server moves it.
                var combat = root.AddComponent<PlayerCombat>();
                SetField(combat, "settings", p => p.objectReferenceValue = PlayerPrefabBuilder.LoadOrCreateCombatSettings());
                var status = root.AddComponent<PlayerStatus>();
                SetField(status, "catalog", p => p.objectReferenceValue = catalog);
                var dummy = root.AddComponent<TrainingDummy>();
                SetField(dummy, "movementSettings", p => p.objectReferenceValue = movement);

                var graphics = new GameObject("Graphics").transform;
                graphics.SetParent(root.transform, false);
                var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.name = "Body";
                visual.transform.SetParent(graphics, false);
                visual.transform.localPosition = Vector3.up;
                visual.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
                FeedbackAssetBuilder.ConfigurePlayer(root);

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                // Player prefabs use FishNet's DefaultPrefabObjects auto collection. Register explicitly
                // as well so a batch scene build does not depend on a delayed AssetPostprocessor pass.
                var collection = AssetDatabase.LoadAssetAtPath<DefaultPrefabObjects>(PrefabCollectionPath);
                if (collection == null)
                    throw new System.InvalidOperationException($"Missing FishNet prefab collection: {PrefabCollectionPath}");
                collection.AddObject(prefab.GetComponent<NetworkObject>(), checkForDuplicates: true);
                // FishNet sorts the default collection by these hashes on startup. Use its own
                // editor hash routine, exactly as its automatic prefab generator does.
                var hashPrefabs = typeof(DefaultPrefabObjects).GetMethod("SetAssetPathHashes",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? throw new System.MissingMethodException(typeof(DefaultPrefabObjects).FullName, "SetAssetPathHashes");
                hashPrefabs.Invoke(collection, new object[] { 0 });
                EditorUtility.SetDirty(collection);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void SetField(Object target, string name, System.Action<SerializedProperty> assign)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(name)
                ?? throw new System.MissingFieldException(target.GetType().Name, name);
            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
