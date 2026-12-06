using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Places the KayKit Mage (+ staff in the right hand slot, Animator with the player
    /// controller) under a pivot: faces it +Z, scales it to <see cref="TargetHeight"/> and puts
    /// its feet on the pivot. Also saves the network-free MageVisual prefab used by the lobby.
    /// </summary>
    public static class MageVisualBuilder
    {
        public const string PrefabPath = ClassTextureBuilder.CharactersFolder + "/MageVisual.prefab";
        public const string MageObjectName = "Mage";
        public const string BodyRendererName = "Mage_Body";
        public const float TargetHeight = 2f;
        public const float MinHeight = 1.6f;
        public const float MaxHeight = 2.2f;
        public const float MaxBaseOffset = 0.05f;

        /// <summary>
        /// Staff pose: the fbx(unity) staff runs along its own +Y (orb end) with its butt at its
        /// origin. The hand bone's axes vary through the clips, so instead of a guessed local
        /// rotation the builder samples Idle_A, points the staff up tilted
        /// <see cref="StaffForwardTiltDegrees"/> forward, slides it so the hand holds it
        /// <see cref="StaffGripHeight"/> up the shaft, and keeps the resulting local pose under
        /// handslot.r. The hat brim is wider than the hand's reach, so an upright staff pokes
        /// through it when walking; these values were picked by sampling Walking_A/Running_A
        /// against the baked hat mesh (see StaffClearanceTests).
        /// </summary>
        public const float StaffForwardTiltDegrees = 30f;
        /// <summary>Where the hand holds the staff, in the staff model's own units up its +Y axis.</summary>
        public const float StaffGripHeight = 0.5f;

        private static readonly string[] RightHandNames = { "handslot.r", "hand.r", "Hand.R", "hand_r", "Hand_R" };

        /// <summary>Instantiates and fits the Mage under <paramref name="pivot"/>; returns the Mage root.</summary>
        public static GameObject Create(Transform pivot, Material classMaterial, Material staffMaterial, AnimatorController controller)
        {
            if (pivot == null) throw new ArgumentNullException(nameof(pivot));
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.MageModel)
                ?? throw new InvalidOperationException($"[MageVisualBuilder] Missing {KayKitPaths.MageModel}. Run KayKitImporter.Import first.");
            var staffAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.StaffModel)
                ?? throw new InvalidOperationException($"[MageVisualBuilder] Missing {KayKitPaths.StaffModel}. Run KayKitImporter.Import first.");

            var mage = Object.Instantiate(modelAsset, pivot, false);
            mage.name = MageObjectName;
            mage.transform.localPosition = Vector3.zero;

            var skinned = SkinnedRenderers(mage);
            if (skinned.Length == 0)
                throw new InvalidOperationException($"[MageVisualBuilder] {KayKitPaths.MageModel} has no SkinnedMeshRenderer.");
            var hand = FindRightHand(mage.transform);

            // Bones named ".r" are the character's right; facing +Z, the right side is +X.
            if (pivot.InverseTransformPoint(hand.position).x < 0f)
                mage.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * mage.transform.localRotation;

            Bounds raw = Measure(pivot, skinned);
            if (raw.size.y <= 0.01f)
                throw new InvalidOperationException($"[MageVisualBuilder] Mage measured {raw.size.y:F3} m tall; mesh data missing?");
            if (raw.size.y < 1.1f * raw.size.z)
                throw new InvalidOperationException(
                    $"[MageVisualBuilder] Mage looks lying down (bounds {raw.size}); check the FBX axis import settings.");

            float scale = TargetHeight / raw.size.y;
            mage.transform.localScale *= scale;
            // Uniform scaling about the pivot origin scales the measured bounds by the same factor.
            mage.transform.localPosition = new Vector3(0f, -raw.min.y * scale, 0f);

            foreach (var r in skinned)
            {
                r.sharedMaterials = Fill(classMaterial, r.sharedMesh != null ? r.sharedMesh.subMeshCount : 1);
                r.updateWhenOffscreen = false;
            }

            var staff = Object.Instantiate(staffAsset, hand, false);
            staff.name = "Staff";
            staff.transform.localPosition = Vector3.zero;
            OrientStaffInIdlePose(mage, staff.transform, controller);
            foreach (var r in staff.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Fill(staffMaterial, r.sharedMaterials.Length == 0 ? 1 : r.sharedMaterials.Length);

            var animator = mage.GetComponent<Animator>();
            if (animator == null) animator = mage.AddComponent<Animator>();
            if (animator.avatar == null)
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(KayKitPaths.MageModel).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            return mage;
        }

        private static void OrientStaffInIdlePose(GameObject mage, Transform staff, AnimatorController controller)
        {
            AnimationClip idle = controller != null
                ? controller.animationClips.FirstOrDefault(c => c != null && c.name.EndsWith("Idle_A") && !c.name.StartsWith("__preview__"))
                : null;
            if (idle == null)
                throw new InvalidOperationException("[MageVisualBuilder] Idle_A clip not found in the player controller; cannot orient the staff.");
            idle.SampleAnimation(mage, 0f);
            Transform root = mage.transform;
            Vector3 up = Quaternion.AngleAxis(StaffForwardTiltDegrees, root.right) * root.up;
            staff.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward, up), up);
            staff.position -= staff.TransformPoint(0f, StaffGripHeight, 0f) - staff.position;
        }

        /// <summary>Saves MageVisual.prefab: pivot → Mage (class 0 material, idle via the player controller).</summary>
        public static GameObject BuildPrefab(Material classMaterial, Material staffMaterial, AnimatorController controller)
        {
            var root = new GameObject("MageVisual");
            try
            {
                var mage = Create(root.transform, classMaterial, staffMaterial, controller);
                Validate(root.transform, mage);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"[MageVisualBuilder] Saved {PrefabPath}");
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Throws unless the Mage is 1.6–2.2 m tall with its lowest point within 5 cm of the pivot.</summary>
        public static void Validate(Transform space, GameObject mage)
        {
            Bounds b = Measure(space, SkinnedRenderers(mage));
            if (b.size.y < MinHeight || b.size.y > MaxHeight || Mathf.Abs(b.min.y) >= MaxBaseOffset)
                throw new InvalidOperationException(
                    $"[MageVisualBuilder] Model bounds out of range: height {b.size.y:F3} m (allowed {MinHeight}–{MaxHeight}), " +
                    $"base y {b.min.y:F3} m (allowed |y| < {MaxBaseOffset}).");
        }

        public static SkinnedMeshRenderer[] SkinnedRenderers(GameObject mage) =>
            mage.GetComponentsInChildren<SkinnedMeshRenderer>(true);

        public static SkinnedMeshRenderer BodyRenderer(GameObject mage)
        {
            var skinned = SkinnedRenderers(mage);
            return skinned.FirstOrDefault(r => r.name == BodyRendererName) ?? skinned.FirstOrDefault()
                ?? throw new InvalidOperationException("[MageVisualBuilder] Mage has no SkinnedMeshRenderer.");
        }

        public static Transform FindRightHand(Transform mage)
        {
            var all = mage.GetComponentsInChildren<Transform>(true);
            foreach (string name in RightHandNames)
            {
                var match = all.FirstOrDefault(t => t.name == name);
                if (match != null) return match;
            }
            throw new InvalidOperationException(
                $"[MageVisualBuilder] No right-hand bone ({string.Join("/", RightHandNames)}) in {KayKitPaths.MageModel}. " +
                $"Bones: {string.Join(", ", all.Select(t => t.name))}");
        }

        /// <summary>
        /// Bounds of the skinned meshes in <paramref name="space"/>, skinned on the CPU from the
        /// current bone transforms (bind pose in the editor), so scale is never ambiguous.
        /// </summary>
        public static Bounds Measure(Transform space, IReadOnlyList<SkinnedMeshRenderer> renderers)
        {
            bool any = false;
            var bounds = new Bounds();
            var vertices = new List<Vector3>();
            foreach (var r in renderers)
            {
                var mesh = r.sharedMesh;
                if (mesh == null) continue;
                mesh.GetVertices(vertices);
                var bones = r.bones;
                var bindposes = mesh.bindposes;
                var weights = mesh.boneWeights;
                bool skinnedMesh = weights.Length == vertices.Count && bones.Length > 0 && bindposes.Length == bones.Length;

                Matrix4x4[] skin = null;
                if (skinnedMesh)
                {
                    skin = new Matrix4x4[bones.Length];
                    for (int i = 0; i < bones.Length; i++)
                        skin[i] = bones[i] != null ? space.worldToLocalMatrix * bones[i].localToWorldMatrix * bindposes[i] : Matrix4x4.zero;
                }
                Matrix4x4 rigid = space.worldToLocalMatrix * r.transform.localToWorldMatrix;

                for (int v = 0; v < vertices.Count; v++)
                {
                    Vector3 p = skinnedMesh ? Skin(skin, weights[v], vertices[v]) : rigid.MultiplyPoint3x4(vertices[v]);
                    if (!any)
                    {
                        bounds = new Bounds(p, Vector3.zero);
                        any = true;
                    }
                    else bounds.Encapsulate(p);
                }
            }
            if (!any)
                throw new InvalidOperationException("[MageVisualBuilder] Could not measure the Mage: no mesh vertices.");
            return bounds;
        }

        private static Vector3 Skin(Matrix4x4[] skin, BoneWeight w, Vector3 v)
        {
            Vector3 p = Vector3.zero;
            if (w.weight0 > 0f) p += skin[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0;
            if (w.weight1 > 0f) p += skin[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1;
            if (w.weight2 > 0f) p += skin[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2;
            if (w.weight3 > 0f) p += skin[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
            float total = w.weight0 + w.weight1 + w.weight2 + w.weight3;
            return total > 0f ? p / total : p;
        }

        private static Material[] Fill(Material material, int count)
        {
            var materials = new Material[Mathf.Max(1, count)];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            return materials;
        }
    }
}
