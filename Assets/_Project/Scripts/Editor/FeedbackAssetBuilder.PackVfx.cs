using System.Collections.Generic;
using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Spell, status, zone, reaction and level effects built from the imported VFX packs
    /// (Cartoon FX Remaster, Hovl Studio Magic effects pack), layered into project-owned prefabs
    /// under Assets/_Project/VFX/Prefabs and assigned over the Kenney-built placeholders.
    /// Magic Arsenal is not used: its materials, textures and scripts are missing from the import
    /// (see Assets/_Project/VFX_MAP.md). Every layer is sized by simulating the pack prefab and
    /// fitting it to a radius in metres, so the numbers below are the knobs to tune.
    /// Runs at the end of <see cref="Build"/>; a missing pack leaves the placeholders in place.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        public const string VfxFolder = "Assets/_Project/VFX";
        public const string VfxPrefabsFolder = VfxFolder + "/Prefabs";
        public const string VfxMaterialsFolder = VfxFolder + "/Materials";

        private const string CartoonFx = "Assets/ThirdParty/VFX/JMOAssets/Cartoon FX Remaster/CFXR Prefabs/";
        private const string Hovl = "Assets/ThirdParty/VFX/HovlStudio/Magic effects pack/Prefabs/";

        // Target hues (0..1) for recolouring; effects keep their own colour when no hue is given.
        private const float HueFire = 0.07f, HueFrost = 0.54f, HueWater = 0.59f, HueStorm = 0.14f,
            HueWind = 0.43f, HueGold = 0.12f;

        private sealed class Layer
        {
            public string Source;
            /// <summary>Radius in metres the layer is fitted to (0 = use <see cref="Scale"/>).</summary>
            public float FitRadius;
            public float Scale = 1f;
            public float Hue = -1f;
            public Color? Multiply;
            public float Y;
            public float Density = 1f;
            /// <summary>Plays once even inside a looping effect (opening flash of a lingering area).</summary>
            public bool OnceOnly;
            /// <summary>Re-shape the layer into a flat disc emitter of this radius (rain, ground fire).</summary>
            public float Disc;
            public bool Down;
            /// <summary>Counted in the zone effect's radial systems (shape and rate follow the zone radius).</summary>
            public bool Radial;
            public int MaxParticles = 150;

            public Layer(string source) { Source = source; }
        }

        private static Layer C(string path) => new(CartoonFx + path + ".prefab");
        private static Layer H(string path) => new(Hovl + path + ".prefab");

        private enum Playback { OneShot, Loop }

        // ------------------------------------------------------------------ entry

        private static bool PackVfxAvailable() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(CartoonFx + "Fire/CFXR4 Sun.prefab") != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>(Hovl + "Sparks/Sparks red.prefab") != null;

        private static void ApplyPackVfx()
        {
            if (!PackVfxAvailable())
            {
                Debug.LogWarning("[FeedbackAssetBuilder] VFX packs not found under Assets/ThirdParty/VFX; keeping placeholder effects.");
                return;
            }

            EnsureFolder("Assets/_Project", "VFX");
            EnsureFolder(VfxFolder, "Prefabs");
            EnsureFolder(VfxFolder, "Materials");
            int converted = VfxPackImporter.ConvertAll();
            EnsureVfxFallbackMaterial();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);

            // ---- shared cast effects
            var castFire = SaveVfx(Fx("Cast_Fire", Playback.OneShot, 0f, H("Sparks/Sparks explode red").Fit(0.5f),
                C("Fire/CFXR3 Hit Fire B (Air)").Fit(0.45f)), pooled: true);
            var castFrost = SaveVfx(Fx("Cast_Frost", Playback.OneShot, 0f, H("Sparks/Sparks explode blue").Fit(0.5f),
                C("Ice/CFXR3 Hit Ice B (Air)").Fit(0.45f)), pooled: true);
            var castStorm = SaveVfx(Fx("Cast_Storm", Playback.OneShot, 0f, H("Sparks/Sparks explode yellow").Fit(0.5f),
                C("Electric/CFXR3 Hit Electric C (Air)").Fit(0.4f)), pooled: true);

            // ---- shared ground decorations (radius 1 m, scaled by the spell radius)
            var runeFire = SaveVfx(Fx("Decor_RuneFire", Playback.Loop, 0f,
                C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(0.95f).Tint(HueFire)));
            var runeFrost = SaveVfx(Fx("Decor_RuneFrost", Playback.Loop, 0f,
                C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(0.95f).Tint(HueFrost)));
            var runeWind = SaveVfx(Fx("Decor_RuneWind", Playback.Loop, 0f,
                C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(0.95f).Tint(HueWind)));

            // ---- fire
            var fireBolt = LoadSpell(SpellAssetBuilder.FireBoltPath);
            SetSpell(fireBolt, castFire,
                SaveVfx(Fx("FireBolt_Projectile", Playback.Loop, 0f,
                    C("Fire/CFXR4 Sun").Fit(0.45f).Cap(120), H("Sparks/Sparks red").Fit(0.6f).Cap(60))),
                SaveVfx(Fx("FireBolt_Impact", Playback.OneShot, 0f,
                    C("Fire/CFXR3 Hit Fire B (Air)").Fit(1.1f), H("Sparks/Sparks explode red").Fit(1f))), null);

            var spark = LoadSpell(SpellsFolder + "/Spark.asset");
            SetSpell(spark, castFire,
                SaveVfx(Fx("Spark_Projectile", Playback.Loop, 0f,
                    C("Fire/CFXR4 Sun").Fit(0.28f).Cap(80), H("Sparks/Sparks red").Fit(0.4f).Cap(40))),
                SaveVfx(Fx("Spark_Impact", Playback.OneShot, 0f,
                    C("Fire/CFXR3 Hit Fire B (Air)").Fit(0.6f), H("Sparks/Sparks explode red").Fit(0.6f))), null);

            var blast = LoadSpell(SpellAssetBuilder.BlastPath);
            float blastR = Radius(blast, 3f);
            SetSpell(blast, null, null,
                SaveVfx(Fx("Blast_Impact", Playback.OneShot, 0f,
                    C("Explosions/CFXR3 Fire Explosion B").Fit(blastR), C("Impacts/CFXR2 Ground Hit").Fit(blastR).Tint(HueFire),
                    H("Sparks/Sparks explode red").Fit(blastR * 0.6f))), null);

            var lava = LoadSpell(SpellsFolder + "/LavaPool.asset");
            float lavaR = Radius(lava, 4f);
            SetSpell(lava, null, null,
                SaveVfx(Fx("LavaPool_Impact", Playback.OneShot, 0f,
                    C("Explosions/CFXR3 Fire Explosion B").Fit(lavaR * 0.9f), C("Impacts/CFXR2 Ground Hit").Fit(lavaR).Tint(HueFire))),
                null);

            var meteor = LoadSpell(SpellsFolder + "/Meteor.asset");
            float meteorR = Radius(meteor, 6f);
            SetSpell(meteor, null, null,
                SaveVfx(Fx("Meteor_Impact", Playback.OneShot, 0f,
                    C("Explosions/CFXR2 WW Explosion").Fit(meteorR), C("Explosions/CFXR Explosion 1").Fit(meteorR * 0.6f),
                    H("Hits and explosions/Stones hit").Fit(meteorR * 0.5f), C("Impacts/CFXR2 Ground Hit").Fit(meteorR).Tint(HueFire))),
                runeFire);

            // ---- frost
            var iceLance = LoadSpell(IceLancePath);
            SetSpell(iceLance, castFrost,
                SaveVfx(Fx("IceLance_Projectile", Playback.Loop, 0f,
                    C("Magic Misc/CFXR4 Bouncing Glows Bubble (Blue Purple)").Fit(0.35f).Tint(HueFrost).Cap(60),
                    H("Sparks/Sparks blue").Fit(0.5f).Cap(60))),
                SaveVfx(Fx("IceLance_Impact", Playback.OneShot, 0f,
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(1f), H("Hits and explosions/Snow hit").Fit(1f))), null);

            var shatter = LoadSpell(ShatterPath);
            SetSpell(shatter, castFrost,
                SaveVfx(Fx("Shatter_Projectile", Playback.Loop, 0f,
                    C("Magic Misc/CFXR4 Bouncing Glows Bubble (Blue Purple)").Fit(0.55f).Tint(HueFrost).Cap(60),
                    H("Sparks/Sparks blue").Fit(0.7f).Cap(60), H("Hits and explosions/Snow hit").Fit(0.5f).Cap(60))),
                SaveVfx(Fx("Shatter_Impact", Playback.OneShot, 0f,
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(1.6f), H("Hits and explosions/Snow hit").Fit(1.6f),
                    C("Impacts/CFXR2 Ground Hit").Fit(1.8f).Tint(HueFrost))), null);

            var iceShards = LoadSpell(SpellsFolder + "/IceShards.asset");
            SetSpell(iceShards, castFrost,
                SaveVfx(Fx("IceShards_Projectile", Playback.Loop, 0f,
                    C("Magic Misc/CFXR4 Bouncing Glows Bubble (Blue Purple)").Fit(0.4f).Tint(HueFrost).Cap(60),
                    H("Sparks/Sparks blue").Fit(0.5f).Cap(60))),
                SaveVfx(Fx("IceShards_Impact", Playback.OneShot, 0f,
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(0.9f), H("Hits and explosions/Snow hit").Fit(0.9f))), null);

            var blizzard = LoadSpell(SpellsFolder + "/Blizzard.asset");
            float blizzardR = Radius(blizzard, 5f);
            SetSpell(blizzard, null, null,
                SaveVfx(Fx("Blizzard_Impact", Playback.Loop, 3.2f,
                    H("AoE effects/Snow AOE").Fit(blizzardR * 0.9f).Cap(120),
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(blizzardR * 0.5f).Once()), timed: true), null);

            var glacial = LoadSpell(SpellsFolder + "/GlacialAge.asset");
            float glacialR = Radius(glacial, 7f);
            SetSpell(glacial, null, null,
                SaveVfx(Fx("GlacialAge_Impact", Playback.OneShot, 0f,
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(glacialR * 0.8f), H("Hits and explosions/Snow hit").Fit(glacialR * 0.7f),
                    C("Impacts/CFXR2 Ground Hit").Fit(glacialR).Tint(HueFrost),
                    H("Environment/Crystal effect blue").Fit(glacialR * 0.3f).Once())),
                runeFrost);

            // ---- storm
            var lightning = LoadSpell(LightningPath);
            SetSpell(lightning, castStorm,
                SaveVfx(Fx("Lightning_Projectile", Playback.Loop, 0f,
                    C("Electric/CFXR Electrified 3").Fit(0.4f).Cap(60), H("Sparks/Sparks yellow").Fit(0.5f).Cap(60))),
                SaveVfx(Fx("Lightning_Impact", Playback.OneShot, 0f,
                    C("Electric/CFXR3 Hit Electric C (Air)").Fit(1.2f), H("Hits and explosions/Electro hit").Fit(1f))), null);

            var staticRain = LoadSpell(SpellsFolder + "/StaticRain.asset");
            float staticR = Radius(staticRain, 4f);
            SetSpell(staticRain, null, null,
                SaveVfx(Fx("StaticRain_Impact", Playback.Loop, 3.2f,
                    C("Electric/CFXR2 Sparks Rain").Discs(staticR, down: true).At(3.5f).Cap(120),
                    C("Electric/CFXR3 Hit Electric C (Air)").Fit(staticR * 0.6f).Once()), timed: true), null);

            // ---- water
            var rain = LoadSpell(RainCloudPath);
            float rainR = Radius(rain, 4f);
            SetSpell(rain, null, null,
                SaveVfx(Fx("RainCloud_Impact", Playback.Loop, 3.4f,
                    H("Smoke effects/Smoke hemisphere loop").Fit(rainR * 0.8f).At(4.2f).Dark(new Color(0.45f, 0.5f, 0.62f, 1f)).Cap(60),
                    C("Nature/CFXR4 Rain Falling").Discs(rainR, down: true).At(4f).Cap(150),
                    C("Nature/CFXR4 Rain Splashes").Discs(rainR, down: false).At(0.05f).Cap(150),
                    C("Liquids/CFXR Water Splash (Smaller)").Fit(rainR * 0.5f).Once()), timed: true), null);

            // ---- wind
            var wind = LoadSpell(WindBlastPath);
            float windR = Radius(wind, 3.5f);
            SetSpell(wind, null, null,
                SaveVfx(Fx("WindBlast_Impact", Playback.OneShot, 1.1f,
                    C("Impacts/CFXR2 Ground Hit").Fit(windR).Tint(HueWind), H("Smoke effects/Dust puff").Fit(windR * 0.8f),
                    C("Nature/CFXR4 Wind Trails").Fit(windR).Cap(40)), timed: true), null);

            var tornado = LoadSpell(SpellsFolder + "/Tornado.asset");
            float tornadoR = Radius(tornado, 4f);
            SetSpell(tornado, null, null,
                SaveVfx(Fx("Tornado_Impact", Playback.Loop, 3.4f,
                    H("Smoke effects/Smoke vortex").Fit(tornadoR * 0.8f).Dark(new Color(0.8f, 1f, 0.9f, 1f)).Cap(80),
                    C("Nature/CFXR4 Wind Trails").Fit(tornadoR).Cap(40),
                    C("Impacts/CFXR2 Ground Hit").Fit(tornadoR).Tint(HueWind).Once()), timed: true), runeWind);

            var cyclone = LoadSpell(SpellsFolder + "/Cyclone.asset");
            float cycloneR = Radius(cyclone, 6f);
            SetSpell(cyclone, null, null,
                SaveVfx(Fx("Cyclone_Impact", Playback.Loop, 2.4f,
                    H("Smoke effects/Smoke vortex").Fit(cycloneR * 0.9f).Dark(new Color(0.8f, 1f, 0.9f, 1f)).Cap(80),
                    C("Nature/CFXR4 Wind Trails").Fit(cycloneR).Cap(40),
                    H("Smoke effects/Dust ground").Fit(cycloneR * 0.8f).Cap(60),
                    C("Impacts/CFXR2 Ground Hit").Fit(cycloneR).Tint(HueWind).Once()), timed: true), runeWind);

            // ---- statuses (player space, feet at 0)
            if (catalog != null)
            {
                PackStatus(catalog, StatusKind.Burning, SaveVfx(Fx("Status_Burning", Playback.Loop, 0f,
                    C("Fire/CFXR Fire").Fit(0.5f).Cap(40), H("Sparks/Sparks red").Fit(0.6f).At(1f).Cap(30)), pooled: true));
                PackStatus(catalog, StatusKind.Wet, SaveVfx(Fx("Status_Wet", Playback.Loop, 0f,
                    C("Nature/CFXR4 Rain Falling").Discs(0.45f, down: true).At(2.4f).Tint(HueWater).Cap(40)), pooled: true));
                PackStatus(catalog, StatusKind.Chilled, SaveVfx(Fx("Status_Chilled", Playback.Loop, 0f,
                    H("Smoke effects/Smoke ground").Fit(0.7f).Dark(new Color(0.7f, 0.9f, 1f, 1f)).Cap(30),
                    H("Sparks/Sparks blue").Fit(0.5f).At(1f).Cap(24)), pooled: true));
                PackStatus(catalog, StatusKind.Frozen, SaveVfx(Fx("Status_Frozen", Playback.Loop, 0f,
                    H("Magic shields/Magic shield blue").Fit(0.85f).At(1f).Tint(HueFrost).Cap(40),
                    H("Environment/Crystal effect blue").Fit(0.6f).Cap(40),
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(0.8f).At(1f).Once()), pooled: true));
                PackStatus(catalog, StatusKind.Stunned, SaveVfx(Fx("Status_Stunned", Playback.Loop, 0f,
                    H("Character auras/Star aura").Fit(0.45f).At(2.3f).Tint(HueStorm).Cap(30)), pooled: true));

                // ---- zones (radius 1 m, resized by the zone radius)
                PackZone(catalog, 1, SaveVfx(BuildPackZone("Zone_BurningGround", EmberDiscMaterialPath,
                    C("Fire/CFXR Fire").GroundFire().Cap(60), H("Sparks/Sparks red").GroundFire().Cap(40)), pooled: true));
                PackZone(catalog, 2, SaveVfx(BuildPackZone("Zone_Firestorm", FirestormDiscMaterialPath,
                    C("Fire/CFXR Fire").GroundFire().Cap(80), C("Fire/CFXR2 Firewall A").GroundFire().Cap(80),
                    H("Sparks/Sparks red").GroundFire().Cap(60)), pooled: true));

                // ---- reactions (victim feet)
                PackReaction(catalog, 1, SaveVfx(Fx("Reaction_Shatter", Playback.OneShot, 0f,
                    C("Ice/CFXR3 Hit Ice B (Air)").Fit(2.2f).At(1f), H("Hits and explosions/Snow hit").Fit(2f).At(1f),
                    C("Impacts/CFXR2 Ground Hit").Fit(3f).Tint(HueFrost)), pooled: true));
                PackReaction(catalog, 2, SaveVfx(Fx("Reaction_Melt", Playback.OneShot, 0f,
                    C("Fire/CFXR3 Hit Fire B (Air)").Fit(1.4f).At(1f), C("Liquids/CFXR Water Splash (Smaller)").Fit(1.2f),
                    H("Smoke effects/Smoke puff").Fit(1.2f).At(1f)), pooled: true));
                PackReaction(catalog, 3, SaveVfx(Fx("Reaction_Freeze", Playback.OneShot, 0f,
                    H("Hits and explosions/Snow hit").Fit(1.6f).At(1f), C("Ice/CFXR3 Hit Ice B (Air)").Fit(1.6f).At(1f),
                    C("Impacts/CFXR2 Ground Hit").Fit(2.2f).Tint(HueFrost)), pooled: true));
                PackReaction(catalog, 4, SaveVfx(Fx("Reaction_Electrocute", Playback.OneShot, 0f,
                    C("Electric/CFXR3 Hit Electric C (Air)").Fit(1.6f).At(1f), H("Hits and explosions/Electro hit").Fit(1.4f).At(1f),
                    H("Sparks/Sparks explode yellow").Fit(1.2f).At(1f)), pooled: true));
                PackReaction(catalog, 5, SaveVfx(Fx("Reaction_Steam", Playback.OneShot, 0f,
                    C("Explosions/CFXR Explosion Smoke 2 Solo (HDR)").Fit(3f).At(0.6f), H("Smoke effects/Smoke puff").Fit(2.5f).At(0.8f),
                    C("Liquids/CFXR Water Splash (Smaller)").Fit(2f), C("Impacts/CFXR2 Ground Hit").Fit(3f).Tint(HueWater)), pooled: true));
                PackReaction(catalog, 6, SaveVfx(Fx("Reaction_Firestorm", Playback.OneShot, 0f,
                    C("Explosions/CFXR3 Fire Explosion B").Fit(3f), C("Explosions/CFXR Explosion 1").Fit(2.5f),
                    C("Impacts/CFXR2 Ground Hit").Fit(4.5f).Tint(HueFire), C("Nature/CFXR4 Wind Trails").Fit(4f).Cap(40)), pooled: true));
            }

            // ---- level feedback (player space, feet at 0)
            SaveVfx(Fx("LevelUpBurst", Playback.OneShot, 0f,
                H("Hits and explosions/Holy hit").Fit(1.2f).At(1f), C("Impacts/CFXR2 Ground Hit").Fit(1.6f).Tint(HueGold)), pooled: true);
            SaveVfx(Fx("LevelUpMilestone", Playback.OneShot, 0f,
                C("Explosions/CFXR4 Firework 1 Cyan-Purple (HDR)").Fit(2f).At(1.5f).Tint(HueGold),
                H("Hits and explosions/Holy hit").Fit(2f).At(1f), C("Impacts/CFXR2 Ground Hit").Fit(3f).Tint(HueGold),
                H("Sparks/Sparks explode yellow").Fit(1.5f).At(1f)), pooled: true);
            SaveVfx(Fx("LevelAura", Playback.Loop, 0f,
                C("Misc/CFXR2 Shiny Item (Loop)").Fit(0.8f).At(1f).Tint(HueGold).Cap(40)), pooled: true);
            SaveVfx(Fx("LevelAuraMax", Playback.Loop, 0f,
                C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(1f).Tint(HueGold).Cap(60),
                C("Misc/CFXR2 Shiny Item (Loop)").Fit(1f).At(1f).Tint(HueGold).Cap(40)), pooled: true);

            AssetDatabase.SaveAssets();
            Debug.Log($"[FeedbackAssetBuilder] Pack VFX built under {VfxPrefabsFolder} ({converted} material(s) converted).");
        }

        private static void PackStatus(ElementCatalog catalog, StatusKind kind, GameObject prefab)
        {
            if (prefab != null) AssignStatus(catalog, kind, prefab);
        }

        private static void PackZone(ElementCatalog catalog, byte kind, GameObject prefab)
        {
            if (prefab != null) AssignZone(catalog, kind, prefab);
        }

        private static void PackReaction(ElementCatalog catalog, byte id, GameObject prefab)
        {
            if (prefab != null) AssignReaction(catalog, id, prefab);
        }

        // ------------------------------------------------------------------ layer fluent helpers

        private static Layer Fit(this Layer layer, float radius) { layer.FitRadius = radius; return layer; }
        private static Layer At(this Layer layer, float y) { layer.Y = y; return layer; }
        private static Layer Cap(this Layer layer, int particles) { layer.MaxParticles = particles; return layer; }
        private static Layer Once(this Layer layer) { layer.OnceOnly = true; return layer; }
        private static Layer Tint(this Layer layer, float hue) { layer.Hue = hue; return layer; }
        private static Layer Dark(this Layer layer, Color multiply) { layer.Multiply = multiply; return layer; }
        private static Layer Discs(this Layer layer, float radius, bool down) { layer.Disc = radius; layer.Down = down; return layer; }
        private static Layer GroundFire(this Layer layer) { layer.Disc = 1f; layer.Radial = true; return layer; }

        // ------------------------------------------------------------------ construction

        private static float Radius(SpellDefinition spell, float fallback) =>
            spell != null && spell.Radius > 0f ? spell.Radius : fallback;

        private static SpellDefinition LoadSpell(string path)
        {
            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(path);
            if (spell == null) Debug.LogWarning($"[FeedbackAssetBuilder] Spell asset missing at {path}; pack visuals skipped for it.");
            return spell;
        }

        private static void SetSpell(SpellDefinition spell, GameObject cast, GameObject projectile,
            GameObject impact, GameObject decor)
        {
            if (spell == null) return;
            if (cast != null) spell.CastVisual = cast;
            if (projectile != null) spell.ProjectileVisual = projectile;
            if (impact != null) spell.ImpactVisual = impact;
            if (decor != null) spell.AreaDecorVisual = decor;
            EditorUtility.SetDirty(spell);
        }

        private sealed class BuiltFx
        {
            public GameObject Root;
            public Playback Mode;
            public float PlayOverride;
            public List<ParticleSystem> Radial = new();
            public List<Transform> RadialTransforms = new();
            public List<Renderer> Meshes = new();
        }

        private static BuiltFx Fx(string name, Playback mode, float playSeconds, params Layer[] layers)
        {
            var root = new GameObject(name);
            var built = new BuiltFx { Root = root, Mode = mode, PlayOverride = playSeconds };
            int index = 0;
            foreach (var layer in layers)
            {
                var clone = VfxPrefabTools.Clone(layer.Source);
                if (clone == null) continue;
                clone.name = $"L{index++}_{clone.name}";
                bool loop = mode == Playback.Loop && !layer.OnceOnly;
                VfxPrefabTools.SetLoop(clone, loop);
                VfxPrefabTools.UseHierarchyScaling(clone);
                if (layer.Hue >= 0f) VfxPrefabTools.ShiftHue(clone, layer.Hue);
                if (layer.Multiply.HasValue) VfxPrefabTools.Multiply(clone, layer.Multiply.Value);
                float measured = VfxPrefabTools.MeasureRadius(clone, out _);
                float scale = 1f;
                if (layer.Disc > 0f)
                    VfxPrefabTools.ToDiscEmitters(clone, layer.Disc, layer.Down, measured);
                else if (layer.FitRadius > 0f && measured > 0.01f)
                    scale = Mathf.Clamp(layer.FitRadius / measured, 0.1f, 8f);
                else
                    scale = layer.Scale;
                if (!Mathf.Approximately(layer.Density, 1f)) VfxPrefabTools.ScaleEmission(clone, layer.Density);
                VfxPrefabTools.CapParticles(clone, layer.MaxParticles, layer.MaxParticles * 3);
                clone.transform.SetParent(root.transform, false);
                clone.transform.localPosition = new Vector3(0f, layer.Y, 0f);
                clone.transform.localScale = Vector3.one * scale;
                if (layer.Radial)
                    built.Radial.AddRange(clone.GetComponentsInChildren<ParticleSystem>(true));
            }
            return built;
        }

        private static BuiltFx BuildPackZone(string name, string discMaterialPath, params Layer[] layers)
        {
            var built = Fx(name, Playback.Loop, 0f, layers);
            var disc = AssetDatabase.LoadAssetAtPath<Material>(discMaterialPath);
            if (disc != null)
            {
                var discRoot = CreateGroundDisc(built.Root.transform, disc, out var renderer);
                built.RadialTransforms.Add(discRoot);
                built.Meshes.Add(renderer);
            }
            return built;
        }

        private static GameObject SaveVfx(BuiltFx fx, bool pooled = false, bool timed = false)
        {
            var root = fx.Root;
            if (root.transform.childCount == 0)
            {
                Object.DestroyImmediate(root);
                Debug.LogWarning("[FeedbackAssetBuilder] A pack effect ended up empty; keeping the placeholder for it.");
                return null;
            }

            bool loop = fx.Mode == Playback.Loop;
            float tail = VfxPrefabTools.TailSeconds(root);
            float oneShot = Mathf.Min(VfxPrefabTools.OneShotSeconds(root), 3.5f);

            if (pooled)
            {
                float lifetime = loop ? Mathf.Max(0.5f, tail) : Mathf.Max(0.5f, oneShot);
                SetupPooled(root, lifetime,
                    fx.Meshes.Count > 0 ? fx.Meshes.ToArray() : null,
                    fx.RadialTransforms.Count > 0 ? fx.RadialTransforms.ToArray() : null,
                    fx.Radial.Count > 0 ? fx.Radial.ToArray() : null);
            }
            if (timed)
            {
                float play = fx.PlayOverride > 0f ? fx.PlayOverride : Mathf.Max(0.2f, oneShot - 0.6f);
                float fade = Mathf.Clamp(loop ? Mathf.Max(tail, 0.4f) : oneShot - play, 0.3f, 1.5f);
                var effect = GetOrAdd<TimedEffect>(root);
                SetField(effect, "playSeconds", p => p.floatValue = play);
                SetField(effect, "fadeSeconds", p => p.floatValue = fade);
            }
            else if (!pooled && !loop)
            {
                // One-shot impacts always get a timer so SpellWorld never cuts them early.
                float play = fx.PlayOverride > 0f ? fx.PlayOverride : Mathf.Max(0.2f, oneShot - 0.5f);
                var effect = GetOrAdd<TimedEffect>(root);
                SetField(effect, "playSeconds", p => p.floatValue = play);
                SetField(effect, "fadeSeconds", p => p.floatValue = Mathf.Clamp(oneShot - play + 0.4f, 0.3f, 1.5f));
            }
            return SavePrefab(root, VfxPrefabsFolder + "/" + root.name + ".prefab");
        }

        private static void EnsureVfxFallbackMaterial()
        {
            var fallback = LoadOrCreateMaterial(VfxPrefabTools.FallbackMaterialPath, ParticlesUnlitShader);
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftDotTexturePath);
            SetupTransparent(fallback, additiveBlend: true, dot, new Color(1f, 0.8f, 0.5f, 0.6f));
        }
    }
}
