using BuyucuArena.Feedback;
using BuyucuArena.Pickups;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class PickupSceneBuilder
    {
        public static void ConfigureScene(GameObject systems)
        {
            var assets = PickupPrefabBuilder.Build();
            var world = systems.AddComponent<PickupWorld>();
            var serialized = new SerializedObject(world);
            var crates = serialized.FindProperty("crates");
            crates.arraySize = PickupRules.CrateCount;
            for (int i = 0; i < crates.arraySize; i++)
            {
                var prefab = assets.Crates[i % assets.Crates.Length];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, systems.transform);
                instance.name = $"BreakableCrate_{i}";
                instance.transform.position = PickupLayout.Crates[i] + Vector3.up * (PickupLayout.CrateSize * 0.5f);
                var crate = instance.GetComponent<BreakableCrate>();
                var crateData = new SerializedObject(crate);
                crateData.FindProperty("index").intValue = i;
                crateData.ApplyModifiedPropertiesWithoutUndo();
                crates.GetArrayElementAtIndex(i).objectReferenceValue = crate;
            }
            var points = serialized.FindProperty("points");
            points.arraySize = PickupRules.PointCount;
            for (int i = 0; i < points.arraySize; i++)
            {
                var instance = (PotionVisual)PrefabUtility.InstantiatePrefab(assets.Potion, systems.transform);
                instance.name = $"PotionPoint_{i}";
                instance.transform.position = PickupLayout.Point(i);
                points.GetArrayElementAtIndex(i).objectReferenceValue = instance;
            }
            serialized.FindProperty("dropPrefab").objectReferenceValue = assets.Potion;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var visuals = systems.AddComponent<PickupVisuals>();
            var visualData = new SerializedObject(visuals);
            visualData.FindProperty("healthBurst").objectReferenceValue = assets.HealthBurst;
            visualData.FindProperty("energyBurst").objectReferenceValue = assets.EnergyBurst;
            visualData.FindProperty("crateBurst").objectReferenceValue = assets.CrateBurst;
            visualData.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
