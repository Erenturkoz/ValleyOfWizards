using System;
using BuyucuArena.Elements;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>Creates or updates spell, element, and kit data while preserving visuals.</summary>
    public static class SpellAssetBuilder
    {
        private const string FolderPath = "Assets/_Project/Spells";
        private const string ElementsPath = "Assets/_Project/Elements";
        private const string KitsPath = FolderPath + "/Kits";
        private const string ModifiersPath = FolderPath + "/Modifiers";
        public const string FireBoltPath = FolderPath + "/FireBolt.asset";
        public const string BlastPath = FolderPath + "/Blast.asset";
        public const string CatalogPath = FolderPath + "/SpellCatalog.asset";
        public const string ElementCatalogPath = ElementsPath + "/ElementCatalog.asset";

        [MenuItem("Buyucu Arena/Build Spell Assets")]
        public static void Build()
        {
            EnsureFolder(FolderPath);
            EnsureFolder(KitsPath);
            EnsureFolder(ModifiersPath);
            EnsureFolder(ElementsPath + "/Statuses");
            EnsureFolder(ElementsPath + "/Reactions");
            EnsureFolder(ElementsPath + "/Zones");

            var statuses = new[]
            {
                ConfigureStatus("Burning", StatusKind.Burning, "Yanıyor", 3f,
                    new Color(1f, 0.4f, 0f), periodicDamage: 2, periodSeconds: 0.5f),
                ConfigureStatus("Wet", StatusKind.Wet, "Islak", 5f, Color.blue),
                ConfigureStatus("Chilled", StatusKind.Chilled, "Üşümüş", 3f,
                    new Color(0.5f, 0.75f, 1f), moveMultiplier: 0.7f),
                ConfigureStatus("Frozen", StatusKind.Frozen, "Donmuş", 1.2f,
                    new Color(0.7f, 1f, 1f), locksControl: true),
                ConfigureStatus("Stunned", StatusKind.Stunned, "Sersem", 0.8f,
                    Color.yellow, locksControl: true)
            };
            var reactions = new[]
            {
                ConfigureReaction("Shatter", 1, "Parçalanma", requiredStatus: StatusKind.Frozen,
                    requiredTags: SpellTags.Shatters, bonusDamage: 25, knockbackStrength: 11f,
                    consumesStatus: StatusKind.Frozen),
                ConfigureReaction("Melt", 2, "Erime", requiredStatus: StatusKind.Frozen,
                    triggerElement: ElementKind.Fire, bonusDamage: 15,
                    consumesStatus: StatusKind.Frozen, resultStatus: StatusKind.Wet),
                ConfigureReaction("Freeze", 3, "Dondurma", requiredStatus: StatusKind.Chilled,
                    triggerElement: ElementKind.Frost, consumesStatus: StatusKind.Chilled,
                    resultStatus: StatusKind.Frozen),
                ConfigureReaction("Electrocute", 4, "Elektrik Çarpması", requiredStatus: StatusKind.Wet,
                    triggerElement: ElementKind.Lightning, bonusDamage: 10,
                    consumesStatus: StatusKind.Wet, resultStatus: StatusKind.Stunned),
                ConfigureReaction("Steam", 5, "Buhar Patlaması", requiredStatus: StatusKind.Burning,
                    triggerElement: ElementKind.Frost, bonusDamage: 15,
                    consumesStatus: StatusKind.Burning, resultStatus: StatusKind.Wet,
                    areaRadius: 3f, areaDamage: 15, areaStatus: StatusKind.Wet),
                ConfigureReaction("Firestorm", 6, "Alev Fırtınası", target: ReactionTarget.Zone,
                    requiredZoneKind: 1, triggerElement: ElementKind.Wind,
                    resultZoneKind: 2, zoneRadiusMultiplier: 1.5f)
            };
            var burningGround = ConfigureZone("BurningGround", 1, "Yanan Zemin", 3f, 3);
            var firestorm = ConfigureZone("Firestorm", 2, "Alev Fırtınası", 4.5f, 6);
            var elements = LoadOrCreate<ElementCatalog>(ElementCatalogPath);
            elements.SetStatuses(statuses);
            elements.SetReactions(reactions);
            var shallows = ConfigureZone("Shallows", 3, "Sığlık", 3f, 0, StatusKind.Wet);
            var fireTrail = ConfigureZone("FireTrail", 4, "Ateş İzi", 1f, 0);
            SetValues(fireTrail, ("durationSeconds", 1.5f), ("periodSeconds", 0.25f));
            elements.SetZones(new[] { burningGround, firestorm, shallows, fireTrail });
            SetValues(elements, ("controlImmunitySeconds", 3f));

            var spells = new[]
            {
                ConfigureSpell(FireBoltPath, 1, "Ateş Topu", SpellKind.Projectile,
                    ElementKind.Fire, 20, 25f, 0.3f, 40f, 0.6f, 0f, 4f, StatusKind.Burning),
                ConfigureSpell(BlastPath, 2, "Patlama", SpellKind.GroundArea,
                    ElementKind.Fire, 30, 0f, 3f, 25f, 4f, 0.6f, 9f, leavesZone: burningGround),
                ConfigureSpell(FolderPath + "/IceLance.asset", 3, "Buz Mızrağı", SpellKind.Projectile,
                    ElementKind.Frost, 12, 30f, 0.3f, 35f, 0.8f, 0f, 2f, StatusKind.Chilled),
                ConfigureSpell(FolderPath + "/Shatter.asset", 4, "Parçala", SpellKind.Projectile,
                    ElementKind.Frost, 10, 22f, 0.5f, 15f, 3f, 0f, 3f, tags: SpellTags.Shatters),
                ConfigureSpell(FolderPath + "/RainCloud.asset", 5, "Yağmur Bulutu", SpellKind.GroundArea,
                    ElementKind.Water, 6, 0f, 4f, 25f, 5f, 0.5f, 0f, StatusKind.Wet),
                ConfigureSpell(FolderPath + "/Lightning.asset", 6, "Yıldırım", SpellKind.Projectile,
                    ElementKind.Lightning, 14, 45f, 0.25f, 35f, 1f, 0f, 2f),
                ConfigureSpell(FolderPath + "/WindBlast.asset", 7, "Rüzgâr Darbesi", SpellKind.GroundArea,
                    ElementKind.Wind, 6, 0f, 3.5f, 18f, 4f, 0.2f, 10f),
                ConfigureSpell(FolderPath + "/Meteor.asset", 8, "Meteor", SpellKind.GroundArea,
                    ElementKind.Fire, 45, 0f, 6f, 30f, 25f, 1.2f, 10f, StatusKind.Burning,
                    leavesZone: burningGround),
                ConfigureSpell(FolderPath + "/GlacialAge.asset", 9, "Buzul Çağı", SpellKind.GroundArea,
                    ElementKind.Frost, 20, 0f, 7f, 30f, 25f, 0.8f, 4f, StatusKind.Frozen),
                ConfigureSpell(FolderPath + "/Cyclone.asset", 10, "Kasırga", SpellKind.GroundArea,
                    ElementKind.Wind, 25, 0f, 6f, 30f, 25f, 0.5f, 13f, StatusKind.Wet),
                ConfigureSpell(FolderPath + "/Spark.asset", 11, "Kıvılcım", SpellKind.Projectile,
                    ElementKind.Fire, 10, 25f, 0.25f, 20f, 1f, 0f, 2f, StatusKind.Burning),
                ConfigureSpell(FolderPath + "/LavaPool.asset", 12, "Lav Gölü", SpellKind.GroundArea,
                    ElementKind.Fire, 15, 0f, 4f, 25f, 6f, 0.8f, 2f, leavesZone: burningGround),
                ConfigureSpell(FolderPath + "/Blizzard.asset", 13, "Kar Fırtınası", SpellKind.GroundArea,
                    ElementKind.Frost, 10, 0f, 5f, 25f, 6f, 0.8f, 0f, StatusKind.Chilled),
                ConfigureSpell(FolderPath + "/IceShards.asset", 14, "Buz Saçması", SpellKind.Projectile,
                    ElementKind.Frost, 10, 22f, 0.3f, 15f, 3f, 0f, 2f),
                // Pull uses the existing knockback magnitude range with a reversed sign.
                ConfigureSpell(FolderPath + "/Tornado.asset", 15, "Hortum", SpellKind.GroundArea,
                    ElementKind.Wind, 6, 0f, 4f, 18f, 6f, 0.6f, -9f),
                ConfigureSpell(FolderPath + "/StaticRain.asset", 16, "Statik Yağmur", SpellKind.GroundArea,
                    ElementKind.Lightning, 10, 0f, 4f, 25f, 7f, 1f, 0f, StatusKind.Stunned),
                ConfigureSpell(FolderPath + "/WaterBead.asset", 17, "Su Boncuğu", SpellKind.Projectile,
                    ElementKind.Water, 12, 28f, 0.3f, 35f, 0.8f, 0f, 2f, StatusKind.Wet),
                ConfigureSpell(FolderPath + "/Undertow.asset", 18, "Ters Akıntı", SpellKind.GroundArea,
                    ElementKind.Water, 8, 0f, 5f, 20f, 7f, 0.45f, -9f, StatusKind.Wet),
                ConfigureSpell(FolderPath + "/Shallows.asset", 19, "Sığlık", SpellKind.GroundArea,
                    ElementKind.Water, 6, 0f, 4f, 25f, 6f, 0.5f, 0f, StatusKind.Wet, leavesZone: shallows),
                ConfigureSpell(FolderPath + "/FoamRing.asset", 20, "Köpük Halkası", SpellKind.GroundArea,
                    ElementKind.Water, 14, 0f, 4f, 18f, 5f, 0.9f, 10f),
                ConfigureSpell(FolderPath + "/Tide.asset", 21, "Gelgit", SpellKind.GroundArea,
                    ElementKind.Water, 30, 0f, 7f, 30f, 25f, 1.2f, 13f, StatusKind.Wet),
                ConfigureSpell(FolderPath + "/Pebble.asset", 22, "Çakıl", SpellKind.Projectile,
                    ElementKind.Earth, 12, 30f, 0.25f, 35f, 0.6f, 0f, 2f),
                ConfigureSpell(FolderPath + "/RockHammer.asset", 23, "Kaya Çekici", SpellKind.Projectile,
                    ElementKind.Earth, 20, 22f, 0.5f, 25f, 3f, 0f, 4f, tags: SpellTags.Shatters),
                ConfigureSpell(FolderPath + "/FaultStrike.asset", 24, "Fay Vuruşu", SpellKind.GroundArea,
                    ElementKind.Earth, 30, 0f, 3f, 25f, 6f, 0.8f, 9f),
                ConfigureSpell(FolderPath + "/RubbleVolley.asset", 25, "Moloz Yağmuru", SpellKind.Projectile,
                    ElementKind.Earth, 10, 25f, 0.3f, 20f, 3f, 0f, 3f),
                ConfigureSpell(FolderPath + "/Collapse.asset", 26, "Çökme", SpellKind.GroundArea,
                    ElementKind.Earth, 15, 0f, 3f, 18f, 4f, 0.2f, 6f),
                ConfigureSpell(FolderPath + "/Quake.asset", 27, "Yer Sarsıntısı", SpellKind.GroundArea,
                    ElementKind.Earth, 45, 0f, 6f, 30f, 25f, 1.2f, 12f)
            };
            spells[10].BaseModifier = ConfigureModifier("Spark_Base", "Kıvılcım Saçılması",
                "Üç küçük ateş mermisi, 10° yayılma.", 0, count: 3, spread: 10f);
            spells[13].BaseModifier = ConfigureModifier("IceShards_Base", "Buz Saçılması",
                "Üç buz parçası, 14° yayılma.", 0, count: 3, spread: 14f);
            spells[24].BaseModifier = ConfigureModifier("RubbleVolley_Base", "Moloz Saçılması",
                "Üç taş, 10° yayılma.", count: 3, spread: 10f);
            var catalog = LoadOrCreate<SpellCatalog>(CatalogPath);
            catalog.SetSpells(spells);
            EditorUtility.SetDirty(catalog);

            ConfigureFireOptions();
            ConfigureFrostOptions();
            ConfigureStormOptions();
            ConfigureKit("FireKit", "Ateş", 8);
            ConfigureKit("FrostKit", "Buz", 9);
            ConfigureKit("StormKit", "Fırtına", 10);
            ConfigureKit("WaterKit", "Su", 21);
            ConfigureKit("EarthKit", "Toprak", 27);
            DashAssetBuilder.Build(fireTrail);
            SkillTreeBuilder.BuildTrees();
            ProgressionAssetBuilder.Build();
            AssetDatabase.SaveAssets();
        }

        // Preserve the 36 modifier asset identities consumed by the skill trees.
        private static SpellModifier[] ConfigureFireOptions() => new[]
        {
            ConfigureModifier("Fire_2_Z", "Hızlı Ateş", "Ateş Topu hızlanır, daha az hasar verir.",
                speed: 1.4f, damage: 0.85f),
            ConfigureModifier("Fire_2_X", "İri Ateş", "Ateş Topu büyür, daha yavaş gider.",
                radius: 1.8f, speed: 0.8f),
            ConfigureModifier("Fire_4_Z", "Geniş Patlama", "Patlama genişler, daha az hasar verir.",
                radius: 1.4f, damage: 0.8f),
            ConfigureModifier("Fire_4_X", "Ani Patlama", "Patlama daha erken gerçekleşir, alanı daralır.",
                delay: 0.5f, radius: 0.85f),
            ConfigureModifier("Fire_5_Z", "Rüzgâr Ustası", "Q slotuna Rüzgâr Darbesi eklenir.", grantSpellId: 7),
            ConfigureModifier("Fire_5_X", "Buz Kıvılcımı", "Q slotuna Buz Mızrağı eklenir.", grantSpellId: 3),
            ConfigureModifier("Fire_6_Z", "Saçma Ateş", "Ateş Topu 10° yayılmayla üç mermi atar, mermi başına hasarı ve menzili azalır.",
                count: 3, spread: 10f, damage: 0.45f, range: 0.6f),
            ConfigureModifier("Fire_6_X", "Uzun Menzil", "Ateş Topu daha uzağa ve hızlı gider, bekleme süresi uzar.",
                range: 1.5f, speed: 1.2f, cooldown: 1.15f),
            ConfigureModifier("Fire_7_Z", "Sarsıcı Patlama", "Patlama daha güçlü savurur, daha az hasar verir.",
                knockback: 1.6f, damage: 0.85f),
            ConfigureModifier("Fire_7_X", "Kısa Fitil", "Patlama daha sık kullanılabilir, daha az hasar verir.",
                cooldown: 0.75f, damage: 0.8f),
            ConfigureModifier("Fire_9_Z", "Saf Alev", "Ateş Topu daha çok hasar verir, Yanıyor durumu uygulamaz.",
                damage: 1.15f, overridesStatus: true),
            ConfigureModifier("Fire_9_X", "Q Ustalığı", "Q büyüsünün bekleme süresi kısalır.", cooldown: 0.8f)
        };

        private static SpellModifier[] ConfigureFrostOptions() => new[]
        {
            ConfigureModifier("Frost_2_Z", "İnce Mızrak", "Buz Mızrağı hızlanır ve daha çok hasar verir, incelir.",
                speed: 1.3f, radius: 0.7f, damage: 1.1f),
            ConfigureModifier("Frost_2_X", "Kalın Mızrak", "Buz Mızrağı kalınlaşır, daha yavaş gider.",
                radius: 1.6f, speed: 0.85f),
            ConfigureModifier("Frost_4_Z", "Parça Yağmuru", "Parçala 14° yayılmayla üç mermi atar, mermi başına hasarı azalır.",
                count: 3, spread: 14f, damage: 0.5f),
            ConfigureModifier("Frost_4_X", "Ağır Parça", "Parçala daha güçlü savurur ve daha uzağa gider.",
                knockback: 1.8f, range: 1.3f),
            ConfigureModifier("Frost_5_Z", "Bulut Çağır", "Q slotuna Yağmur Bulutu eklenir.", grantSpellId: 5),
            ConfigureModifier("Frost_5_X", "Kış Şimşeği", "Q slotuna Yıldırım eklenir.", grantSpellId: 6),
            ConfigureModifier("Frost_6_Z", "Çift Mızrak", "Buz Mızrağı 6° yayılmayla iki mermi atar, mermi başına hasarı azalır.",
                count: 2, spread: 6f, damage: 0.55f),
            ConfigureModifier("Frost_6_X", "Uzak Mızrak", "Buz Mızrağı daha uzağa gider, bekleme süresi uzar.",
                range: 1.4f, cooldown: 1.1f),
            ConfigureModifier("Frost_7_Z", "Seri Parça", "Parçala daha sık kullanılabilir, daha az hasar verir.",
                cooldown: 0.75f, damage: 0.8f),
            ConfigureModifier("Frost_7_X", "Ağır Darbe", "Parçala daha çok hasar verir, bekleme süresi uzar.",
                damage: 1.25f, cooldown: 1.25f),
            ConfigureModifier("Frost_9_Z", "Q Ustalığı", "Q büyüsünün bekleme süresi kısalır.", cooldown: 0.8f),
            ConfigureModifier("Frost_9_X", "Islak Mızrak", "Buz Mızrağı Su elementine geçer, Üşümüş yerine Islak uygular.",
                element: ElementKind.Water, overridesStatus: true, status: StatusKind.Wet)
        };

        private static SpellModifier[] ConfigureStormOptions() => new[]
        {
            ConfigureModifier("Storm_2_Z", "Seri Şimşek", "Yıldırım daha sık kullanılabilir, daha az hasar verir.",
                cooldown: 0.8f, damage: 0.8f),
            ConfigureModifier("Storm_2_X", "Ağır Şimşek", "Yıldırım daha çok hasar verir, bekleme süresi uzar.",
                damage: 1.25f, cooldown: 1.25f),
            ConfigureModifier("Storm_4_Z", "Geniş Bulut", "Yağmur Bulutu genişler, daha geç gerçekleşir.",
                radius: 1.4f, delay: 1.4f),
            ConfigureModifier("Storm_4_X", "Ani Sağanak", "Yağmur Bulutu daha erken gerçekleşir, alanı daralır.",
                delay: 0.5f, radius: 0.8f),
            ConfigureModifier("Storm_5_Z", "Sert Rüzgâr", "Rüzgâr Darbesi daha güçlü savurur, alanı daralır.",
                knockback: 1.4f, radius: 0.8f),
            ConfigureModifier("Storm_5_X", "Geniş Rüzgâr", "Rüzgâr Darbesi genişler, daha az savurur.",
                radius: 1.35f, knockback: 0.8f),
            ConfigureModifier("Storm_6_Z", "Çatallı Şimşek", "Yıldırım 12° yayılmayla üç mermi atar, mermi başına hasarı ve menzili azalır.",
                count: 3, spread: 12f, damage: 0.45f, range: 0.6f),
            ConfigureModifier("Storm_6_X", "Uzun Şimşek", "Yıldırım daha hızlı ve daha uzağa gider.",
                speed: 1.3f, range: 1.3f),
            ConfigureModifier("Storm_7_Z", "Sık Bulut", "Yağmur Bulutu daha sık kullanılabilir.", cooldown: 0.75f),
            ConfigureModifier("Storm_7_X", "Soğuk Yağmur", "Yağmur Bulutu Buz elementine geçer, Islak yerine Üşümüş uygular.",
                element: ElementKind.Frost, overridesStatus: true, status: StatusKind.Chilled),
            ConfigureModifier("Storm_9_Z", "Seri Rüzgâr", "Rüzgâr Darbesi daha sık kullanılabilir, daha az savurur.",
                cooldown: 0.75f, knockback: 0.85f),
            ConfigureModifier("Storm_9_X", "Kesici Rüzgâr", "Rüzgâr Darbesi iki kat hasar verir, daha az savurur.",
                damage: 2f, knockback: 0.8f)
        };

        private static SpellModifier ConfigureModifier(string assetName, string displayName,
            string description, byte grantSpellId = 0, float damage = 1f,
            float cooldown = 1f, float speed = 1f, float radius = 1f, float range = 1f,
            float delay = 1f, float knockback = 1f, int count = 1, float spread = 0f,
            ElementKind element = ElementKind.None, bool overridesStatus = false,
            StatusKind status = StatusKind.None)
        {
            var asset = LoadOrCreate<SpellModifier>(ModifiersPath + "/" + assetName + ".asset");
            SetValues(asset, ("DisplayName", displayName), ("Description", description),
                ("GrantSpellId", grantSpellId),
                ("DamageMultiplier", damage), ("CooldownMultiplier", cooldown),
                ("SpeedMultiplier", speed), ("RadiusMultiplier", radius),
                ("RangeMultiplier", range), ("DelayMultiplier", delay),
                ("KnockbackMultiplier", knockback), ("ProjectileCount", count),
                ("SpreadDegrees", spread), ("ElementOverride", element),
                ("OverridesStatus", overridesStatus), ("StatusOverride", status));
            return asset;
        }

        private static StatusDefinition ConfigureStatus(string assetName, StatusKind kind,
            string displayName, float durationSeconds, Color tint, int periodicDamage = 0,
            float periodSeconds = 0f, float moveMultiplier = 1f, bool locksControl = false)
        {
            var asset = LoadOrCreate<StatusDefinition>(ElementsPath + "/Statuses/" + assetName + ".asset");
            SetValues(asset, ("kind", kind), ("displayName", displayName),
                ("durationSeconds", durationSeconds), ("tint", tint),
                ("periodicDamage", periodicDamage), ("periodSeconds", periodSeconds),
                ("moveMultiplier", moveMultiplier), ("locksControl", locksControl));
            return asset;
        }

        private static ReactionDefinition ConfigureReaction(string assetName, byte id, string displayName,
            ReactionTarget target = ReactionTarget.Status, StatusKind requiredStatus = StatusKind.None,
            byte requiredZoneKind = 0, ElementKind triggerElement = ElementKind.None,
            SpellTags requiredTags = SpellTags.None, int bonusDamage = 0, float knockbackStrength = 0f,
            StatusKind consumesStatus = StatusKind.None, StatusKind resultStatus = StatusKind.None,
            float areaRadius = 0f, int areaDamage = 0, StatusKind areaStatus = StatusKind.None,
            byte resultZoneKind = 0, float zoneRadiusMultiplier = 1f)
        {
            var asset = LoadOrCreate<ReactionDefinition>(ElementsPath + "/Reactions/" + assetName + ".asset");
            SetValues(asset, ("id", id), ("displayName", displayName), ("target", target),
                ("requiredStatus", requiredStatus), ("requiredZoneKind", requiredZoneKind),
                ("triggerElement", triggerElement), ("requiredTags", requiredTags),
                ("bonusDamage", bonusDamage), ("knockbackStrength", knockbackStrength),
                ("consumesStatus", consumesStatus), ("resultStatus", resultStatus),
                ("areaRadius", areaRadius), ("areaDamage", areaDamage), ("areaStatus", areaStatus),
                ("resultZoneKind", resultZoneKind), ("zoneRadiusMultiplier", zoneRadiusMultiplier));
            return asset;
        }

        private static ZoneDefinition ConfigureZone(string assetName, byte kind, string displayName,
            float radius, int damagePerHit, StatusKind appliesStatus = StatusKind.Burning)
        {
            var asset = LoadOrCreate<ZoneDefinition>(ElementsPath + "/Zones/" + assetName + ".asset");
            SetValues(asset, ("kind", kind), ("displayName", displayName), ("radius", radius),
                ("durationSeconds", 4f), ("damagePerHit", damagePerHit),
                ("periodSeconds", 0.5f), ("appliesStatus", appliesStatus));
            return asset;
        }

        private static SpellDefinition ConfigureSpell(string path, byte id, string displayName,
            SpellKind kind, ElementKind element, int damage, float speed, float radius, float range,
            float cooldownSeconds, float delaySeconds, float knockbackStrength,
            StatusKind appliesStatus = StatusKind.None, SpellTags tags = SpellTags.None,
            ZoneDefinition leavesZone = null)
        {
            var asset = LoadOrCreate<SpellDefinition>(path);
            asset.Id = id;
            asset.DisplayName = displayName;
            asset.Kind = kind;
            asset.Damage = damage;
            // Stable spell identities: five basic attacks and the five kit ultimates.
            asset.EnergyCost = id == 1 || id == 3 || id == 6 || id == 17 || id == 22 ? 6
                : id == 8 || id == 9 || id == 10 || id == 21 || id == 27 ? 45 : 20;
            asset.Speed = speed;
            asset.Radius = radius;
            asset.Range = range;
            asset.CooldownSeconds = cooldownSeconds;
            asset.DelaySeconds = delaySeconds;
            asset.KnockbackStrength = knockbackStrength;
            string iconId = System.IO.Path.GetFileNameWithoutExtension(path);
            asset.Icon = SpellIconImporter.LoadIcon(iconId);
            if (asset.Icon == null)
            {
                Debug.LogWarning($"[SpellAssetBuilder] Missing icon {SpellIconImporter.IconFolder}/{iconId}.png; using an existing icon.");
                asset.Icon = SpellIconImporter.LoadIcon(element == ElementKind.Water ? "RainCloud" : "Shatter")
                    ?? SpellIconImporter.LoadIcon("FireBolt");
            }
            SetValues(asset, ("element", element), ("appliesStatus", appliesStatus),
                ("tags", tags), ("leavesZone", leavesZone));
            return asset;
        }

        private static void ConfigureKit(string assetName, string displayName,
            byte ultimateSpellId)
        {
            var asset = LoadOrCreate<SpellKit>(KitsPath + "/" + assetName + ".asset");
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("ultimateSpellId").intValue = ultimateSpellId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        // Only gameplay fields are assigned; existing visual references remain intact.
        private static void SetValues(ScriptableObject asset, params (string Name, object Value)[] values)
        {
            var serialized = new SerializedObject(asset);
            foreach (var value in values)
            {
                var property = serialized.FindProperty(value.Name);
                switch (value.Value)
                {
                    case Enum enumValue: property.intValue = Convert.ToInt32(enumValue); break;
                    case byte byteValue: property.intValue = byteValue; break;
                    case int intValue: property.intValue = intValue; break;
                    case float floatValue: property.floatValue = floatValue; break;
                    case bool boolValue: property.boolValue = boolValue; break;
                    case string stringValue: property.stringValue = stringValue; break;
                    case Color colorValue: property.colorValue = colorValue; break;
                    case UnityEngine.Object objectValue: property.objectReferenceValue = objectValue; break;
                    case null: property.objectReferenceValue = null; break;
                    default: throw new ArgumentException($"Unsupported value for {value.Name}.");
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
