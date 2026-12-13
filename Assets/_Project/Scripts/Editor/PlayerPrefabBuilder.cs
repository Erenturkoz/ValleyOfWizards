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
    /// Builds the player prefab (capsule collider, animated class-tinted KayKit Mage under
    /// Graphics/Model) and its movement settings asset. Also rebuilds the Mage class materials,
    /// the player Animator Controller and the network-free MageVisual prefab.
    /// Menu: Buyucu Arena → Build Player Prefab.
    /// </summary>
    public static class PlayerPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        public const string SettingsPath = "Assets/_Project/Settings/MovementSettings.asset";
        public const string CombatSettingsPath = "Assets/_Project/Settings/CombatSettings.asset";
        private const string InputActionsPath = "Assets/_Project/Input/PlayerControls.inputactions";

        /// <summary>Built-in tag on the player root; the camera's obstacle avoidance ignores it.</summary>
        public const string PlayerTag = "Player";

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

            var classMaterials = ClassTextureBuilder.BuildClassMaterials();
            var staffMaterial = ClassTextureBuilder.LoadOrCreateBaseMaterial();
            var animatorController = CharacterAnimatorBuilder.LoadOrCreatePlayerController();
            DeleteLegacyBodyMaterials();

            var root = new GameObject("Player");
            root.tag = PlayerTag;
            var controller = root.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 1f, 0f);

            var graphics = new GameObject("Graphics").transform;
            graphics.SetParent(root.transform, false);
            var model = new GameObject(FeedbackAssetBuilder.ModelPivotName).transform;
            model.SetParent(graphics, false);
            var mage = MageVisualBuilder.Create(model, classMaterials[0], staffMaterial, animatorController);

            var cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(graphics, false);
            cameraTarget.localPosition = new Vector3(0f, 1.6f, 0f);

            var networkObject = root.AddComponent<NetworkObject>();
            var input = root.AddComponent<PlayerInputReader>();
            var motor = root.AddComponent<NetworkPlayerMotor>();
            var combat = root.AddComponent<PlayerCombat>();
            var progression = root.AddComponent<PlayerProgression>();
            root.AddComponent<BuyucuArena.Audio.CombatSounds>();
            SetField(progression, "settings", p => p.objectReferenceValue = progressionSettings);
            var status = root.AddComponent<PlayerStatus>();
            SetField(status, "catalog", p => p.objectReferenceValue = elementCatalog);
            var cameraBinder = root.AddComponent<PlayerCameraBinder>();
            root.AddComponent<PlayerAim>();
            root.AddComponent<SpellLoadout>();
            var caster = root.AddComponent<PlayerCaster>();
            root.AddComponent<PlayerDash>();
            root.AddComponent<GroundAimPreview>();
            var appearance = root.AddComponent<PlayerAppearance>();
            var animationDriver = root.AddComponent<PlayerAnimationDriver>();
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
            ConfigureAppearance(appearance, mage, classMaterials);
            ConfigureAnimation(animationDriver, mage, graphics, model, combat, motor, settings);
            FeedbackAssetBuilder.ConfigureLevelVisuals(root);
            MageVisualBuilder.Validate(root.transform, mage);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Object.DestroyImmediate(root);
            Debug.Log($"[PlayerPrefabBuilder] Saved {PrefabPath}");
            MageVisualBuilder.BuildPrefab(classMaterials[0], staffMaterial, animatorController);
            return prefab;
        }

        private static void ConfigureAppearance(PlayerAppearance appearance, GameObject mage, Material[] materials)
        {
            if (materials == null || materials.Length != ClassPalette.KitCount)
                throw new System.InvalidOperationException("[PlayerPrefabBuilder] Expected one Mage class material per kit.");
            var body = MageVisualBuilder.BodyRenderer(mage);
            var parts = System.Array.FindAll(MageVisualBuilder.SkinnedRenderers(mage), r => r != body);

            SetField(appearance, "body", p => p.objectReferenceValue = body);
            SetField(appearance, "bodyParts", p =>
            {
                p.arraySize = parts.Length;
                for (int i = 0; i < parts.Length; i++)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            });
            SetField(appearance, "classMaterials", p =>
            {
                p.arraySize = materials.Length;
                for (int kit = 0; kit < materials.Length; kit++)
                    p.GetArrayElementAtIndex(kit).objectReferenceValue = materials[kit];
            });
        }

        private static void ConfigureAnimation(PlayerAnimationDriver driver, GameObject mage, Transform graphics,
            Transform model, PlayerCombat combat, NetworkPlayerMotor motor, MovementSettings settings)
        {
            var animator = mage.GetComponent<Animator>();
            if (animator == null)
                throw new System.InvalidOperationException("[PlayerPrefabBuilder] Mage has no Animator.");
            SetField(driver, "animator", p => p.objectReferenceValue = animator);
            SetField(driver, "graphics", p => p.objectReferenceValue = graphics);
            SetField(driver, "modelPivot", p => p.objectReferenceValue = model);
            SetField(driver, "combat", p => p.objectReferenceValue = combat);
            SetField(driver, "motor", p => p.objectReferenceValue = motor);
            SetField(driver, "movement", p => p.objectReferenceValue = settings);
            // Ground and obstacles share the Default layer in Arena_Dev.
            SetField(driver, "groundMask", p => p.intValue = 1 << 0);
        }

        /// <summary>Plan 5's flat-colour capsule materials, replaced by the Mage class materials.</summary>
        private static void DeleteLegacyBodyMaterials()
        {
            for (int kit = 0; kit < ClassPalette.KitCount; kit++)
            {
                string path = $"{FeedbackAssetBuilder.EffectsFolder}/Materials/PlayerBodyClass{kit}.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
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
            if (settings != null)
                // Keep play-test tuning; fields missing from older assets load with their initialisers.
                return settings;
            settings = ScriptableObject.CreateInstance<MovementSettings>();
            settings.JumpHeight = 1.2f;
            settings.DoubleJumpHeight = 1.0f;
            settings.AirControl = 0.6f;
            settings.CoyoteTime = 0.1f;
            settings.JumpBufferTime = 0.1f;
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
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

