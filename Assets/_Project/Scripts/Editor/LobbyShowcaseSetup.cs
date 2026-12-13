using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>Adds the client-local lobby showcase to the open scene.</summary>
    public static class LobbyShowcaseSetup
    {
        private const string ObjectName = "LobbyShowcase";

        public static void ConfigureScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MageVisualBuilder.PrefabPath)
                ?? throw new System.InvalidOperationException($"Missing {MageVisualBuilder.PrefabPath}");

            var existing = Object.FindFirstObjectByType<LobbyShowcase>();
            var showcase = existing != null ? existing : new GameObject(ObjectName).AddComponent<LobbyShowcase>();

            var so = new SerializedObject(showcase);
            so.FindProperty("magePrefab").objectReferenceValue = prefab;
            var materials = so.FindProperty("classMaterials");
            materials.arraySize = ClassPalette.KitCount;
            for (int kit = 0; kit < ClassPalette.KitCount; kit++)
            {
                string path = ClassTextureBuilder.ClassMaterialPath(kit);
                materials.GetArrayElementAtIndex(kit).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(path)
                    ?? throw new System.InvalidOperationException($"Missing {path}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
