using BuyucuArena.Elements;
using BuyucuArena.Movement;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class DashAssetBuilder
    {
        public const string Folder = "Assets/_Project/Dashes";

        // SpellAssetBuilder creates the trail/catalog first, then binds these to real kits.
        public static void Build(ZoneDefinition fireTrail)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project", "Dashes");
            Configure("Fire", DashKind.Dash, 5f, 0.20f, 2f, 1, fireTrail);
            Configure("Frost", DashKind.Slide, 7.5f, 0.40f, 2.2f, 1, steer: 90f);
            Configure("Storm", DashKind.Blink, 4.5f, 0f, 2.4f, 1);
            Configure("Water", DashKind.Dash, 3.5f, 0.20f, 2.4f, 2);
            Configure("Earth", DashKind.Dash, 3.5f, 0.25f, 2.5f, 1, slam: true);
        }

        private static void Configure(string name, DashKind kind, float distance, float duration,
            float cooldown, int charges, ZoneDefinition trail = null, float steer = 0f, bool slam = false)
        {
            string path = $"{Folder}/{name}Dash.asset";
            var dash = AssetDatabase.LoadAssetAtPath<DashDefinition>(path);
            if (dash == null)
            {
                dash = ScriptableObject.CreateInstance<DashDefinition>();
                AssetDatabase.CreateAsset(dash, path);
            }
            dash.Kind = kind;
            dash.Distance = distance;
            dash.DurationSeconds = duration;
            dash.CooldownSeconds = cooldown;
            dash.Charges = charges;
            dash.SteerDegreesPerSecond = steer;
            dash.TrailZone = trail;
            dash.TrailSpacing = trail != null ? 1.25f : 0f;
            dash.SlamRadius = slam ? 2.5f : 0f;
            dash.SlamDamage = slam ? 12 : 0;
            dash.SlamKnockback = slam ? 5f : 0f;
            dash.SlamElement = slam ? ElementKind.Earth : ElementKind.None;
            EditorUtility.SetDirty(dash);
            var kit = AssetDatabase.LoadAssetAtPath<SpellKit>($"Assets/_Project/Spells/Kits/{name}Kit.asset");
            if (kit == null) throw new System.InvalidOperationException($"Missing {name}Kit; run SpellAssetBuilder.");
            kit.Dash = dash;
            EditorUtility.SetDirty(kit);
        }
    }
}
