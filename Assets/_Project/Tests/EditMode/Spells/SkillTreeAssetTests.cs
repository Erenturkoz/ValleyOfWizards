using BuyucuArena.Elements;
using System;
using System.Collections.Generic;
using System.Linq;
using BuyucuArena.Editor;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public sealed class SkillTreeAssetTests
    {
        private const string Root = "Assets/_Project/Spells/";
        [OneTimeSetUp] public void Build() => SpellAssetBuilder.Build();
        private static SkillTreeAsset Tree(string name) =>
            AssetDatabase.LoadAssetAtPath<SkillTreeAsset>(Root + "Trees/" + name + "Tree.asset");

        [TestCase("Fire", 1, 2, new byte[] {11,12,7,3,12,3}, new[] {"Kor","Alev Akışı","Tutuşma"})]
        [TestCase("Frost", 3, 4, new byte[] {13,14,5,6,14,6}, new[] {"Kırılma","Buzul Akışı","Ayaz"})]
        [TestCase("Storm", 6, 7, new byte[] {5,15,15,16,16,5}, new[] {"Gök Gürültüsü","Esinti","Yük"})]
        [TestCase("Water", 17, 18, new byte[] {19,20,5,6,20,6}, new[] {"Dalga","Akıntı","Derinlik"})]
        [TestCase("Earth", 22, 23, new byte[] {24,25,13,3,26,24}, new[] {"Taş","Toprak Nefesi","Dayanak"})]
        public void Content_HasExactCandidatesBranchesAndDefaults(string name, int left, int right, byte[] candidates, string[] branches)
        {
            var tree = Tree(name);
            Assert.That(tree.SpellFor(0, default), Is.EqualTo(left));
            Assert.That(tree.SpellFor(1, default), Is.EqualTo(right));
            Assert.That(Enumerable.Range(2, 3).SelectMany(tree.Candidates), Is.EqualTo(candidates));
            Assert.That(Enumerable.Range(0, 3).Select(tree.BranchName), Is.EqualTo(branches));
            Assert.That(Enumerable.Range(0, 5).Select(s => tree.SpellFor(s, default)).Distinct().Count(), Is.EqualTo(5));
            Assert.That(AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset").Tree, Is.SameAs(tree));
            var copy = tree.Candidates(2); copy[0] = 255;
            Assert.That(tree.Candidates(2)[0], Is.EqualTo(candidates[0]));
            for (byte n = 0; n < 48; n++)
            {
                Assert.That(tree.NameOf(n), Is.Not.Empty);
                Assert.That(tree.DescribeEffect(n), Is.Not.Empty);
                Assert.That((tree.DescribeEffect(n) + tree.DescribeCost(n)).ToLowerInvariant(), Does.Not.Contain("iyileş"));
                Assert.That((tree.DescribeEffect(n) + tree.DescribeCost(n)).ToLowerInvariant(), Does.Not.Contain("can yenile"));
                if (SkillTreeTopology.KindOf(n) == TreeNodeKind.Notable)
                {
                    int slot = tree.SlotOf(n);
                    var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
                    foreach (byte spellId in slot < 2 || slot == 5 ? new[] { slot == 5 ? AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset").UltimateSpellId : tree.SpellFor(slot, default) } : tree.Candidates(slot))
                    {
                        Assert.That(catalog.TryGet(spellId, out var spell), Is.True);
                        Assert.That(tree.DescribeEffect(n), Does.Contain(spell.DisplayName));
                    }
                }
            }
        }

        [TestCase("Fire")][TestCase("Frost")][TestCase("Storm")][TestCase("Water")][TestCase("Earth")]
        public void EveryReachableChoiceState_AllChoicesRemainUniqueAndPreserveTaken(string name)
        {
            var tree = Tree(name);
            var queue = new Queue<SkillTreeState>();
            var seen = new HashSet<ulong> {0};
            queue.Enqueue(default);
            while (queue.Count > 0)
            {
                var s = queue.Dequeue();
                for (int slot = 2; slot < 5; slot++)
                for (byte option = 0; option < 2; option++)
                {
                    var next = s;
                    next.Taken = 7;
                    bool changed = tree.TryChooseSpell(ref next, slot, option);
                    Assert.That(next.Taken, Is.EqualTo(7));
                    Assert.That(tree.SpellFor(slot, next), Is.EqualTo(tree.Candidates(slot)[option]));
                    Assert.That(changed, Is.EqualTo(tree.SpellFor(slot, s) != tree.Candidates(slot)[option]));
                    Assert.That(Enumerable.Range(0, 5).Select(i => tree.SpellFor(i, next)).Distinct().Count(), Is.EqualTo(5));
                    if (seen.Add(next.OptionBits)) queue.Enqueue(next);
                }
            }
        }

        [TestCase("Fire")][TestCase("Frost")][TestCase("Storm")][TestCase("Water")][TestCase("Earth")]
        public void Caps_ApplyToAllNodesAndTwoThousandLegalTrees(string name)
        {
            var tree = Tree(name);
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            var kit = AssetDatabase.LoadAssetAtPath<SpellKit>(Root + "Kits/" + name + "Kit.asset");
            var random = new System.Random(1501);
            for (int sample = -1; sample < 2000; sample++)
            {
                SkillTreeState s = default;
                if (sample == -1) s.Taken = (1UL << 48) - 1;
                else
                {
                    int points = random.Next(20);
                    for (int p = 0; p < points; p++)
                    {
                        var possible = Enumerable.Range(0, 48).Select(i => (byte)i).Where(i => SkillTreeRules.CanTake(s, i, 20)).ToArray();
                        if (possible.Length == 0) break;
                        SkillTreeRules.TryTake(ref s, possible[random.Next(possible.Length)], 20);
                    }
                    for (int slot = 2; slot < 5; slot++) tree.TryChooseSpell(ref s, slot, (byte)random.Next(2));
                }
                var b = tree.BonusesFor(s);
                Assert.That(b.Damage, Is.LessThanOrEqualTo(1.25f));
                Assert.That(b.MaxHealth, Is.LessThanOrEqualTo(40));
                Assert.That(b.MaxEnergy, Is.LessThanOrEqualTo(40));
                Assert.That(b.EnergyRegen, Is.InRange(0.7f, 1.3f));
                Assert.That(b.MoveSpeed, Is.InRange(0.9f, 1.1f));
                Assert.That(b.Cooldown, Is.GreaterThanOrEqualTo(0.8f));
                Assert.That(b.DashCooldown, Is.GreaterThanOrEqualTo(0.75f));
                Assert.That(b.DashCharges, Is.InRange(0, 1));
                Assert.That(b.Knockback, Is.InRange(0.7f, 1.3f));
                Assert.That(b.KnockbackTaken, Is.InRange(0.7f, 1f));
                Assert.That(b.ReactionDamage, Is.InRange(1f, 1.3f));
                for (int slot = 0; slot < 6; slot++)
                {
                    catalog.TryGet(slot == 5 ? kit.UltimateSpellId : tree.SpellFor(slot, s), out var spell);
                    var resolved = SpellResolver.Resolve(spell, tree.ModifiersFor(slot, s), 1, 1, b);
                    // Damage rounds half up, so integer output may be at most 0.5 above the exact cap.
                    Assert.That(resolved.Damage, Is.LessThanOrEqualTo(Math.Floor(spell.Damage * 1.25 + 0.5)));
                    Assert.That(resolved.CooldownSeconds, Is.GreaterThanOrEqualTo(spell.CooldownSeconds * 0.8f - 0.00001f));
                }
            }
        }

        [Test] public void Builder_PreservesTreeIdentityAndRemovesOnlyLegacyModifiers()
        {
            var names = new[] {"Fire","Frost","Storm","Water","Earth"};
            var trees = names.Select(Tree).ToArray();
            var guids = names.Select(n => AssetDatabase.AssetPathToGUID(Root + "Trees/" + n + "Tree.asset")).ToArray();
            SpellAssetBuilder.Build();
            Assert.That(names.Select(Tree), Is.EqualTo(trees));
            Assert.That(names.Select(n => AssetDatabase.AssetPathToGUID(Root + "Trees/" + n + "Tree.asset")), Is.EqualTo(guids));
            var paths = AssetDatabase.FindAssets("t:SpellModifier", new[] {Root + "Modifiers"})
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.EqualTo(3));
            Assert.That(paths.All(p => p.EndsWith("_Base.asset")), Is.True);
            foreach (var tree in trees)
            {
                var mods = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(tree)).OfType<SpellModifier>().ToArray();
                int expected = tree == Tree("Storm") || tree == Tree("Earth") ? 13 : 14;
                Assert.That(mods.Length, Is.EqualTo(expected));
            }
        }

        [Test] public void DefaultBonuses_AreNone()
        {
            var b = default(TreeBonuses);
            Assert.That(b.Damage, Is.EqualTo(1));
            Assert.That(b.Cooldown, Is.EqualTo(1));
            Assert.That(b.EnergyRegen, Is.EqualTo(1));
            Assert.That(b.MoveSpeed, Is.EqualTo(1));
            Assert.That(b.DashCooldown, Is.EqualTo(1));
            Assert.That(b.Knockback, Is.EqualTo(1));
            Assert.That(b.KnockbackTaken, Is.EqualTo(1));
            Assert.That(b.ReactionDamage, Is.EqualTo(1));
            Assert.That(b.MaxHealth + b.MaxEnergy + b.DashCharges, Is.Zero);
            Assert.That(b, Is.EqualTo(TreeBonuses.None));
        }

        [Test] public void Descriptions_GenerateExactNumbersAndSeparateCosts()
        {
            var fire = Tree("Fire");
            Assert.That(fire.DescribeEffect(6), Does.Contain("2 mermi, aralarında 6°"));
            Assert.That(fire.DescribeCost(6), Does.Contain("%35 azalır"));
            Assert.That(fire.DescribeEffect(6), Does.Not.Contain("%35"));
            Assert.That(fire.DescribeEffect(44), Does.Contain("Yarıçap %50 artar"));
            Assert.That(fire.DescribeCost(44), Does.Contain("Hız %10 azalır"));
            Assert.That(fire.DescribeEffect(10), Does.Contain("Hasar %12 artar"));
            Assert.That(fire.DescribeCost(10), Is.EqualTo("En fazla can 20 azalır"));
            Assert.That(fire.DescribeEffect(38), Does.Contain("Tepkime hasarı %20 artar"));
            Assert.That(fire.DescribeCost(38), Does.Contain("Bekleme süresi %8 artar"));
            Assert.That(fire.DescribeCost(4), Is.Empty);
            Assert.That(fire.DescribeCost(42), Does.Contain("Yanıyor uygulamaz"));
            Assert.That(Tree("Frost").DescribeEffect(42), Does.Contain("Element Su; Islak uygular"));
            Assert.That(Tree("Frost").DescribeCost(42), Does.Contain("%10 azalır"));
        }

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
                Assert.That(resolved.Damage, Is.EqualTo(System.Math.Floor(spell.Damage * 1.25 + 0.5)));
                Assert.That(resolved.Range, Is.EqualTo(spell.Range));
            }
            finally { UnityEngine.Object.DestroyImmediate(tier); }
        }
    }
}
