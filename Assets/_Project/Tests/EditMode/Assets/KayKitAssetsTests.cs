using System.Linq;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Assets
{
    public class KayKitAssetsTests
    {
        static readonly string[] RequiredClips =
        {
            "Idle_A", "Walking_A", "Running_A", "Jump_Start", "Jump_Idle",
            "Jump_Land", "Throw", "Hit_A", "Death_A", "Spawn_Ground",
        };

        static AnimationClip Find(string clipName)
        {
            foreach (string path in new[] { KayKitPaths.RigGeneral, KayKitPaths.RigMovement })
            {
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__") &&
                                         (c.name == clipName || c.name.EndsWith("|" + clipName)));
                if (clip != null) return clip;
            }

            return null;
        }

        [Test]
        public void RequiredClipsExist()
        {
            foreach (string clipName in RequiredClips)
                Assert.IsNotNull(Find(clipName), $"Clip '{clipName}' not found in Rig_Medium FBXs");

            Assert.IsTrue(Find("Idle_A").isLooping, "Idle_A must loop");
        }
    }
}
