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
        public const string FireBoltPath = FolderPath + "/FireBolt.asset";
        public const string BlastPath = FolderPath + "/Blast.asset";
        public const string CatalogPath = FolderPath + "/SpellCatalog.asset";
        public const string ElementCatalogPath = ElementsPath + "/ElementCatalog.asset";

        [MenuItem("Buyucu Arena/Build Spell Assets")]
        public static void Build()
        {
            EnsureFolder(FolderPath);
            EnsureFolder(KitsPath);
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
                ConfigureStatus("Frozen", StatusKind.Frozen, "Donmuş", 1.5f,
                    new Color(0.7f, 1f, 1f), locksControl: true),
                ConfigureStatus("Stunned", StatusKind.Stunned, "Sersem", 1f,
                    Color.yellow, locksControl: true)
            };
            var reactions = new[]
            {
                ConfigureReaction("Shatter", 1, "Parçalanma", requiredStatus: StatusKind.Frozen,
                    requiredTags: SpellTags.Shatters, bonusDamage: 25, knockbackStrength: 14f,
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
            elements.SetZones(new[] { burningGround, firestorm });
            SetValues(elements, ("controlImmunitySeconds", 1f));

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
                    ElementKind.Water, 0, 0f, 4f, 25f, 5f, 0.5f, 0f, StatusKind.Wet),
                ConfigureSpell(FolderPath + "/Lightning.asset", 6, "Yıldırım", SpellKind.Projectile,
                    ElementKind.Lightning, 14, 45f, 0.25f, 35f, 1f, 0f, 2f),
                ConfigureSpell(FolderPath + "/WindBlast.asset", 7, "Rüzgâr Darbesi", SpellKind.GroundArea,
                    ElementKind.Wind, 6, 0f, 3.5f, 18f, 4f, 0.2f, 12f)
            };
            var catalog = LoadOrCreate<SpellCatalog>(CatalogPath);
            catalog.SetSpells(spells);
            EditorUtility.SetDirty(catalog);

            ConfigureKit("FireKit", "Ateş", 1, 2);
            ConfigureKit("FrostKit", "Buz", 3, 4);
            ConfigureKit("StormKit", "Fırtına", 6, 5, 7);
            AssetDatabase.SaveAssets();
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
            float radius, int damagePerHit)
        {
            var asset = LoadOrCreate<ZoneDefinition>(ElementsPath + "/Zones/" + assetName + ".asset");
            SetValues(asset, ("kind", kind), ("displayName", displayName), ("radius", radius),
                ("durationSeconds", 4f), ("damagePerHit", damagePerHit),
                ("periodSeconds", 0.5f), ("appliesStatus", StatusKind.Burning));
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
            asset.Speed = speed;
            asset.Radius = radius;
            asset.Range = range;
            asset.CooldownSeconds = cooldownSeconds;
            asset.DelaySeconds = delaySeconds;
            asset.KnockbackStrength = knockbackStrength;
            SetValues(asset, ("element", element), ("appliesStatus", appliesStatus),
                ("tags", tags), ("leavesZone", leavesZone));
            return asset;
        }

        private static void ConfigureKit(string assetName, string displayName, params byte[] spellIds)
        {
            var asset = LoadOrCreate<SpellKit>(KitsPath + "/" + assetName + ".asset");
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("displayName").stringValue = displayName;
            var ids = serialized.FindProperty("spellIds");
            ids.arraySize = spellIds.Length;
            for (int i = 0; i < spellIds.Length; i++)
                ids.GetArrayElementAtIndex(i).intValue = spellIds[i];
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
