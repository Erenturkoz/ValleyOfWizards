using System.Linq;
using BuyucuArena.Editor;
using BuyucuArena.Elements;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Spells
{
    // Independent snapshot of all 90 named entries in Plan 15, in its column order.
    public sealed class SkillTreeContentTests
    {
        [OneTimeSetUp] public void Build() => SpellAssetBuilder.Build();
        [TestCase("Fire")] [TestCase("Frost")] [TestCase("Storm")] [TestCase("Water")] [TestCase("Earth")]
        public void EverySmallNode_MatchesItsClassOverrides(string className)
        {
            int[] locals = { 0,1,2,3,5,7,9,11,13,15 };
            string[][] fields = {
                new[] { "Damage","MaxHealth","Damage","Damage","Damage","Cooldown","Cooldown","Damage","MaxHealth","Damage" },
                new[] { "EnergyRegen","MaxEnergy","MoveSpeed","MaxEnergy","EnergyRegen","DashCooldown","MoveSpeed","EnergyRegen","DashCooldown","MaxEnergy" },
                new[] { "ReactionDamage","MaxHealth","KnockbackTaken","ReactionDamage","MaxHealth","Knockback","Knockback","Cooldown","KnockbackTaken","ReactionDamage" } };
            int[][] values = { new[] {2,4,2,2,2,2,2,2,4,2}, new[] {3,5,1,5,3,3,1,3,3,5}, new[] {3,4,3,3,4,3,3,2,3,3} };
            if (className == "Fire") fields[0][5] = "Damage";
            if (className == "Water") { fields[0][1] = fields[0][8] = "MaxEnergy"; values[0][1] = values[0][8] = 5; }
            if (className == "Frost") { fields[0][6] = "Knockback"; values[0][6] = 3; }
            if (className == "Earth") { fields[1][2] = fields[1][6] = "MaxHealth"; values[1][2] = values[1][6] = 4; }
            if (className == "Storm") { fields[2][1] = fields[2][4] = "MoveSpeed"; values[2][1] = values[2][4] = 1; }
            string[] allFields = { "Damage","MaxHealth","MaxEnergy","EnergyRegen","Cooldown","MoveSpeed","DashCooldown","DashCharges","Knockback","KnockbackTaken","ReactionDamage" };
            var tree = AssetDatabase.LoadAssetAtPath<SkillTreeAsset>("Assets/_Project/Spells/Trees/" + className + "Tree.asset");
            var serialized = new SerializedObject(tree);
            for (int branch = 0; branch < 3; branch++)
            for (int i = 0; i < locals.Length; i++)
            {
                byte id = (byte)(branch * 16 + locals[i]);
                Assert.That(tree.SlotOf(id), Is.EqualTo(-1));
                var global = serialized.FindProperty("nodes").GetArrayElementAtIndex(id).FindPropertyRelative("Global");
                foreach (string field in allFields)
                    Assert.That(global.FindPropertyRelative(field).intValue,
                        Is.EqualTo(field == fields[branch][i] ? values[branch][i] : 0), className + " " + id + " " + field);
            }
        }

        [Test] public void EveryNamedNode_MatchesTheApprovedTable()
        {
            Check("Fire", 4, "Yoğun Kor", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 8, "Sarsıcı Patlama", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1.3f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 12, "Geniş Patlama", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.2f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 14, "Ağır Meteor", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.15f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 6, "İkiz Ateş", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.65f, 1f, 1f, 1f, 1f, 1f, 1f, 2f, 6f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 10, "Cam Top", -1, new[] { 12, -20, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 20, "Hızlı Ateş", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1.25f, 1f, 1.1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 24, "Kısa Fitil", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 28, "Q Ustalığı", 2, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 30, "Erken Meteor", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 0.8f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 22, "Sönmeyen Alev", -1, new[] { -6, 0, 0, 20, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 26, "Kaçan Alev", -1, new[] { 0, -15, 0, 0, 0, 0, 20, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 36, "Geniş Etki", 3, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 40, "Güçlü Etki", 4, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 44, "İri Ateş", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 0.9f, 1.5f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 46, "Geniş Meteor", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 38, "Zincirleme Tutuşma", -1, new[] { 0, 0, 0, 0, -8, 0, 0, 0, 0, 0, 20 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Fire", 42, "Saf Alev", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.2f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, true, StatusKind.None);
            Check("Frost", 4, "Keskin Mızrak", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 8, "Ağır Parça", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.2f, 1.1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 12, "Uzak Mızrak", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1.15f, 1f, 1.2f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 14, "Kırıcı Çağ", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.2f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 6, "Çift Mızrak", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.65f, 1f, 1f, 1f, 1f, 1f, 1f, 2f, 6f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 10, "Kırılgan Güç", -1, new[] { 12, -20, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 20, "Seri Mızrak", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.88f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 24, "Seri Parça", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 28, "Q Ustalığı", 2, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 30, "Erken Çağ", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 0.85f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 22, "Dingin Zihin", -1, new[] { 0, 0, 30, 0, 0, -4, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 26, "Kaygan Buz", -1, new[] { 0, -15, 0, 0, 0, 0, 20, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 36, "Geniş Etki", 3, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 40, "Güçlü Etki", 4, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 44, "Parça Yağmuru", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.45f, 1f, 1f, 1f, 1f, 1f, 1f, 3f, 14f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 46, "Kalın Mızrak", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 0.9f, 1.5f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 38, "Derin Ayaz", -1, new[] { 0, 0, 0, 0, -8, 0, 0, 0, 0, 0, 20 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Frost", 42, "Islak Mızrak", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.9f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.Water, true, StatusKind.Wet);
            Check("Storm", 4, "Ağır Şimşek", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.15f, 1.05f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 8, "Kesici Rüzgâr", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.25f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 12, "Uzun Şimşek", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1.2f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 14, "Yıkıcı Kasırga", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.2f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 6, "Çatallı Şimşek", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.45f, 1f, 1f, 1f, 1f, 1f, 1f, 3f, 12f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 10, "Fırtına Yüreği", -1, new[] { 12, -20, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 20, "Seri Şimşek", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.88f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 24, "Seri Rüzgâr", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 28, "Q Ustalığı", 2, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 30, "Ani Kasırga", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 0.8f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 22, "Statik Depo", -1, new[] { -6, 0, 0, 20, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 26, "Rüzgâr Adımı", -1, new[] { 0, -20, 0, 0, 0, 8, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 36, "Geniş Etki", 3, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 40, "Güçlü Etki", 4, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 44, "Geniş Rüzgâr", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.2f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 46, "Kalın Şimşek", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.6f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 38, "Aşırı Yük", -1, new[] { 0, 0, 0, 0, -8, 0, 0, 0, 0, 0, 20 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Storm", 42, "Sert Rüzgâr", -1, new[] { -6, 0, 0, 0, 0, 0, 0, 0, 20, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 4, "Sert Boncuk", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 8, "Ezici Akıntı", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.25f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 12, "Uzak Boncuk", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1.15f, 1f, 1.2f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 14, "Ağır Gelgit", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.2f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 6, "Çift Boncuk", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.65f, 1f, 1f, 1f, 1f, 1f, 1f, 2f, 6f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 10, "Girdap Yüreği", -1, new[] { 12, -20, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 20, "Seri Boncuk", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.88f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 24, "Seri Akıntı", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 28, "Q Ustalığı", 2, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 30, "Erken Gelgit", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 0.85f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 22, "Üçüncü Dalga", -1, new[] { 0, -20, 0, 0, 0, 0, 0, 1, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 26, "Derin Kaynak", -1, new[] { 0, 0, 30, 0, 0, -4, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 36, "Geniş Etki", 3, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 40, "Güçlü Etki", 4, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 44, "Geniş Akıntı", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 46, "Geniş Gelgit", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 38, "Akışkan Kombo", -1, new[] { 0, 0, 0, 0, -8, 0, 0, 0, 0, 0, 20 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Water", 42, "Buzlu Boncuk", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.9f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.Frost, true, StatusKind.Chilled);
            Check("Earth", 4, "Sivri Çakıl", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 8, "Ağır Çekiç", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.2f, 1.1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 12, "Uzak Çekiç", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1.2f, 1f, 1.2f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 14, "Ağır Sarsıntı", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.15f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 6, "Çakıl Yağmuru", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0.45f, 1f, 1f, 1f, 1f, 1f, 1f, 3f, 10f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 10, "Ezici Güç", -1, new[] { 12, 0, 0, 0, 0, 0, 0, 0, -30, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 20, "Seri Çakıl", 0, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.88f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 24, "Seri Çekiç", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 28, "Q Ustalığı", 2, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 0.85f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 30, "Erken Sarsıntı", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 0.85f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 22, "Sabır", -1, new[] { -6, 0, 0, 20, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 26, "Kayan Zemin", -1, new[] { 0, 0, -20, 0, 0, 0, 20, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 36, "Geniş Etki", 3, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.15f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 40, "Güçlü Etki", 4, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1.12f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 44, "İri Çekiç", 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.4f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 46, "Geniş Sarsıntı", 5, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 1f, 1f, 1f, 1.1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 38, "Zincir Çöküş", -1, new[] { 0, 0, 0, 0, -8, 0, 0, 0, 0, 0, 20 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
            Check("Earth", 42, "Kaya Duruşu", -1, new[] { 0, 15, 0, 0, 0, -6, 0, 0, 0, 30, 0 },
                new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f }, ElementKind.None, false, StatusKind.None);
        }

        private static void Check(string className, byte id, string name, int slot, int[] globals,
            float[] spell, ElementKind element, bool overridesStatus, StatusKind status)
        {
            var tree = AssetDatabase.LoadAssetAtPath<SkillTreeAsset>("Assets/_Project/Spells/Trees/" + className + "Tree.asset");
            Assert.That(tree.NameOf(id), Is.EqualTo(name), className + " " + id);
            Assert.That(tree.SlotOf(id), Is.EqualTo(slot), name);
            var serialized = new SerializedObject(tree);
            var node = serialized.FindProperty("nodes").GetArrayElementAtIndex(id);
            string[] globalFields = { "Damage", "MaxHealth", "MaxEnergy", "EnergyRegen", "Cooldown", "MoveSpeed", "DashCooldown", "DashCharges", "Knockback", "KnockbackTaken", "ReactionDamage" };
            for (int i = 0; i < globals.Length; i++)
                Assert.That(node.FindPropertyRelative("Global").FindPropertyRelative(globalFields[i]).intValue,
                    Is.EqualTo(globals[i]), name + " " + globalFields[i]);
            var mods = tree.ModifiersFor(slot, new SkillTreeState { Taken = 1UL << id });
            if (slot < 0) { Assert.That(mods, Is.Empty); return; }
            var m = mods.Single();
            float[] actual = { m.DamageMultiplier, m.CooldownMultiplier, m.SpeedMultiplier,
                m.RadiusMultiplier, m.RangeMultiplier, m.DelayMultiplier, m.KnockbackMultiplier,
                m.ProjectileCount, m.SpreadDegrees };
            Assert.That(actual, Is.EqualTo(spell), name);
            Assert.That(m.ElementOverride, Is.EqualTo(element), name);
            Assert.That(m.OverridesStatus, Is.EqualTo(overridesStatus), name);
            Assert.That(m.StatusOverride, Is.EqualTo(status), name);
        }
    }
}
