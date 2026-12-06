using System.Linq;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BuyucuArena.Tests.Assets
{
    /// <summary>The Mage's staff must stay clear of the wide hat brim while walking and running.</summary>
    public sealed class StaffClearanceTests
    {
        private const string PrefabPath = "Assets/_Project/Characters/MageVisual.prefab";
        private const string ControllerPath = "Assets/_Project/Characters/Animation/PlayerAnimator.controller";
        private const float MinClearance = 0.2f;
        private const int Samples = 30;

        [TestCase("Walking_A")]
        [TestCase("Running_A")]
        public void Staff_StaysClearOfHat(string clipSuffix)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            Assert.That(controller, Is.Not.Null, ControllerPath);
            var clip = controller.animationClips.First(c => c.name.EndsWith(clipSuffix) && !c.name.StartsWith("__preview__"));

            var go = Object.Instantiate(prefab);
            var baked = new Mesh();
            try
            {
                var mage = go.transform.Find(MageVisualBuilder.MageObjectName).gameObject;
                var staff = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "Staff");
                var hat = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Mage_Hat");
                var staffMeshes = staff.GetComponentsInChildren<MeshFilter>(true);

                float min = float.MaxValue;
                for (int i = 0; i <= Samples; i++)
                {
                    clip.SampleAnimation(mage, clip.length * i / Samples);
                    hat.BakeMesh(baked, true);
                    var hatToWorld = hat.transform.localToWorldMatrix;
                    var hatPoints = baked.vertices.Select(v => hatToWorld.MultiplyPoint3x4(v)).ToArray();
                    foreach (var filter in staffMeshes)
                    {
                        var bounds = filter.sharedMesh.bounds;
                        Vector3 a = filter.transform.TransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
                        Vector3 b = filter.transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                        foreach (var p in hatPoints)
                            min = Mathf.Min(min, DistanceToSegment(p, a, b));
                    }
                }

                Assert.That(min, Is.GreaterThanOrEqualTo(MinClearance),
                    $"Staff comes {min:F2} m from the hat during {clip.name}.");
            }
            finally
            {
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(go);
            }
        }

        private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }
    }
}
