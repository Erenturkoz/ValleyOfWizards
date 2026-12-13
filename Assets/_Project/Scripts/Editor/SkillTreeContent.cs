using System;
using System.Globalization;
using BuyucuArena.Elements;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>Plan 15 content. Uppercase tokens are global percentage/point deltas;
    /// lowercase tokens are spell multipliers. Column order is 4,8,12,14,6,10.</summary>
    public static class SkillTreeContent
    {
        private static readonly int[] SmallIds = { 0,1,2,3,5,7,9,11,13,15 };
        private static readonly int[] MajorIds = { 4,8,12,14,6,10 };
        public static string[] Branches(string className) => className switch
        {
            "Fire" => new[] { "Kor", "Alev Akışı", "Tutuşma" },
            "Frost" => new[] { "Kırılma", "Buzul Akışı", "Ayaz" },
            "Storm" => new[] { "Gök Gürültüsü", "Esinti", "Yük" },
            "Water" => new[] { "Dalga", "Akıntı", "Derinlik" },
            "Earth" => new[] { "Taş", "Toprak Nefesi", "Dayanak" },
            _ => throw new ArgumentException("Unknown class.", nameof(className))
        };

        private static string[] Rows(string className) => className switch
        {
            "Fire" => new[] {
                "Yoğun Kor|0 d1.12;Sarsıcı Patlama|1 k1.3;Geniş Patlama|1 r1.2;Ağır Meteor|5 d1.15;İkiz Ateş|0 n2/6 d0.65;Cam Top|D12 H-20",
                "Hızlı Ateş|0 v1.25 g1.1;Kısa Fitil|1 c0.85;Q Ustalığı|2 c0.85;Erken Meteor|5 t0.8;Sönmeyen Alev|R20 D-6;Kaçan Alev|S20 H-15",
                "Geniş Etki|3 r1.15;Güçlü Etki|4 d1.12;İri Ateş|0 r1.5 v0.9;Geniş Meteor|5 r1.15;Zincirleme Tutuşma|Z20 C-8;Saf Alev|0 d1.2 nostatus" },
            "Frost" => new[] {
                "Keskin Mızrak|0 d1.12;Ağır Parça|1 d1.2 c1.1;Uzak Mızrak|0 g1.2 v1.15;Kırıcı Çağ|5 d1.2;Çift Mızrak|0 n2/6 d0.65;Kırılgan Güç|D12 H-20",
                "Seri Mızrak|0 c0.88;Seri Parça|1 c0.85;Q Ustalığı|2 c0.85;Erken Çağ|5 t0.85;Dingin Zihin|E30 M-4;Kaygan Buz|S20 H-15",
                "Geniş Etki|3 r1.15;Güçlü Etki|4 d1.12;Parça Yağmuru|1 n3/14 d0.45;Kalın Mızrak|0 r1.5 v0.9;Derin Ayaz|Z20 C-8;Islak Mızrak|0 d0.9 water" },
            "Storm" => new[] {
                "Ağır Şimşek|0 d1.15 c1.05;Kesici Rüzgâr|1 d1.25;Uzun Şimşek|0 g1.2;Yıkıcı Kasırga|5 d1.2;Çatallı Şimşek|0 n3/12 d0.45;Fırtına Yüreği|D12 H-20",
                "Seri Şimşek|0 c0.88;Seri Rüzgâr|1 c0.85;Q Ustalığı|2 c0.85;Ani Kasırga|5 t0.8;Statik Depo|R20 D-6;Rüzgâr Adımı|M8 H-20",
                "Geniş Etki|3 r1.15;Güçlü Etki|4 d1.12;Geniş Rüzgâr|1 r1.2;Kalın Şimşek|0 r1.6;Aşırı Yük|Z20 C-8;Sert Rüzgâr|K20 D-6" },
            "Water" => new[] {
                "Sert Boncuk|0 d1.12;Ezici Akıntı|1 d1.25;Uzak Boncuk|0 g1.2 v1.15;Ağır Gelgit|5 d1.2;Çift Boncuk|0 n2/6 d0.65;Girdap Yüreği|D12 H-20",
                "Seri Boncuk|0 c0.88;Seri Akıntı|1 c0.85;Q Ustalığı|2 c0.85;Erken Gelgit|5 t0.85;Üçüncü Dalga|X1 H-20;Derin Kaynak|E30 M-4",
                "Geniş Etki|3 r1.15;Güçlü Etki|4 d1.12;Geniş Akıntı|1 r1.15;Geniş Gelgit|5 r1.1;Akışkan Kombo|Z20 C-8;Buzlu Boncuk|0 d0.9 frost" },
            "Earth" => new[] {
                "Sivri Çakıl|0 d1.12;Ağır Çekiç|1 d1.2 c1.1;Uzak Çekiç|1 g1.2 v1.2;Ağır Sarsıntı|5 d1.15;Çakıl Yağmuru|0 n3/10 d0.45;Ezici Güç|D12 K-30",
                "Seri Çakıl|0 c0.88;Seri Çekiç|1 c0.85;Q Ustalığı|2 c0.85;Erken Sarsıntı|5 t0.85;Sabır|R20 D-6;Kayan Zemin|S20 E-20",
                "Geniş Etki|3 r1.15;Güçlü Etki|4 d1.12;İri Çekiç|1 r1.4;Geniş Sarsıntı|5 r1.1;Zincir Çöküş|Z20 C-8;Kaya Duruşu|T30 H15 M-6" },
            _ => throw new ArgumentException("Unknown class.", nameof(className))
        };

        public static SkillTreeAsset.Node[] Nodes(string className)
        {
            var result = new SkillTreeAsset.Node[48];
            var branches = Branches(className);
            string[] smallRows = {
                "D2 H4 D2 D2 D2 C2 C2 D2 H4 D2",
                "R3 E5 M1 E5 R3 S3 M1 R3 S3 E5",
                "Z3 H4 T3 Z3 H4 K3 K3 C2 T3 Z3" };
            var majorRows = Rows(className);
            for (int branch = 0; branch < 3; branch++)
            {
                var small = smallRows[branch].Split(' ');
                for (int i = 0; i < SmallIds.Length; i++)
                {
                    int local = SmallIds[i];
                    string token = small[i];
                    if (branch == 0)
                    {
                        if (className == "Fire" && local == 7) token = "D2";
                        if (className == "Water" && (local == 1 || local == 13)) token = "E5";
                        if (className == "Frost" && local == 9) token = "K3";
                    }
                    if (branch == 1 && className == "Earth" && (local == 2 || local == 9)) token = "H4";
                    if (branch == 2 && className == "Storm" && (local == 1 || local == 5)) token = "M1";
                    result[branch * 16 + local] = new SkillTreeAsset.Node {
                        Name = branches[branch] + ": " + GlobalName(token[0]), Global = Global(token.Split(' ')) };
                }
                var major = majorRows[branch].Split(';');
                for (int i = 0; i < MajorIds.Length; i++)
                {
                    string[] pair = major[i].Split('|');
                    string[] tokens = pair[1].Split(' ');
                    var node = new SkillTreeAsset.Node { Name = pair[0] };
                    if (int.TryParse(tokens[0], out int slot))
                    {
                        node.Slot = slot;
                        node.Modifier = Modifier(tokens);
                        node.Modifier.name = className + "_Node_" + (branch * 16 + MajorIds[i]);
                        node.Modifier.DisplayName = pair[0];
                    }
                    else node.Global = Global(tokens);
                    result[branch * 16 + MajorIds[i]] = node;
                }
            }
            return result;
        }

        private static string GlobalName(char code) => code switch
        {
            'D' => "Hasar", 'H' => "Can", 'E' => "Enerji", 'R' => "Enerji dolumu",
            'C' => "Bekleme süresi", 'M' => "Hareket hızı", 'S' => "Dash beklemesi",
            'X' => "Dash hakkı", 'K' => "Savurma", 'T' => "Savunma", 'Z' => "Tepkime",
            _ => throw new ArgumentException("Unknown global code.")
        };

        private static SkillTreeAsset.GlobalEffects Global(string[] tokens)
        {
            var g = new SkillTreeAsset.GlobalEffects();
            foreach (string token in tokens)
            {
                int value = int.Parse(token.Substring(1), CultureInfo.InvariantCulture);
                switch (token[0])
                {
                    case 'D': g.Damage += value; break;
                    case 'H': g.MaxHealth += value; break;
                    case 'E': g.MaxEnergy += value; break;
                    case 'R': g.EnergyRegen += value; break;
                    case 'C': g.Cooldown += value; break;
                    case 'M': g.MoveSpeed += value; break;
                    case 'S': g.DashCooldown += value; break;
                    case 'X': g.DashCharges += value; break;
                    case 'K': g.Knockback += value; break;
                    case 'T': g.KnockbackTaken += value; break;
                    case 'Z': g.ReactionDamage += value; break;
                    default: throw new ArgumentException("Unknown global code.");
                }
            }
            return g;
        }

        private static SpellModifier Modifier(string[] tokens)
        {
            var m = ScriptableObject.CreateInstance<SpellModifier>();
            for (int i = 1; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (token == "nostatus") { m.OverridesStatus = true; m.StatusOverride = StatusKind.None; continue; }
                if (token == "water" || token == "frost")
                {
                    m.ElementOverride = token == "water" ? ElementKind.Water : ElementKind.Frost;
                    m.OverridesStatus = true;
                    m.StatusOverride = token == "water" ? StatusKind.Wet : StatusKind.Chilled;
                    continue;
                }
                if (token[0] == 'n')
                {
                    string[] spread = token.Substring(1).Split('/');
                    m.ProjectileCount = int.Parse(spread[0], CultureInfo.InvariantCulture);
                    m.SpreadDegrees = float.Parse(spread[1], CultureInfo.InvariantCulture);
                    continue;
                }
                float v = float.Parse(token.Substring(1), CultureInfo.InvariantCulture);
                switch (token[0])
                {
                    case 'd': m.DamageMultiplier = v; break;
                    case 'c': m.CooldownMultiplier = v; break;
                    case 'v': m.SpeedMultiplier = v; break;
                    case 'r': m.RadiusMultiplier = v; break;
                    case 'g': m.RangeMultiplier = v; break;
                    case 't': m.DelayMultiplier = v; break;
                    case 'k': m.KnockbackMultiplier = v; break;
                    default: throw new ArgumentException("Unknown spell code.");
                }
            }
            return m;
        }
    }
}
