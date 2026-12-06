using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public class KayKitImportSettings : AssetPostprocessor
    {
        static readonly string[] LoopPrefixes = { "Idle_", "Walking_", "Running_" };
        const string LoopExact = "Jump_Idle";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(KayKitPaths.Root, StringComparison.Ordinal)) return;
            Apply((ModelImporter)assetImporter, assetPath);
        }

        public static void ApplyToAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { KayKitPaths.Root });
            // Mage first so its avatar exists for CopyFromOther.
            var paths = guids.Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p == KayKitPaths.MageModel ? 0 : 1);
            foreach (string path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                Apply(importer, path);
                importer.SaveAndReimport();
            }
        }

        static bool IsRig(string path) => path == KayKitPaths.RigGeneral || path == KayKitPaths.RigMovement;

        static void Apply(ModelImporter importer, string path)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.globalScale = 1f;
            importer.animationType = ModelImporterAnimationType.None;

            bool isCharacter = path == KayKitPaths.MageModel || Array.IndexOf(KayKitPaths.SkeletonModels, path) >= 0;
            if (isCharacter)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
            }
            else if (IsRig(path))
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
                var mageAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(KayKitPaths.MageModel);
                if (mageAvatar != null)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    importer.sourceAvatar = mageAvatar;
                }
                ApplyLoopFlags(importer);
            }
            else
            {
                importer.importAnimation = false;
            }
        }

        static void ApplyLoopFlags(ModelImporter importer)
        {
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;

            foreach (ModelImporterClipAnimation clip in clips)
            {
                string name = clip.name;
                int bar = name.LastIndexOf('|');
                string shortName = bar >= 0 ? name.Substring(bar + 1) : name;
                clip.loopTime = shortName == LoopExact || LoopPrefixes.Any(p => shortName.StartsWith(p, StringComparison.Ordinal));
                clip.loopPose = clip.loopTime;
                clip.lockRootRotation = false;
                clip.lockRootHeightY = false;
                clip.lockRootPositionXZ = false;
            }

            importer.clipAnimations = clips;
        }
    }
}
