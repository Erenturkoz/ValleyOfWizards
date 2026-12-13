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
    /// Builds the Generic Animator Controllers for KayKit Rig_Medium characters in code.
    /// Parameters (shared): Speed, Grounded, VerticalSpeed, DashKit and the triggers DoubleJump, Dodge,
    /// Cast, Hit, Death, Spawn. The Dodge trigger plays the dash pose chosen by DashKit (Dash0..Dash4, one per
    /// class). Root motion stays off; PlayerAnimationDriver feeds the values.
    /// Controllers are rebuilt in place, so their GUIDs and references survive reruns.
    /// </summary>
    public static class CharacterAnimatorBuilder
    {
        public const string AnimationFolder = ClassTextureBuilder.CharactersFolder + "/Animation";
        public const string PlayerControllerPath = AnimationFolder + "/PlayerAnimator.controller";
        public const string DummyControllerPath = AnimationFolder + "/DummyAnimator.controller";

        public const string Speed = "Speed";
        public const string Grounded = "Grounded";
        public const string VerticalSpeed = "VerticalSpeed";
        public const string DoubleJump = "DoubleJump";
        public const string Dodge = "Dodge";
        public const string DashKit = "DashKit";
        public const string Cast = "Cast";
        public const string Hit = "Hit";
        public const string Death = "Death";
        public const string Spawn = "Spawn";

        private const string UpperBodyBone = "spine";

        /// <summary>
        /// One dash pose per kit (0 Ateş, 1 Buz, 2 Fırtına, 3 Su, 4 Toprak). The imported Rig_Medium packs have no
        /// dodge or roll clip, so each class reuses a movement clip at its own speed: a lunge, a glide, a
        /// materialising pose, a hop and a stomp. Seconds = how long the whole clip takes to play.
        /// </summary>
        private readonly struct DashPose
        {
            public readonly string Clip;
            public readonly bool Movement;
            public readonly float Seconds;
            /// <summary>Used when the pack's clip list does not carry <see cref="Clip"/>.</summary>
            public readonly string Fallback;
            /// <summary>Normalised point of the clip the state starts at (the late part of a drop is its landing).</summary>
            public readonly float StartAt;
            public DashPose(string clip, bool movement, float seconds, string fallback = null, float startAt = 0f)
            {
                Clip = clip; Movement = movement; Seconds = seconds; Fallback = fallback; StartAt = startAt;
            }
        }

        private static readonly DashPose[] DashPoses =
        {
            new("Running_B", true, 0.30f),
            new("Jump_Idle", true, 0.50f),
            new("Spawn_Air", false, 0.40f, "Spawn_Ground", 0.6f),
            new("Jump_Start", true, 0.30f),
            new("Jump_Land", true, 0.45f),
        };

        [MenuItem("Buyucu Arena/Build Character Animators")]
        public static void BuildFromMenu()
        {
            LoadOrCreatePlayerController();
            LoadOrCreateDummyController();
        }

        public static AnimatorController LoadOrCreatePlayerController()
        {
            var clips = new ClipSet();
            var controller = PrepareController(PlayerControllerPath);

            controller.AddLayer("Base Layer");
            var baseMachine = controller.layers[0].stateMachine;
            BuildLocomotion(controller, baseMachine, clips);

            controller.AddLayer("Action");
            var layers = controller.layers;
            layers[1].defaultWeight = 1f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[1].avatarMask = CreateUpperBodyMask(controller);
            controller.layers = layers;
            BuildActions(controller.layers[1].stateMachine, clips);

            ValidateBindings(clips.General("Idle_A"), clips.Movement("Running_A"));
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        public static AnimatorController LoadOrCreateDummyController()
        {
            var clips = new ClipSet();
            var controller = PrepareController(DummyControllerPath);
            controller.AddLayer("Base Layer");
            var machine = controller.layers[0].stateMachine;

            var idle = AddState(machine, "Idle", clips.General("Idle_A"), new Vector2(300, 100));
            var hit = AddState(machine, "Hit", clips.General("Hit_A"), new Vector2(550, 0));
            var death = AddState(machine, "Death", clips.General("Death_A"), new Vector2(550, 100));
            var spawn = AddState(machine, "Spawn", clips.General("Spawn_Ground"), new Vector2(550, 200));
            machine.defaultState = idle;

            AnyState(machine, hit, Hit, 0.05f, canTransitionToSelf: true);
            ExitTo(hit, idle, 0.85f, 0.15f);
            AnyState(machine, death, Death, 0.1f, canTransitionToSelf: false);
            AnyState(machine, spawn, Spawn, 0f, canTransitionToSelf: false);
            ExitTo(spawn, idle, 0.9f, 0.15f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // ------------------------------------------------------------------ player layers

        private static void BuildLocomotion(AnimatorController controller, AnimatorStateMachine machine, ClipSet clips)
        {
            var locomotion = machine.AddState("Locomotion", new Vector3(300, 100));
            var tree = new BlendTree
            {
                name = "LocomotionBlend",
                blendType = BlendTreeType.Simple1D,
                blendParameter = Speed,
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(clips.General("Idle_A"), 0f);
            tree.AddChild(clips.Movement("Walking_A"), 2f);
            tree.AddChild(clips.Movement("Running_A"), 4f);
            tree.useAutomaticThresholds = false;
            locomotion.motion = tree;
            machine.defaultState = locomotion;

            var jumpStart = AddState(machine, "JumpStart", clips.Movement("Jump_Start"), new Vector2(600, 0));
            var jumpAir = AddState(machine, "JumpAir", clips.Movement("Jump_Idle"), new Vector2(850, 100));
            var jumpLand = AddState(machine, "JumpLand", clips.Movement("Jump_Land"), new Vector2(600, 200));
            jumpLand.speed = 1.5f;
            var doubleJump = AddState(machine, "DoubleJump", clips.Movement("Jump_Start"), new Vector2(850, -50));
            doubleJump.speed = 1.8f;
            var dashes = new AnimatorState[DashPoses.Length];
            for (int kit = 0; kit < dashes.Length; kit++)
            {
                var pose = DashPoses[kit];
                var clip = pose.Movement ? clips.Movement(pose.Clip, pose.Fallback) : clips.General(pose.Clip, pose.Fallback);
                dashes[kit] = AddState(machine, "Dash" + kit, clip, new Vector2(300 + 220 * kit, -100));
                // The whole clip plays in about the dash time plus a short recovery.
                dashes[kit].speed = clip.length * (1f - pose.StartAt) / pose.Seconds;
            }
            var spawn = AddState(machine, "Spawn", clips.General("Spawn_Ground"), new Vector2(50, 0));
            var death = AddState(machine, "Death", clips.General("Death_A"), new Vector2(50, 200));

            TakeOff(locomotion, jumpStart);
            // Jumping again right after landing or spawning must not wait for those clips to end.
            TakeOff(jumpLand, jumpStart);
            TakeOff(spawn, jumpStart);
            var fallOff = To(locomotion, jumpAir, 0.2f);
            fallOff.AddCondition(AnimatorConditionMode.IfNot, 0f, Grounded);
            fallOff.AddCondition(AnimatorConditionMode.Less, -2f, VerticalSpeed);

            ExitTo(jumpStart, jumpAir, 0.85f, 0.1f);
            Land(jumpStart, jumpLand);
            Land(jumpAir, jumpLand);
            ExitTo(doubleJump, jumpAir, 0.85f, 0.1f);
            Land(doubleJump, jumpLand);
            ExitTo(jumpLand, locomotion, 0.4f, 0.15f);

            foreach (var dash in dashes)
            {
                var dashGround = ExitTo(dash, locomotion, 0.85f, 0.12f);
                dashGround.AddCondition(AnimatorConditionMode.If, 0f, Grounded);
                var dashAir = ExitTo(dash, jumpAir, 0.85f, 0.12f);
                dashAir.AddCondition(AnimatorConditionMode.IfNot, 0f, Grounded);
            }
            ExitTo(spawn, locomotion, 0.9f, 0.15f);

            AnyState(machine, doubleJump, DoubleJump, 0.05f, canTransitionToSelf: false);
            // canTransitionToSelf: Water's second charge restarts its own pose, and a new press never waits for the old clip.
            for (int kit = 0; kit < dashes.Length; kit++)
            {
                var toDash = AnyState(machine, dashes[kit], Dodge, 0.05f, canTransitionToSelf: true);
                toDash.AddCondition(AnimatorConditionMode.Equals, kit, DashKit);
                // Not the state's cycle offset: that shifts the sampled pose but not the exit time.
                toDash.offset = DashPoses[kit].StartAt;
            }
            AnyState(machine, spawn, Spawn, 0f, canTransitionToSelf: false);
            AnyState(machine, death, Death, 0.1f, canTransitionToSelf: false);
        }

        private static void BuildActions(AnimatorStateMachine machine, ClipSet clips)
        {
            // Write Defaults off: the empty state must leave the base layer's pose untouched.
            var empty = machine.AddState("Empty", new Vector3(300, 100));
            empty.writeDefaultValues = false;
            machine.defaultState = empty;

            var cast = AddState(machine, "Cast", clips.General("Throw"), new Vector2(600, 0));
            cast.speed = 1.4f;
            cast.writeDefaultValues = false;
            var hit = AddState(machine, "Hit", clips.General("Hit_A"), new Vector2(600, 200));
            hit.writeDefaultValues = false;

            AnyState(machine, cast, Cast, 0.05f, canTransitionToSelf: true);
            ExitTo(cast, empty, 0.85f, 0.15f);
            AnyState(machine, hit, Hit, 0.05f, canTransitionToSelf: true);
            ExitTo(hit, empty, 0.8f, 0.15f);
        }

        private static AvatarMask CreateUpperBodyMask(AnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.MageModel)
                ?? throw new InvalidOperationException($"[CharacterAnimatorBuilder] Missing {KayKitPaths.MageModel}. Run KayKitImporter.Import first.");
            var transforms = model.GetComponentsInChildren<Transform>(true);
            var spine = transforms.FirstOrDefault(t => t.name == UpperBodyBone)
                ?? throw new InvalidOperationException(
                    $"[CharacterAnimatorBuilder] Bone '{UpperBodyBone}' not found in {KayKitPaths.MageModel}. Bones: {string.Join(", ", transforms.Select(t => t.name))}");

            var mask = new AvatarMask { name = "UpperBody" };
            for (int part = 0; part < (int)AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)part, false);
            mask.transformCount = transforms.Length;
            for (int i = 0; i < transforms.Length; i++)
            {
                mask.SetTransformPath(i, AnimationUtility.CalculateTransformPath(transforms[i], model.transform));
                mask.SetTransformActive(i, transforms[i].IsChildOf(spine));
            }
            AssetDatabase.AddObjectToAsset(mask, controller);
            return mask;
        }

        // ------------------------------------------------------------------ controller plumbing

        private static AnimatorController PrepareController(string path)
        {
            if (!AssetDatabase.IsValidFolder(ClassTextureBuilder.CharactersFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Characters");
            if (!AssetDatabase.IsValidFolder(AnimationFolder))
                AssetDatabase.CreateFolder(ClassTextureBuilder.CharactersFolder, "Animation");

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            controller.layers = Array.Empty<AnimatorControllerLayer>();
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (sub != null && sub != controller)
                    Object.DestroyImmediate(sub, true);
            }

            controller.AddParameter(Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(Grounded, AnimatorControllerParameterType.Bool);
            controller.AddParameter(VerticalSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(DashKit, AnimatorControllerParameterType.Int);
            foreach (string trigger in new[] { DoubleJump, Dodge, Cast, Hit, Death, Spawn })
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            var parameters = controller.parameters;
            foreach (var p in parameters)
                if (p.name == Grounded) p.defaultBool = true;
            controller.parameters = parameters;
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion, Vector2 position)
        {
            var state = machine.AddState(name, position);
            state.motion = motion;
            return state;
        }

        private static AnimatorStateTransition To(AnimatorState from, AnimatorState to, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.hasFixedDuration = true;
            return t;
        }

        private static AnimatorStateTransition ExitTo(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = exitTime;
            t.duration = duration;
            t.hasFixedDuration = true;
            return t;
        }

        private static void TakeOff(AnimatorState from, AnimatorState jumpStart)
        {
            var t = To(from, jumpStart, 0.08f);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, Grounded);
            t.AddCondition(AnimatorConditionMode.Greater, 0.5f, VerticalSpeed);
        }

        private static void Land(AnimatorState from, AnimatorState land)
        {
            var t = To(from, land, 0.05f);
            t.AddCondition(AnimatorConditionMode.If, 0f, Grounded);
            t.AddCondition(AnimatorConditionMode.Less, 0.5f, VerticalSpeed);
        }

        private static AnimatorStateTransition AnyState(AnimatorStateMachine machine, AnimatorState to, string trigger, float duration, bool canTransitionToSelf)
        {
            var t = machine.AddAnyStateTransition(to);
            t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            t.hasExitTime = false;
            t.duration = duration;
            t.hasFixedDuration = true;
            t.canTransitionToSelf = canTransitionToSelf;
            return t;
        }

        /// <summary>Fails loudly if Rig_Medium clip paths do not resolve on the Mage hierarchy.</summary>
        private static void ValidateBindings(params AnimationClip[] clips)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.MageModel);
            if (model == null) return;
            foreach (var clip in clips)
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                if (bindings.Length == 0)
                    throw new InvalidOperationException($"[CharacterAnimatorBuilder] Clip '{clip.name}' has no curves.");
                var missing = bindings.Select(b => b.path).Distinct()
                    .Where(p => p.Length > 0 && model.transform.Find(p) == null).ToList();
                int total = bindings.Select(b => b.path).Distinct().Count();
                if (missing.Count * 2 > total)
                    throw new InvalidOperationException(
                        $"[CharacterAnimatorBuilder] {missing.Count}/{total} curve paths of '{clip.name}' do not exist on {KayKitPaths.MageModel} " +
                        $"(e.g. '{missing[0]}'). The rig hierarchies differ.");
            }
        }

        /// <summary>Looks up imported clips by name ("Idle_A" or "Rig|Idle_A"), ignoring preview clips.</summary>
        private sealed class ClipSet
        {
            private readonly Dictionary<string, AnimationClip> _general = Load(KayKitPaths.RigGeneral);
            private readonly Dictionary<string, AnimationClip> _movement = Load(KayKitPaths.RigMovement);

            public AnimationClip General(string name) => Get(_general, KayKitPaths.RigGeneral, name);
            public AnimationClip Movement(string name) => Get(_movement, KayKitPaths.RigMovement, name);

            public AnimationClip General(string name, string fallback) =>
                fallback != null && !_general.ContainsKey(name) ? General(fallback) : General(name);

            public AnimationClip Movement(string name, string fallback) =>
                fallback != null && !_movement.ContainsKey(name) ? Movement(fallback) : Movement(name);

            private static Dictionary<string, AnimationClip> Load(string path)
            {
                var clips = new Dictionary<string, AnimationClip>();
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is not AnimationClip clip || clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                        continue;
                    int bar = clip.name.LastIndexOf('|');
                    clips[bar >= 0 ? clip.name.Substring(bar + 1) : clip.name] = clip;
                }
                return clips;
            }

            private static AnimationClip Get(Dictionary<string, AnimationClip> clips, string path, string name)
            {
                if (clips.TryGetValue(name, out var clip)) return clip;
                string found = clips.Count == 0 ? "none (run KayKitImporter.Import)" : string.Join(", ", clips.Keys);
                throw new InvalidOperationException($"[CharacterAnimatorBuilder] Clip '{name}' not found in {path}. Found: {found}.");
            }
        }
    }
}
