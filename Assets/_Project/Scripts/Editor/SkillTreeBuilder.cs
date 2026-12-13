using System;
using System.IO;
using System.Text.RegularExpressions;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>Called by SpellAssetBuilder. Tree paths and kit references retain their identities.</summary>
    public static class SkillTreeBuilder
    {
        private const string Root = "Assets/_Project/Spells/";
        [MenuItem("Buyucu Arena/Build Skill Trees")]
        public static void Build() => SpellAssetBuilder.Build();

        public static void BuildTrees()
        {
            if (!AssetDatabase.IsValidFolder(Root + "Trees")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Trees");
            BuildTree("Fire", 1, 2, new byte[][] { new byte[] { 11, 12 }, new byte[] { 7, 3 }, new byte[] { 12, 3 } });
            BuildTree("Frost", 3, 4, new byte[][] { new byte[] { 13, 14 }, new byte[] { 5, 6 }, new byte[] { 14, 6 } });
            BuildTree("Storm", 6, 7, new byte[][] { new byte[] { 5, 15 }, new byte[] { 15, 16 }, new byte[] { 16, 5 } });
            BuildTree("Water", 17, 18, new byte[][] { new byte[] { 19, 20 }, new byte[] { 5, 6 }, new byte[] { 20, 6 } });
            BuildTree("Earth", 22, 23, new byte[][] { new byte[] { 24, 25 }, new byte[] { 13, 3 }, new byte[] { 26, 24 } });
            foreach (string guid in AssetDatabase.FindAssets("t:SpellModifier", new[] { Root + "Modifiers" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Regex.IsMatch(Path.GetFileName(path), @"^(?:.+_\d+_[ZX]|Tree_.+)\.asset$"))
                    AssetDatabase.DeleteAsset(path); // Also deletes its .meta; innate *_Base assets survive.
            }
        }

        private static void BuildTree(string name, byte left, byte right, byte[][] candidates)
        {
            var kit = AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            if (kit == null || catalog == null) throw new InvalidOperationException("Build spell dependencies first.");
            var columns = new SkillTreeAsset.Column[5];
            var names = new string[6];
            columns[0] = new SkillTreeAsset.Column { FixedSpell = left };
            columns[1] = new SkillTreeAsset.Column { FixedSpell = right };
            names[0] = SpellName(catalog, left);
            names[1] = SpellName(catalog, right);
            names[5] = SpellName(catalog, kit.UltimateSpellId);
            for (int slot = 2; slot < 5; slot++)
            {
                var candidateNames = new[] { SpellName(catalog, candidates[slot - 2][0]), SpellName(catalog, candidates[slot - 2][1]) };
                columns[slot] = new SkillTreeAsset.Column { SpellCandidates = candidates[slot - 2], CandidateNames = candidateNames };
                names[slot] = string.Join(" / ", candidateNames);
            }
            string path = Root + "Trees/" + name + "Tree.asset";
            var tree = AssetDatabase.LoadAssetAtPath<SkillTreeAsset>(path);
            if (tree == null)
            {
                tree = ScriptableObject.CreateInstance<SkillTreeAsset>();
                AssetDatabase.CreateAsset(tree, path);
            }
            var content = SkillTreeContent.Nodes(name);
            var oldAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < content.Length; i++)
            {
                var mod = content[i].Modifier;
                if (mod == null) continue;
                SpellModifier existing = null;
                foreach (var old in oldAssets)
                    if (old is SpellModifier candidate && candidate.name == mod.name) { existing = candidate; break; }
                if (existing != null)
                {
                    EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(mod), existing);
                    UnityEngine.Object.DestroyImmediate(mod);
                    content[i].Modifier = existing;
                }
                else AssetDatabase.AddObjectToAsset(mod, tree);
            }
            tree.Configure(columns, content, SkillTreeContent.Branches(name), kit.UltimateSpellId, names);
            for (byte i = 0; i < content.Length; i++)
                if (content[i].Modifier != null)
                {
                    string cost = tree.DescribeCost(i);
                    content[i].Modifier.Description = tree.DescribeEffect(i) + (cost.Length == 0 ? "" : "; Bedel: " + cost);
                    EditorUtility.SetDirty(content[i].Modifier);
                }
            // Remove obsolete sub-assets after replacing all references.
            foreach (var old in oldAssets)
                if (old is SpellModifier mod && !Array.Exists(content, n => n.Modifier == mod))
                    UnityEngine.Object.DestroyImmediate(mod, true);
            kit.Tree = tree;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(kit);
        }

        private static string SpellName(SpellCatalog catalog, byte id)
        {
            if (!catalog.TryGet(id, out var spell)) throw new InvalidOperationException("Missing spell " + id);
            return spell.DisplayName;
        }
    }
}
