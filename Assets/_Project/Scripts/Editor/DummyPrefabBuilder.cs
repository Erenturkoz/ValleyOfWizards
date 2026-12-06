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
            // Same tag as players so the camera's obstacle avoidance never pulls in for a dummy.
            root.tag = PlayerPrefabBuilder.PlayerTag;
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
                var model = new GameObject(FeedbackAssetBuilder.ModelPivotName).transform;
                model.SetParent(graphics, false);
                var skeletons = CreateSkeletons(model, LoadOrCreateSkeletonMaterial(),
                    CharacterAnimatorBuilder.LoadOrCreateDummyController());
                FeedbackAssetBuilder.ConfigurePlayer(root);
                var appearance = root.AddComponent<DummyAppearance>();
                SetField(appearance, "skeletons", p =>
                {
                    p.arraySize = skeletons.Length;
                    for (int i = 0; i < skeletons.Length; i++)
                        p.GetArrayElementAtIndex(i).objectReferenceValue = skeletons[i];
                });
                SetField(appearance, "combat", p => p.objectReferenceValue = combat);
                SetField(appearance, "damageFlash", p => p.objectReferenceValue = root.GetComponent<BuyucuArena.Feedback.DamageFlash>());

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

        public const string SkeletonMaterialPath = ClassTextureBuilder.MaterialsFolder + "/Skeleton.mat";

        private static Material LoadOrCreateSkeletonMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(KayKitPaths.SkeletonTexture)
                ?? throw new System.InvalidOperationException($"[DummyPrefabBuilder] Missing {KayKitPaths.SkeletonTexture}. Run KayKitImporter.Import first.");
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new System.InvalidOperationException("[DummyPrefabBuilder] URP Lit shader not found.");
            if (!AssetDatabase.IsValidFolder(ClassTextureBuilder.MaterialsFolder))
                throw new System.InvalidOperationException($"[DummyPrefabBuilder] Missing folder {ClassTextureBuilder.MaterialsFolder}.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(SkeletonMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, SkeletonMaterialPath);
            }
            else if (material.shader != shader) material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Places all skeleton variants under the pivot (2 m tall, feet on the ground); only the first stays active.</summary>
        private static GameObject[] CreateSkeletons(Transform pivot, Material material, UnityEditor.Animations.AnimatorController controller)
        {
            var models = KayKitPaths.SkeletonModels;
            var result = new GameObject[models.Length];
            for (int i = 0; i < models.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(models[i])
                    ?? throw new System.InvalidOperationException($"[DummyPrefabBuilder] Missing {models[i]}. Run KayKitImporter.Import first.");
                var skeleton = Object.Instantiate(asset, pivot, false);
                skeleton.name = System.IO.Path.GetFileNameWithoutExtension(models[i]);
                skeleton.transform.localPosition = Vector3.zero;
                skeleton.transform.localRotation = Quaternion.identity;

                var renderers = skeleton.GetComponentsInChildren<Renderer>(true);
                var skinned = MageVisualBuilder.SkinnedRenderers(skeleton);
                if (skinned.Length == 0)
                    throw new System.InvalidOperationException($"[DummyPrefabBuilder] {models[i]} has no SkinnedMeshRenderer.");
                Bounds raw = MageVisualBuilder.Measure(pivot, skinned);
                if (raw.size.y <= 0.01f)
                    throw new System.InvalidOperationException($"[DummyPrefabBuilder] {models[i]} measured {raw.size.y:F3} m tall.");
                float scale = MageVisualBuilder.TargetHeight / raw.size.y;
                skeleton.transform.localScale *= scale;
                skeleton.transform.localPosition = new Vector3(0f, -raw.min.y * scale, 0f);
                MageVisualBuilder.Validate(pivot, skeleton);

                foreach (var r in renderers)
                {
                    int slots = r is SkinnedMeshRenderer s && s.sharedMesh != null ? s.sharedMesh.subMeshCount
                        : Mathf.Max(1, r.sharedMaterials.Length);
                    var materials = new Material[slots];
                    for (int m = 0; m < slots; m++) materials[m] = material;
                    r.sharedMaterials = materials;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }

                var animator = skeleton.GetComponent<Animator>();
                if (animator == null) animator = skeleton.AddComponent<Animator>();
                if (animator.avatar == null)
                    animator.avatar = System.Linq.Enumerable.FirstOrDefault(
                        System.Linq.Enumerable.OfType<Avatar>(AssetDatabase.LoadAllAssetsAtPath(models[i])));
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                ValidateBindings(models[i], skeleton.transform);
                skeleton.SetActive(i == 0);
                result[i] = skeleton;
            }
            return result;
        }

        /// <summary>Fails loudly if the Rig_Medium idle clip does not resolve on the skeleton hierarchy.</summary>
        private static void ValidateBindings(string model, Transform skeleton)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(KayKitPaths.RigGeneral))
            {
                if (asset is not AnimationClip clip || !clip.name.EndsWith("Idle_A")) continue;
                var paths = new System.Collections.Generic.HashSet<string>();
                foreach (var b in AnimationUtility.GetCurveBindings(clip)) paths.Add(b.path);
                int missing = 0;
                string example = null;
                foreach (var path in paths)
                {
                    if (path.Length == 0 || skeleton.Find(path) != null) continue;
                    missing++;
                    example ??= path;
                }
                if (missing * 2 > paths.Count)
                    throw new System.InvalidOperationException(
                        $"[DummyPrefabBuilder] {missing}/{paths.Count} curve paths of '{clip.name}' do not exist on {model} (e.g. '{example}'). The rig hierarchies differ.");
                return;
            }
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
