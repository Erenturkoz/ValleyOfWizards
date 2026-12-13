using System;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>Called by SpellAssetBuilder, which ArenaDevSceneBuilder already invokes.</summary>
    public static class SkillTreeBuilder
    {
        private const string Root = "Assets/_Project/Spells/";
        [MenuItem("Buyucu Arena/Build Skill Trees")]
        public static void Build()
        {
            // Standalone entry also refreshes its spell/modifier/kit dependencies.
            SpellAssetBuilder.Build();
        }

        public static void BuildTrees()
        {
            if (!AssetDatabase.IsValidFolder(Root + "Trees")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Trees");
            BuildTree("Fire", 1, 2, new byte[][] { new byte[] { 11, 12 }, new byte[] { 7, 3 }, new byte[] { 12, 3 } });
            BuildTree("Frost", 3, 4, new byte[][] { new byte[] { 13, 14 }, new byte[] { 5, 6 }, new byte[] { 14, 6 } });
            BuildTree("Storm", 6, 7, new byte[][] { new byte[] { 5, 15 }, new byte[] { 15, 16 }, new byte[] { 16, 5 } });
            BuildTree("Water", 17, 18, new byte[][] { new byte[] { 19, 20 }, new byte[] { 5, 6 }, new byte[] { 20, 6 } });
            BuildTree("Earth", 22, 23, new byte[][] { new byte[] { 24, 25 }, new byte[] { 13, 3 }, new byte[] { 26, 24 } });
        }

        private static void BuildTree(string name, byte left, byte right, byte[][] candidates)
        {
            var kit = AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            var columns = new SkillTreeAsset.Column[5];
            columns[0] = new SkillTreeAsset.Column { FixedSpell = left };
            columns[1] = new SkillTreeAsset.Column { FixedSpell = right };
            for (int c = 2; c < 5; c++)
            {
                var names = new string[2];
                for (int o = 0; o < 2; o++)
                {
                    if (!catalog.TryGet(candidates[c - 2][o], out var spell)) throw new InvalidOperationException("Missing candidate spell.");
                    names[o] = spell.DisplayName;
                }
                columns[c] = new SkillTreeAsset.Column { SpellCandidates = candidates[c - 2], CandidateNames = names };
            }
            var power = Modifier("Power", "Güçlü Atış", "Hasar %15 artar, bekleme süresi %15 uzar.", 1.15f, 1.15f, 1f);
            var quick = Modifier("Quick", "Seri Atış", "Bekleme süresi %15 kısalır, hasar %15 azalır.", 0.85f, 0.85f, 1f);
            var wide = Modifier("Wide", "Geniş Etki", "Yarıçap %20 artar, hasar %15 azalır.", 0.85f, 1f, 1.2f);
            var focused = Modifier("Focused", "Yoğun Etki", "Hasar %20 artar, yarıçap %15 azalır.", 1.2f, 1f, 0.85f);
            var nodes = new SkillTreeAsset.Node[25];
            for (byte c = 0; c < 5; c++)
            for (byte r = 0; r < 5; r++)
                nodes[c * 5 + r] = new SkillTreeAsset.Node { Id = (byte)(c * 5 + r), Column = c, Row = r,
                    Option0 = r % 2 == 0 ? power : wide, Option1 = r % 2 == 0 ? quick : focused };
            for (int c = 2; c < 5; c++) { nodes[c * 5].Option0 = null; nodes[c * 5].Option1 = null; }
            if (name == "Fire" || name == "Frost" || name == "Storm")
            {
                var old = new SpellModifier[12];
                int[] tiers = { 2, 4, 5, 6, 7, 9 };
                for (int i = 0; i < old.Length; i++)
                {
                    string suffix = i % 2 == 0 ? "Z" : "X";
                    string modifierPath = Root + "Modifiers/" + name + "_" + tiers[i / 2] + "_" + suffix + ".asset";
                    old[i] = AssetDatabase.LoadAssetAtPath<SpellModifier>(modifierPath);
                    if (old[i] == null) throw new InvalidOperationException("Missing tree modifier: " + modifierPath);
                }
                Pair(nodes[0], old[0], old[1]);
                Pair(nodes[1], old[6], old[7]);
                if (name == "Storm")
                {
                    Pair(nodes[5], old[4], old[5]);
                    Pair(nodes[6], old[10], old[11]);
                    Pair(nodes[11], old[2], old[3]);
                    Pair(nodes[12], old[8], old[9]);
                }
                else
                {
                    Pair(nodes[5], old[2], old[3]);
                    Pair(nodes[6], old[8], old[9]);
                    Pair(nodes[2], name == "Fire" ? old[10] : old[11], quick);
                    Pair(nodes[11], name == "Fire" ? old[11] : old[10], power);
                    // Legacy grant options now describe the guest spell choice, never a tier modifier.
                    Pair(nodes[15], old[4], old[5]);
                }
            }
            string path = Root + "Trees/" + name + "Tree.asset";
            var tree = AssetDatabase.LoadAssetAtPath<SkillTreeAsset>(path);
            if (tree == null) { tree = ScriptableObject.CreateInstance<SkillTreeAsset>(); AssetDatabase.CreateAsset(tree, path); }
            tree.Configure(columns, nodes);
            kit.Tree = tree;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(kit);
        }

        private static void Pair(SkillTreeAsset.Node node, SpellModifier a, SpellModifier b) { node.Option0 = a; node.Option1 = b; }

        private static SpellModifier Modifier(string name, string display, string description, float damage, float cooldown, float radius)
        {
            string path = Root + "Modifiers/Tree_" + name + ".asset";
            var mod = AssetDatabase.LoadAssetAtPath<SpellModifier>(path);
            if (mod == null) { mod = ScriptableObject.CreateInstance<SpellModifier>(); AssetDatabase.CreateAsset(mod, path); }
            mod.DisplayName = display; mod.Description = description;
            mod.DamageMultiplier = damage; mod.CooldownMultiplier = cooldown; mod.RadiusMultiplier = radius;
            EditorUtility.SetDirty(mod);
            return mod;
        }
    }
}
