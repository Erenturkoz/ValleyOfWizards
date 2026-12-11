using System.Linq;
using BuyucuArena.Editor;
using BuyucuArena.Elements;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Spells
{
    public sealed class SkillTreeAssetTests
    {
        private const string Root = "Assets/_Project/Spells/";
        [OneTimeSetUp] public void Build() => SpellAssetBuilder.Build();
        private static SkillTreeAsset Tree(string name) =>
            AssetDatabase.LoadAssetAtPath<SkillTreeAsset>(Root + "Trees/" + name + "Tree.asset");

        [Test]
        public void Builder_ReusesAssetsAndKeepsExistingIds()
        {
            var originalTrees = new[] { Tree("Fire"), Tree("Frost"), Tree("Storm"), Tree("Water"), Tree("Earth") };
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            var originalSpells = catalog.Spells.ToArray();
            Assert.That(originalSpells.Length, Is.EqualTo(27));
            Assert.That(originalSpells.Select(s => s.Id).Distinct().Count(), Is.EqualTo(27));
            SpellAssetBuilder.Build();
            Assert.That(new[] { Tree("Fire"), Tree("Frost"), Tree("Storm"), Tree("Water"), Tree("Earth") }, Is.EqualTo(originalTrees));
            Assert.That(catalog.Spells, Is.EqualTo(originalSpells));
            Assert.That(catalog.Spells.Select(s => s.Id), Is.EqualTo(Enumerable.Range(1, 27).Select(i => (byte)i)));
            Assert.That(catalog.Spells.Select(s => s.name), Is.EqualTo(new[] {
                "FireBolt", "Blast", "IceLance", "Shatter", "RainCloud", "Lightning", "WindBlast",
                "Meteor", "GlacialAge", "Cyclone", "Spark", "LavaPool", "Blizzard", "IceShards", "Tornado", "StaticRain",
                "WaterBead", "Undertow", "Shallows", "FoamRing", "Tide",
                "Pebble", "RockHammer", "FaultStrike", "RubbleVolley", "Collapse", "Quake" }));
        }

        [TestCase("Fire", 1, 2, new byte[] { 11, 12, 7, 3 })]
        [TestCase("Frost", 3, 4, new byte[] { 13, 14, 5, 6 })]
        [TestCase("Storm", 6, 7, new byte[] { 5, 15, 16 })]
        [TestCase("Water", 17, 18, new byte[] { 19, 20, 5, 6 })]
        [TestCase("Earth", 22, 23, new byte[] { 24, 25, 13, 3, 26 })]
        public void Trees_HaveContiguousValidColumnsAndExpectedPools(string name, int left, int right, byte[] pool)
        {
            var tree = Tree(name);
            var nodes = tree.BuildLayout().Nodes;
            Assert.That(nodes.Count, Is.GreaterThan(19));
            Assert.That(nodes.Select(n => n.Id).Distinct().Count(), Is.EqualTo(nodes.Count));
            Assert.That(nodes.All(n => n.Id < 64 && n.Column < 5), Is.True);
            Assert.That(tree.SpellFor(0, default), Is.EqualTo(left));
            Assert.That(tree.SpellFor(1, default), Is.EqualTo(right));
            Assert.That(tree.Candidates(0), Is.Empty);
            Assert.That(tree.Candidates(1), Is.Empty);
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            for (int column = 0; column < 5; column++)
            {
                var rows = nodes.Where(n => n.Column == column).OrderBy(n => n.Row).ToArray();
                Assert.That(rows.Length, Is.GreaterThanOrEqualTo(3));
                Assert.That(rows.Select(n => (int)n.Row), Is.EqualTo(Enumerable.Range(0, rows.Length)));
                if (column < 2) continue;
                Assert.That(tree.IsSpellChoice(rows[0].Id), Is.True);
                Assert.That(tree.TryGetOption(rows[0].Id, 0, out _), Is.False);
                Assert.That(tree.SpellFor(column, default), Is.Zero);
                Assert.That(tree.Candidates(column).Length, Is.EqualTo(2));
                foreach (byte id in tree.Candidates(column)) Assert.That(catalog.TryGet(id, out _), Is.True);
            }
            var candidates = Enumerable.Range(2, 3).SelectMany(tree.Candidates).ToArray();
            Assert.That(candidates.Distinct(), Is.EquivalentTo(pool));
            Assert.That(candidates.GroupBy(id => id).All(g => g.Count() <= 2), Is.True);
            Assert.That(AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset").Tree, Is.SameAs(tree));
        }

        [TestCase("Fire")][TestCase("Frost")][TestCase("Storm")][TestCase("Water")][TestCase("Earth")]
        public void Conflict_DetectsOtherColumnButAllowsSameColumnAndReleasedRoot(string name)
        {
            var tree = Tree(name);
            var roots = tree.BuildLayout().Nodes.Where(n => tree.IsSpellChoice(n.Id)).ToArray();
            bool checkedDuplicate = false;
            foreach (var first in roots)
            foreach (var second in roots.Where(n => n.Column != first.Column))
            for (byte a = 0; a < 2; a++)
            for (byte b = 0; b < 2; b++)
            {
                if (tree.Candidates(first.Column)[a] != tree.Candidates(second.Column)[b]) continue;
                var state = new SkillTreeState();
                Assert.That(SkillTreeRules.TryTake(tree.BuildLayout(), ref state, first.Id, a, 20), Is.True);
                Assert.That(tree.SpellConflict(state, first.Id, a), Is.False);
                Assert.That(tree.SpellConflict(state, second.Id, b), Is.True);
                Assert.That(tree.SpellConflict(state, second.Id, (byte)(1 - b)), Is.False);
                SkillTreeRules.TryRelease(tree.BuildLayout(), ref state, first.Id);
                Assert.That(tree.SpellConflict(state, second.Id, b), Is.False);
                checkedDuplicate = true;
            }
            Assert.That(checkedDuplicate, Is.True);
        }

        [TestCase("Fire")][TestCase("Frost")][TestCase("Storm")][TestCase("Water")][TestCase("Earth")]
        public void TakenModifiers_AreInRowOrderAndChoiceChangeClearsUpgrades(string name)
        {
            var tree = Tree(name);
            var layout = tree.BuildLayout();
            var rows = layout.Nodes.Where(n => n.Column == 2).OrderBy(n => n.Row).ToArray();
            var state = new SkillTreeState();
            foreach (var node in rows) Assert.That(SkillTreeRules.TryTake(layout, ref state, node.Id, 1, 20), Is.True);
            var expected = rows.Skip(1).Select(n => { tree.TryGetOption(n.Id, 1, out var mod); return mod; }).ToArray();
            Assert.That(tree.ModifiersFor(2, state), Is.EqualTo(expected));
            Assert.That(tree.SpellFor(2, state), Is.EqualTo(tree.Candidates(2)[1]));
            foreach (var node in rows)
                for (byte o = 0; o < 2; o++) Assert.That(tree.Describe(node.Id, o), Is.Not.Empty);
            SkillTreeRules.TryTake(layout, ref state, rows[0].Id, 0, 20);
            Assert.That(tree.ModifiersFor(2, state), Is.Empty);
            Assert.That(tree.TryGetOption(255, 0, out _), Is.False);
            Assert.That(tree.TryGetOption(rows[1].Id, 2, out _), Is.False);
            Assert.That(tree.SpellFor(5, state), Is.Zero);
            Assert.That(tree.Candidates(5), Is.Empty);
            var copy = tree.Candidates(2); copy[0] = 255;
            Assert.That(tree.Candidates(2)[0], Is.Not.EqualTo(255));
        }

        [Test]
        public void LegacyOptions_All36AreRepresentedAsUpgradesOrSpellChoices()
        {
            foreach (string name in new[] { "Fire", "Frost", "Storm" })
            {
                var kit = AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset");
                var tree = Tree(name);
                var upgrades = tree.BuildLayout().Nodes.SelectMany(n => Enumerable.Range(0, 2)
                    .Select(o => tree.TryGetOption(n.Id, (byte)o, out var mod) ? mod : null)).ToArray();
                foreach (var mod in new[] { 2, 4, 5, 6, 7, 9 }.SelectMany(level => new[] { "Z", "X" }
                    .Select(option => AssetDatabase.LoadAssetAtPath<SpellModifier>(Root + "Modifiers/" + name + "_" + level + "_" + option + ".asset"))))
                    if (mod.GrantSpellId != 0)
                        Assert.That(Enumerable.Range(2, 3).SelectMany(tree.Candidates), Does.Contain(mod.GrantSpellId));
                    else Assert.That(upgrades, Does.Contain(mod), mod.name);
            }
        }

        [Test]
        public void NewSpells_StayWithinExistingKindRangesAndResolveTheirMechanics()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            foreach (var spell in catalog.Spells.Where(s => s.Id >= 11))
            {
                var baseline = catalog.Spells.Where(s => s.Id <= 10 && s.Kind == spell.Kind).ToArray();
                foreach (var value in new System.Func<SpellDefinition, float>[] {
                    s => s.Damage, s => s.CooldownSeconds, s => s.Range, s => s.Speed,
                    s => s.Radius, s => s.DelaySeconds, s => System.Math.Abs(s.KnockbackStrength) })
                    Assert.That(value(spell), Is.InRange(baseline.Min(value), baseline.Max(value)), spell.name);
                var resolved = SpellResolver.Resolve(spell, null, 1f, 1f);
                if (spell.Id == 11 || spell.Id == 14 || spell.Id == 25) Assert.That(resolved.ProjectileCount, Is.EqualTo(3));
            }
            catalog.TryGet(12, out var lava); Assert.That(lava.LeavesZone.Kind, Is.EqualTo(1));
            catalog.TryGet(13, out var blizzard); Assert.That(blizzard.AppliesStatus, Is.EqualTo(StatusKind.Chilled));
            catalog.TryGet(14, out var shards); Assert.That(shards.Element, Is.EqualTo(ElementKind.Frost));
            catalog.TryGet(15, out var tornado); Assert.That(tornado.KnockbackStrength, Is.LessThan(0));
            Assert.That(tornado.Element, Is.EqualTo(ElementKind.Wind));
            catalog.TryGet(16, out var rain); Assert.That(rain.DelaySeconds, Is.GreaterThanOrEqualTo(0.8f));
            Assert.That(rain.AppliesStatus, Is.EqualTo(StatusKind.Stunned));
        }

        [TestCase(11)][TestCase(14)][TestCase(25)]
        public void InnateSpread_ComposesWithTierModifiersWithoutDuplicatingBaseDamage(int id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            catalog.TryGet((byte)id, out var spell);
            var tier = UnityEngine.ScriptableObject.CreateInstance<SpellModifier>();
            try
            {
                tier.DamageMultiplier = 2f;
                var resolved = SpellResolver.Resolve(spell, new[] { tier }, 1f, 1f);
                Assert.That(resolved.ProjectileCount, Is.EqualTo(3));
                Assert.That(resolved.SpreadDegrees, Is.EqualTo(id == 14 ? 14f : 10f));
                Assert.That(resolved.Damage, Is.EqualTo(spell.Damage * 2));
                Assert.That(resolved.Range, Is.EqualTo(spell.Range));
            }
            finally { UnityEngine.Object.DestroyImmediate(tier); }
        }
    }
}
