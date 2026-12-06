using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Movement;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using BuyucuArena.UI;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the placeholder player prefab (capsule + facing marker) and its movement settings asset.
    /// Menu: Buyucu Arena → Build Player Prefab.
    /// </summary>
    public static class PlayerPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        public const string SettingsPath = "Assets/_Project/Settings/MovementSettings.asset";
        public const string CombatSettingsPath = "Assets/_Project/Settings/CombatSettings.asset";
        private const string InputActionsPath = "Assets/_Project/Input/PlayerControls.inputactions";

        [MenuItem("Buyucu Arena/Build Player Prefab")]
        public static GameObject Build()
        {
            var settings = LoadOrCreateSettings();
            var combatSettings = LoadOrCreateCombatSettings();
            var progressionSettings = LoadProgressionSettings();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            const string elementCatalogPath = "Assets/_Project/Elements/ElementCatalog.asset";
            var elementCatalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(elementCatalogPath);
            if (elementCatalog == null)
                throw new System.InvalidOperationException($"Missing element catalog: {elementCatalogPath}. Run SpellAssetBuilder first.");

            var root = new GameObject("Player");
            var controller = root.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 1f, 0f);

            var graphics = new GameObject("Graphics").transform;
            graphics.SetParent(root.transform, false);
            CreateVisual(PrimitiveType.Capsule, "Body", graphics, new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f));
            CreateVisual(PrimitiveType.Cube, "FacingMarker", graphics, new Vector3(0f, 1.5f, 0.45f), new Vector3(0.3f, 0.15f, 0.3f));

            var cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(graphics, false);
            cameraTarget.localPosition = new Vector3(0f, 1.6f, 0f);

            var networkObject = root.AddComponent<NetworkObject>();
            var input = root.AddComponent<PlayerInputReader>();
            var motor = root.AddComponent<NetworkPlayerMotor>();
            var combat = root.AddComponent<PlayerCombat>();
            var progression = root.AddComponent<PlayerProgression>();
            SetField(progression, "settings", p => p.objectReferenceValue = progressionSettings);
            var status = root.AddComponent<PlayerStatus>();
            SetField(status, "catalog", p => p.objectReferenceValue = elementCatalog);
            var cameraBinder = root.AddComponent<PlayerCameraBinder>();
            root.AddComponent<PlayerAim>();
            root.AddComponent<SpellLoadout>();
            var caster = root.AddComponent<PlayerCaster>();
            var appearance = root.AddComponent<PlayerAppearance>();
            SetField(caster, "catalog", p => p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpellCatalog>("Assets/_Project/Spells/SpellCatalog.asset"));
            SetField(caster, "progressionSettings", p => p.objectReferenceValue = progressionSettings);

            SetField(networkObject, "_enablePrediction", p => p.boolValue = true);
            SetField(networkObject, "_graphicalObject", p => p.objectReferenceValue = graphics);
            SetField(input, "actions", p => p.objectReferenceValue = actions);
            SetField(motor, "settings", p => p.objectReferenceValue = settings);
            SetField(combat, "settings", p => p.objectReferenceValue = combatSettings);
            SetField(cameraBinder, "cameraTarget", p => p.objectReferenceValue = cameraTarget);
            KitSetup.ConfigurePlayer(root);
            FeedbackAssetBuilder.ConfigurePlayer(root);
            ConfigureAppearance(root, appearance);
            FeedbackAssetBuilder.ConfigureLevelVisuals(root);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Object.DestroyImmediate(root);
            Debug.Log($"[PlayerPrefabBuilder] Saved {PrefabPath}");
            return prefab;
        }

        private static void ConfigureAppearance(GameObject root, PlayerAppearance appearance)
        {
            var body = root.transform.Find($"Graphics/{FeedbackAssetBuilder.ModelPivotName}/Body")?.GetComponent<Renderer>();
            if (body == null || body.sharedMaterial == null)
                throw new System.InvalidOperationException("[PlayerPrefabBuilder] Missing body renderer or source material after ConfigurePlayer.");

            var source = body.sharedMaterial;
            var materials = new Material[ClassPalette.KitCount];
            for (byte kit = 0; kit < materials.Length; kit++)
            {
                string path = $"{FeedbackAssetBuilder.EffectsFolder}/Materials/PlayerBodyClass{kit}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(source);
                    AssetDatabase.CreateAsset(material, path);
                }
                else
                {
                    // Update in place so repeated builder runs preserve GUIDs and references.
                    material.shader = source.shader;
                    material.CopyPropertiesFromMaterial(source);
                }
                Color color = ClassPalette.ColorOf(kit);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                if (material.HasProperty("_Color")) material.SetColor("_Color", color);
                EditorUtility.SetDirty(material);
                materials[kit] = material;
            }

            SetField(appearance, "body", p => p.objectReferenceValue = body);
            SetField(appearance, "classMaterials", p =>
            {
                p.arraySize = materials.Length;
                for (int kit = 0; kit < materials.Length; kit++)
                    p.GetArrayElementAtIndex(kit).objectReferenceValue = materials[kit];
            });
        }

        public static ProgressionSettings LoadProgressionSettings()
        {
            const string path = ProgressionAssetBuilder.ProgressionSettingsPath;
            var settings = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(path);
            if (settings == null)
                throw new System.InvalidOperationException($"Missing progression settings: {path}. Run SpellAssetBuilder first.");
            return settings;
        }

        public static CombatSettings LoadOrCreateCombatSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CombatSettings>(CombatSettingsPath);
            if (settings != null)
                return settings;
            settings = ScriptableObject.CreateInstance<CombatSettings>();
            AssetDatabase.CreateAsset(settings, CombatSettingsPath);
            return settings;
        }

        private static MovementSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<MovementSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            // Migrate existing generated assets as well as newly created ones.
            settings.JumpHeight = 1.2f;
            settings.DoubleJumpHeight = 1.0f;
            settings.AirControl = 0.6f;
            settings.CoyoteTime = 0.1f;
            settings.JumpBufferTime = 0.1f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void CreateVisual(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale)
        {
            var visual = GameObject.CreatePrimitive(type);
            visual.name = name;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = scale;
        }

        private static void SetField(Object target, string fieldName, System.Action<SerializedProperty> assign)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName)
                ?? throw new System.MissingFieldException(target.GetType().Name, fieldName);
            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

