using BuyucuArena.Pickups;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class PickupSceneBuilder
    {
        public static void ConfigureScene(GameObject systems)
        {
            var world = systems.AddComponent<PickupWorld>();
            var serialized = new SerializedObject(world);
            var crates = serialized.FindProperty("crates");
            crates.arraySize = PickupRules.CrateCount;
            for (int i = 0; i < crates.arraySize; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"BreakableCrate_{i}";
                cube.transform.SetParent(systems.transform, false);
                cube.transform.position = PickupLayout.Crates[i] + Vector3.up * (PickupLayout.CrateSize * 0.5f);
                cube.transform.localScale = Vector3.one * PickupLayout.CrateSize;
                var crate = cube.AddComponent<BreakableCrate>();
                var crateData = new SerializedObject(crate);
                crateData.FindProperty("index").intValue = i;
                crateData.ApplyModifiedPropertiesWithoutUndo();
                crates.GetArrayElementAtIndex(i).objectReferenceValue = crate;
            }
            var points = serialized.FindProperty("points");
            points.arraySize = PickupRules.PointCount;
            for (int i = 0; i < points.arraySize; i++)
            {
                var point = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                point.name = $"PotionPoint_{i}";
                Object.DestroyImmediate(point.GetComponent<Collider>());
                point.transform.SetParent(systems.transform, false);
                point.transform.position = PickupLayout.Point(i) + Vector3.up * 0.5f;
                point.transform.localScale = Vector3.one * 0.5f;
                points.GetArrayElementAtIndex(i).objectReferenceValue = point;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
