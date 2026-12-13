using BuyucuArena.Feedback;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Readability pass for spell attacks: every cast gets a short burst at the staff (and a glow at
    /// the feet for medium and ultimate spells), projectiles get a bright core, glow and trail, and
    /// ground spells get a streak from the hand to the target (meteor and comet also fall onto it).
    /// All of it is generated here from soft-dot/ring textures so the look does not depend on pack
    /// shaders; pack prefabs only add flavour (runes) on ultimates.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        private const string CoreDotTexturePath = TexturesFolder + "/CoreDot.asset";
        private const string CoreMaterialPath = MaterialsFolder + "/VfxCore.mat";

        private static Material _rGlow, _rCore, _rRing, _rTrail;

        public enum SpellTier { Light, Medium, Ultimate }

        public struct Palette
        {
            public Color Core, Mid, Edge;
            public Palette(string core, string mid, string edge)
            {
                ColorUtility.TryParseHtmlString(core, out Core);
                ColorUtility.TryParseHtmlString(mid, out Mid);
                ColorUtility.TryParseHtmlString(edge, out Edge);
            }
        }

        // Class palettes from docs/superpowers/research/2026-12-10-5-sinif-kombo-ve-gorsel-arastirma.md section 4.
        private static readonly Palette PaletteFire = new("#FFE4A0", "#FF782E", "#A33826");
        private static readonly Palette PaletteFrost = new("#E5FAFF", "#91CDFF", "#355A91");
        private static readonly Palette PaletteStorm = new("#FFF3B0", "#FFDE65", "#895BDB");
        private static readonly Palette PaletteWind = new("#EAFFF6", "#7DF0C8", "#2A9C86");
        private static readonly Palette PaletteWater = new("#BEFFE4", "#2BC6A5", "#126D69");
        private static readonly Palette PaletteEarth = new("#F1D6A2", "#C08E55", "#67513E");

        private enum ProjectileStyle { Plain, Water, Rock }

        private struct SpellLook
        {
            public string File;
            public Palette Palette;
            public SpellTier Tier;
            public float Core;
            public float TrailTime;
            public float TrailWidth;
            public bool Crackle;
            public ProjectileStyle Style;
            public SpellLook(string file, Palette palette, SpellTier tier, float core = 0f, float trailTime = 0.3f,
                float trailWidth = 0.25f, bool crackle = false, ProjectileStyle style = ProjectileStyle.Plain)
            {
                File = file; Palette = palette; Tier = tier; Core = core; TrailTime = trailTime;
                TrailWidth = trailWidth; Crackle = crackle; Style = style;
            }
        }

        private static readonly SpellLook[] Looks =
        {
            new("FireBolt", PaletteFire, SpellTier.Light, 0.46f, 0.15f, 0.34f),
            new("Spark", PaletteFire, SpellTier.Light, 0.3f, 0.15f, 0.2f),
            new("IceLance", PaletteFrost, SpellTier.Light, 0.36f, 0.16f, 0.22f),
            new("IceShards", PaletteFrost, SpellTier.Light, 0.3f, 0.15f, 0.18f),
            new("Lightning", PaletteStorm, SpellTier.Light, 0.4f, 0.09f, 0.22f, crackle: true),
            new("Shatter", PaletteFrost, SpellTier.Medium, 0.5f, 0.16f, 0.4f),
            new("Blast", PaletteFire, SpellTier.Medium),
            new("LavaPool", PaletteFire, SpellTier.Medium),
            new("Blizzard", PaletteFrost, SpellTier.Medium),
            new("StaticRain", PaletteStorm, SpellTier.Medium),
            new("RainCloud", PaletteWater, SpellTier.Medium),
            new("WindBlast", PaletteWind, SpellTier.Medium),
            new("Tornado", PaletteWind, SpellTier.Medium),
            new("Meteor", PaletteFire, SpellTier.Ultimate),
            new("GlacialAge", PaletteFrost, SpellTier.Ultimate),
            new("Cyclone", PaletteWind, SpellTier.Ultimate),
            new("WaterBead", PaletteWater, SpellTier.Light, 0.4f, 0.16f, 0.26f, style: ProjectileStyle.Water),
            new("Undertow", PaletteWater, SpellTier.Medium),
            new("Shallows", PaletteWater, SpellTier.Medium),
            new("FoamRing", PaletteWater, SpellTier.Medium),
            new("Tide", PaletteWater, SpellTier.Ultimate),
            new("Pebble", PaletteEarth, SpellTier.Light, 0.26f, 0.12f, 0.16f, style: ProjectileStyle.Rock),
            new("RockHammer", PaletteEarth, SpellTier.Medium, 0.42f, 0.16f, 0.32f, style: ProjectileStyle.Rock),
            new("FaultStrike", PaletteEarth, SpellTier.Medium),
            new("RubbleVolley", PaletteEarth, SpellTier.Light, 0.24f, 0.1f, 0.14f, style: ProjectileStyle.Rock),
            new("Collapse", PaletteEarth, SpellTier.Medium),
            new("Quake", PaletteEarth, SpellTier.Ultimate),
        };

        /// <summary>Loads (or creates) the particle materials shared by every generated effect.</summary>
        private static bool PrepareReadabilityMaterials()
        {
            var coreTex = LoadOrCreateRadialTexture(CoreDotTexturePath, 64,
                r => 1f - Mathf.SmoothStep(0.35f, 1f, r));
            var coreMat = LoadOrCreateMaterial(CoreMaterialPath, ParticlesUnlitShader);
            SetupTransparent(coreMat, additiveBlend: true, coreTex, Color.white);
            _rGlow = AssetDatabase.LoadAssetAtPath<Material>(AdditiveMaterialPath);
            _rRing = AssetDatabase.LoadAssetAtPath<Material>(ShockwaveMaterialPath);
            _rTrail = AssetDatabase.LoadAssetAtPath<Material>(TrailMaterialPath);
            _rCore = coreMat;
            PrepareEarthAssets();
            if (_rGlow != null && _rRing != null && _rTrail != null) return true;
            Debug.LogWarning("[FeedbackAssetBuilder] Particle materials missing; readability pass skipped.");
            return false;
        }

        private static void ApplyReadability()
        {
            if (_rGlow == null && !PrepareReadabilityMaterials()) return;
            Material glow = _rGlow, coreMat = _rCore, ring = _rRing, trail = _rTrail;

            foreach (var old in new[] { "Cast_Fire", "Cast_Frost", "Cast_Storm" })
                AssetDatabase.DeleteAsset(VfxPrefabsFolder + "/" + old + ".prefab");

            foreach (var look in Looks)
            {
                var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellsFolder + "/" + look.File + ".asset");
                if (spell == null)
                {
                    Debug.LogWarning($"[FeedbackAssetBuilder] Spell asset {look.File} missing; readability skipped for it.");
                    continue;
                }
                bool ground = spell.Kind == SpellKind.GroundArea;

                spell.CastVisual = SaveVfx(BuildCastSignature(look), pooled: true);
                if (look.Tier != SpellTier.Light)
                    spell.CastGroundVisual = SaveVfx(BuildCastGround("CastGround_" + look.File, look,
                        look.Tier == SpellTier.Ultimate ? 3.4f : 1.7f, glow, ring), pooled: true);
                if (ground)
                    spell.LinkVisual = SavePrefab(BuildLink("Link_" + look.File, look, glow, coreMat, trail),
                        VfxPrefabsFolder + "/Link_" + look.File + ".prefab");
                else
                    spell.ProjectileVisual = SavePrefab(BuildProjectile(look.File + "_Projectile", look, glow, coreMat, trail),
                        VfxPrefabsFolder + "/" + look.File + "_Projectile.prefab");
                EditorUtility.SetDirty(spell);
            }

            AssignFall("Meteor", PaletteFire, 2.6f, glow, coreMat, trail, K.Fire);
            AssignFall("GlacialAge", PaletteFrost, 2.2f, glow, coreMat, trail, glow);
        }

        private static void AssignFall(string file, Palette palette, float size, Material glow, Material core, Material trail, Material flame)
        {
            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellsFolder + "/" + file + ".asset");
            if (spell == null) return;
            spell.FallVisual = SavePrefab(BuildFall(file + "_Fall", palette, size, glow, core, trail, flame),
                VfxPrefabsFolder + "/" + file + "_Fall.prefab");
            EditorUtility.SetDirty(spell);
        }

        // ------------------------------------------------------------------ projectile / link / fall

        private static GameObject BuildProjectile(string name, SpellLook look, Material glow, Material coreMat, Material trail)
        {
            var root = new GameObject(name);
            AddGlowCore(root.transform, look.Palette, look.Core, glow, coreMat);
            AddEmbers(root.transform, look.Palette, glow, 36f, look.Core * 0.25f);
            AddTrail(root, "Trail", trail, look.TrailTime, look.TrailWidth, look.Palette.Mid, look.Palette.Edge);
            AddTrail(root, "TrailCore", trail, look.TrailTime * 0.6f, look.TrailWidth * 0.4f, look.Palette.Core, look.Palette.Mid);
            if (look.Crackle) AddCrackle(root.transform, look.Palette, glow, look.Core);
            if (look.Style == ProjectileStyle.Water) AddDroplets(root, look.Palette, glow, look.Core);
            if (look.Style == ProjectileStyle.Rock) AddRockCore(root, look.Palette, look.Core, glow);
            return root;
        }

        private static GameObject BuildLink(string name, SpellLook look, Material glow, Material coreMat, Material trail)
        {
            var root = new GameObject(name);
            float core = look.Tier == SpellTier.Ultimate ? 0.55f : 0.38f;
            AddGlowCore(root.transform, look.Palette, core, glow, coreMat);
            AddEmbers(root.transform, look.Palette, glow, 50f, core * 0.3f);
            AddTrail(root, "Trail", trail, 0.4f, core * 0.9f, look.Palette.Mid, look.Palette.Edge);
            AddTrail(root, "TrailCore", trail, 0.25f, core * 0.35f, look.Palette.Core, look.Palette.Mid);
            GetOrAdd<CastLink>(root);
            return root;
        }

        private static GameObject BuildFall(string name, Palette palette, float size, Material glow, Material coreMat, Material trail, Material flame)
        {
            var root = new GameObject(name);
            AddGlowCore(root.transform, palette, size * 0.7f, glow, coreMat);

            var body = CreateSystem("Flame", root.transform, flame);
            var main = body.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size * 1.3f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            var emission = body.emission;
            emission.rateOverTime = 60f;
            var shape = body.shape;
            shape.enabled = false;
            SetColorOverLifetime(body, Gradient3(palette.Core, palette.Mid, palette.Edge, 0.9f, 0f));
            SetSizeOverLifetime(body, 1f, 0.3f);

            AddEmbers(root.transform, palette, glow, 90f, size * 0.12f);
            AddTrail(root, "Trail", trail, 1.3f, size * 0.55f, palette.Mid, palette.Edge);
            AddTrail(root, "TrailCore", trail, 0.8f, size * 0.25f, palette.Core, palette.Mid);
            GetOrAdd<FallingBody>(root);
            return root;
        }

        private static void AddGlowCore(Transform parent, Palette p, float core, Material glow, Material coreMat)
        {
            var halo = CreateSystem("Glow", parent, glow);
            ConfigureLoopingBlob(halo, core * 3.4f, new Color(p.Mid.r, p.Mid.g, p.Mid.b, 0.55f));
            var disc = CreateSystem("Core", parent, coreMat);
            ConfigureLoopingBlob(disc, core, p.Core);
        }

        private static void ConfigureLoopingBlob(ParticleSystem system, float size, Color color)
        {
            var main = system.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 0.1f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 12;
            var emission = system.emission;
            emission.rateOverTime = 50f;
            var shape = system.shape;
            shape.enabled = false;
        }

        private static void AddEmbers(Transform parent, Palette p, Material glow, float rate, float size)
        {
            var embers = CreateSystem("Embers", parent, glow);
            var main = embers.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            var emission = embers.emission;
            emission.rateOverTime = rate;
            var shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.05f, size * 1.2f);
            SetColorOverLifetime(embers, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            SetSizeOverLifetime(embers, 1f, 0f);
        }

        private static void AddCrackle(Transform parent, Palette p, Material glow, float core)
        {
            var arcs = CreateSystem("Crackle", parent, glow);
            var main = arcs.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var emission = arcs.emission;
            emission.rateOverTime = 70f;
            var shape = arcs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = core * 0.4f;
            var renderer = arcs.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.5f;
            renderer.velocityScale = 0.05f;
            SetColorOverLifetime(arcs, Gradient2(p.Core, p.Edge, 1f, 0f));
        }

        private static void AddTrail(GameObject root, string name, Material material, float time, float width, Color from, Color to)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = time;
            trail.minVertexDistance = 0.05f;
            trail.widthCurve = AnimationCurve.Linear(0f, width, 1f, 0f);
            trail.colorGradient = Gradient2(from, to, 1f, 0f);
            trail.numCapVertices = 4;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
        }

        // ------------------------------------------------------------------ cast flashes

        /// <summary>Flash, hot core, expanding ring and spark spray: the shared "something just happened here" punch.</summary>
        private static void AddBurst(Transform root, Palette p, float size, float life, int sparks)
        {
            var flash = CreateSystem("Flash", root, _rGlow);
            var main = flash.main;
            ConfigureBurstMain(ref main, life, life, 0f, 0f, size * 1.5f, size * 1.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            SetBurst(flash, 1);
            DisableShape(flash);
            SetColorOverLifetime(flash, Gradient2(p.Mid, p.Edge, 0.9f, 0f));
            SetSizeOverLifetime(flash, 0.5f, 1f);

            var hot = CreateSystem("HotCore", root, _rCore);
            main = hot.main;
            ConfigureBurstMain(ref main, life * 0.7f, life * 0.7f, 0f, 0f, size * 0.7f, size * 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            SetBurst(hot, 1);
            DisableShape(hot);
            SetColorOverLifetime(hot, Gradient2(p.Core, p.Mid, 1f, 0f));
            SetSizeOverLifetime(hot, 1f, 0.3f);

            var halo = CreateSystem("Ring", root, _rRing);
            main = halo.main;
            ConfigureBurstMain(ref main, life, life, 0f, 0f, size * 2.4f, size * 2.4f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            SetBurst(halo, 1);
            DisableShape(halo);
            SetColorOverLifetime(halo, Gradient2(p.Core, p.Mid, 1f, 0f));
            SetSizeOverLifetime(halo, 0.15f, 1f);

            var spray = CreateSystem("Sparks", root, _rGlow);
            main = spray.main;
            ConfigureBurstMain(ref main, life, life * 1.6f, 3f * size, 7f * size, 0.07f, 0.16f);
            SetBurst(spray, sparks);
            SetSphereShape(spray, 0.12f);
            var renderer = spray.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.2f;
            renderer.velocityScale = 0.05f;
            SetColorOverLifetime(spray, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            SetSizeOverLifetime(spray, 1f, 0.2f);
        }

        /// <summary>Adds the shared burst under an existing effect (impacts), so even small hits flash visibly.</summary>
        private static BuiltFx WithBurst(BuiltFx fx, Palette p, float size, int sparks = 28, float lift = 0f)
        {
            var holder = new GameObject("Burst");
            holder.transform.SetParent(fx.Root.transform, false);
            holder.transform.localPosition = Vector3.up * lift;
            AddBurst(holder.transform, p, size, 0.35f, sparks);
            return fx;
        }

        /// <summary>Glow and expanding ring on the floor under the caster; ultimates add a pack rune.</summary>
        private static BuiltFx BuildCastGround(string name, SpellLook look, float radius, Material glow, Material ring)
        {
            var p = look.Palette;
            bool ultimate = look.Tier == SpellTier.Ultimate;
            float life = ultimate ? 0.7f : 0.5f;
            var root = new GameObject(name);

            var disc = CreateSystem("FloorGlow", root.transform, glow);
            var main = disc.main;
            ConfigureBurstMain(ref main, life, life, 0f, 0f, radius * 2f, radius * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            SetBurst(disc, 1);
            DisableShape(disc);
            disc.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            SetColorOverLifetime(disc, Gradient2(p.Mid, p.Edge, 0.85f, 0f));
            SetSizeOverLifetime(disc, 0.6f, 1f);

            var wave = CreateSystem("FloorRing", root.transform, ring);
            main = wave.main;
            ConfigureBurstMain(ref main, life * 0.8f, life * 0.8f, 0f, 0f, radius * 2.6f, radius * 2.6f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            SetBurst(wave, 1);
            DisableShape(wave);
            wave.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            SetColorOverLifetime(wave, Gradient2(p.Core, p.Mid, 1f, 0f));
            SetSizeOverLifetime(wave, 0.2f, 1f);

            var motes = CreateSystem("Motes", root.transform, glow);
            main = motes.main;
            ConfigureBurstMain(ref main, life, life * 1.3f, 1.2f, 2.6f, 0.1f, 0.22f);
            main.gravityModifier = -0.1f;
            SetBurst(motes, ultimate ? 30 : 16);
            var shape = motes.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.85f;
            shape.radiusThickness = 0.3f;
            motes.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            SetColorOverLifetime(motes, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            SetSizeOverLifetime(motes, 1f, 0.2f);

            var built = new BuiltFx { Root = root, Mode = Playback.OneShot };
            if (ultimate)
            {
                var rune = C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(radius * 0.95f).Tint(HueOf(p));
                if (p.Mid == PaletteEarth.Mid) rune.Paint(EarthClay);
                AddLayer(built, rune, 0);
            }
            return built;
        }

        // ------------------------------------------------------------------ status auras (player space, feet at 0)

        private static ParticleSystem AuraSystem(Transform parent, string name, Material material, float rate, float life,
            float sizeMin, float sizeMax, float speed, int max)
        {
            var system = CreateSystem(name, parent, material);
            var main = system.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            var emission = system.emission;
            emission.rateOverTime = rate;
            return system;
        }

        /// <summary>Flat disc emitter at height <paramref name="y"/>; particles leave straight up or straight down.</summary>
        private static void CircleShape(ParticleSystem system, float radius, float y, bool up)
        {
            system.transform.localPosition = new Vector3(0f, y, 0f);
            system.transform.localRotation = Quaternion.Euler(up ? -90f : 90f, 0f, 0f);
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.arc = 360f;
            shape.position = Vector3.zero;
            shape.rotation = Vector3.zero;
        }

        private static BuiltFx BuildBurningAura()
        {
            var p = PaletteFire;
            var root = new GameObject("Status_Burning");
            var flames = AuraSystem(root.transform, "Flames", K.Fire, 22f, 0.7f, 0.8f, 1.2f, 1.2f, 50);
            CircleShape(flames, 0.32f, 0.25f, up: true);
            SetColorOverLifetime(flames, Gradient3(p.Core, p.Mid, p.Edge, 0.95f, 0f));
            SetSizeOverLifetime(flames, 1f, 0.35f);
            var embers = AuraSystem(root.transform, "Embers", _rGlow, 24f, 0.9f, 0.07f, 0.14f, 1.6f, 40);
            CircleShape(embers, 0.4f, 0.4f, up: true);
            SetColorOverLifetime(embers, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            var glow = AuraSystem(root.transform, "BodyGlow", _rGlow, 6f, 0.5f, 1.5f, 1.8f, 0f, 8);
            glow.transform.localPosition = Vector3.up * 1f;
            main_Local(glow);
            SetColorOverLifetime(glow, Gradient2(p.Mid, p.Edge, 0.5f, 0f));
            return new BuiltFx { Root = root, Mode = Playback.Loop };
        }

        private static BuiltFx BuildWetAura()
        {
            var p = PaletteWater;
            var root = new GameObject("Status_Wet");
            var drops = AuraSystem(root.transform, "Drips", _rGlow, 22f, 0.8f, 0.05f, 0.09f, 0.4f, 40);
            CircleShape(drops, 0.42f, 2.1f, up: false);
            var main = drops.main;
            main.gravityModifier = 1.2f;
            var renderer = drops.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.5f;
            renderer.velocityScale = 0.12f;
            SetColorOverLifetime(drops, Gradient2(p.Core, p.Mid, 1f, 0f));
            var ripple = AuraSystem(root.transform, "Ripple", _rRing, 1.4f, 0.9f, 1.4f, 1.4f, 0f, 4);
            ripple.transform.localPosition = Vector3.up * 0.04f;
            ripple.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            main_Local(ripple);
            DisableShape(ripple);
            SetColorOverLifetime(ripple, Gradient2(p.Core, p.Mid, 0.8f, 0f));
            SetSizeOverLifetime(ripple, 0.3f, 1f);
            return new BuiltFx { Root = root, Mode = Playback.Loop };
        }

        private static BuiltFx BuildChilledAura()
        {
            var p = PaletteFrost;
            var root = new GameObject("Status_Chilled");
            var mist = AuraSystem(root.transform, "Mist", K.Mist, 9f, 1.1f, 0.9f, 1.4f, 0.25f, 24);
            CircleShape(mist, 0.45f, 0.1f, up: true);
            SetColorOverLifetime(mist, Gradient2(p.Mid, p.Core, 0.55f, 0f));
            var flakes = AuraSystem(root.transform, "Flakes", _rGlow, 14f, 1.1f, 0.06f, 0.12f, 0.5f, 30);
            CircleShape(flakes, 0.45f, 0.2f, up: true);
            SetColorOverLifetime(flakes, Gradient2(p.Core, p.Mid, 1f, 0f));
            var ring = AuraSystem(root.transform, "FrostRing", _rRing, 1f, 1.2f, 1.3f, 1.3f, 0f, 3);
            ring.transform.localPosition = Vector3.up * 0.04f;
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            main_Local(ring);
            DisableShape(ring);
            SetColorOverLifetime(ring, Gradient2(p.Core, p.Edge, 0.7f, 0f));
            SetSizeOverLifetime(ring, 0.7f, 1f);
            return new BuiltFx { Root = root, Mode = Playback.Loop };
        }

        private static BuiltFx BuildStunnedAura()
        {
            var p = PaletteStorm;
            var root = new GameObject("Status_Stunned");
            var stars = AuraSystem(root.transform, "Stars", K.Glint, 4f, 1.4f, 0.4f, 0.5f, 0f, 6);
            var main = stars.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            CircleShape(stars, 0.38f, 2.15f, up: true);
            var velocity = stars.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.orbitalY = 4.5f;
            SetColorOverLifetime(stars, Gradient2(p.Core, p.Mid, 1f, 0.2f));
            var halo = AuraSystem(root.transform, "Halo", _rGlow, 3f, 0.6f, 1.0f, 1.0f, 0f, 4);
            halo.transform.localPosition = Vector3.up * 2.15f;
            main_Local(halo);
            DisableShape(halo);
            SetColorOverLifetime(halo, Gradient2(p.Mid, p.Edge, 0.5f, 0f));
            return new BuiltFx { Root = root, Mode = Playback.Loop };
        }

        // ------------------------------------------------------------------ sustained area storms (ground-space, radius in metres)

        private enum StormKind { Funnel, Snow, Rain, Lightning }

        /// <summary>Adds an always-visible procedural layer to a lingering area effect (the pack layers alone start too sparse).</summary>
        private static BuiltFx WithStorm(BuiltFx fx, StormKind kind, Palette p, float radius)
        {
            var holder = new GameObject("Storm_" + kind);
            holder.transform.SetParent(fx.Root.transform, false);
            var t = holder.transform;
            switch (kind)
            {
                case StormKind.Funnel:
                {
                    var column = AuraSystem(t, "Column", K.Smoke, 80f, 1.5f, radius * 0.45f, radius * 0.7f, 0f, 260);
                    CircleShape(column, radius * 0.22f, 0.2f, up: true);
                    var main = column.main;
                    main.startSpeed = radius * 0.9f;
                    var vel = column.velocityOverLifetime;
                    vel.enabled = true;
                    vel.space = ParticleSystemSimulationSpace.World;
                    vel.orbitalY = 4.5f;
                    vel.radial = new ParticleSystem.MinMaxCurve(radius * 0.12f);
                    SetColorOverLifetime(column, Gradient3(p.Core, p.Mid, p.Edge, 0.85f, 0f));
                    SetSizeOverLifetime(column, 0.4f, 1.2f);
                    var streaks = AuraSystem(t, "Streaks", _rGlow, 50f, 0.9f, 0.1f, 0.2f, radius * 0.9f, 100);
                    CircleShape(streaks, radius * 0.7f, 0.1f, up: true);
                    var sv = streaks.velocityOverLifetime;
                    sv.enabled = true;
                    sv.space = ParticleSystemSimulationSpace.World;
                    sv.orbitalY = 6f;
                    var sr = streaks.GetComponent<ParticleSystemRenderer>();
                    sr.renderMode = ParticleSystemRenderMode.Stretch;
                    sr.lengthScale = 3f;
                    SetColorOverLifetime(streaks, Gradient2(p.Core, p.Mid, 0.9f, 0f));
                    var dust = AuraSystem(t, "Ring", _rRing, 1.6f, 1.6f, radius * 1.9f, radius * 1.9f, 0f, 4);
                    dust.transform.localPosition = Vector3.up * 0.05f;
                    dust.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    main_Local(dust); DisableShape(dust);
                    SetColorOverLifetime(dust, Gradient2(p.Core, p.Mid, 0.6f, 0f));
                    SetSizeOverLifetime(dust, 0.4f, 1f);
                    break;
                }
                case StormKind.Snow:
                {
                    var flakes = AuraSystem(t, "Flakes", _rGlow, 180f, 1.4f, 0.08f, 0.18f, 3.5f, 400);
                    CircleShape(flakes, radius * 0.95f, 5.5f, up: false);
                    var noise = flakes.noise;
                    noise.enabled = true; noise.strength = 1.4f; noise.frequency = 0.6f;
                    SetColorOverLifetime(flakes, Gradient2(p.Core, p.Mid, 1f, 0.2f));
                    var mist = AuraSystem(t, "Mist", K.Mist, 12f, 1.8f, radius * 0.5f, radius * 0.8f, 0.2f, 40);
                    CircleShape(mist, radius * 0.8f, 0.2f, up: true);
                    SetColorOverLifetime(mist, Gradient2(p.Mid, p.Core, 0.35f, 0f));
                    var ground = AuraSystem(t, "Frost", _rRing, 1.2f, 1.4f, radius * 1.9f, radius * 1.9f, 0f, 4);
                    ground.transform.localPosition = Vector3.up * 0.05f;
                    ground.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    main_Local(ground); DisableShape(ground);
                    SetColorOverLifetime(ground, Gradient2(p.Core, p.Edge, 0.6f, 0f));
                    break;
                }
                case StormKind.Rain:
                {
                    var cloud = AuraSystem(t, "Cloud", K.Smoke, 9f, 2.2f, radius * 0.7f, radius * 1f, 0.1f, 30);
                    CircleShape(cloud, radius * 0.6f, 4.4f, up: true);
                    SetColorOverLifetime(cloud, Gradient2(new Color(0.45f, 0.5f, 0.6f), new Color(0.3f, 0.35f, 0.45f), 0.8f, 0f));
                    var drops = AuraSystem(t, "Rain", _rGlow, 260f, 0.5f, 0.05f, 0.08f, 11f, 300);
                    CircleShape(drops, radius * 0.95f, 4.2f, up: false);
                    var rr = drops.GetComponent<ParticleSystemRenderer>();
                    rr.renderMode = ParticleSystemRenderMode.Stretch; rr.lengthScale = 3f; rr.velocityScale = 0.05f;
                    SetColorOverLifetime(drops, Gradient2(p.Core, p.Mid, 0.9f, 0.4f));
                    var splash = AuraSystem(t, "Splash", _rRing, 40f, 0.35f, 0.5f, 0.8f, 0f, 40);
                    CircleShape(splash, radius * 0.95f, 0.05f, up: true);
                    splash.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    var sm = splash.main; sm.simulationSpace = ParticleSystemSimulationSpace.World;
                    SetColorOverLifetime(splash, Gradient2(p.Core, p.Mid, 0.8f, 0f));
                    SetSizeOverLifetime(splash, 0.2f, 1f);
                    break;
                }
                case StormKind.Lightning:
                {
                    var bolts = AuraSystem(t, "Bolts", K.Bolt, 5f, 0.18f, 3f, 4f, 0f, 12);
                    CircleShape(bolts, radius * 0.9f, 3f, up: true);
                    var br = bolts.GetComponent<ParticleSystemRenderer>();
                    br.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                    var bm = bolts.main; bm.startRotation = 0f; bm.simulationSpace = ParticleSystemSimulationSpace.World;
                    SetColorOverLifetime(bolts, Gradient2(p.Core, p.Mid, 1f, 0f));
                    var flash = AuraSystem(t, "GroundFlash", _rGlow, 5f, 0.25f, radius * 0.5f, radius * 0.7f, 0f, 12);
                    CircleShape(flash, radius * 0.9f, 0.1f, up: true);
                    flash.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    var fm = flash.main; fm.simulationSpace = ParticleSystemSimulationSpace.World;
                    SetColorOverLifetime(flash, Gradient2(p.Core, p.Mid, 0.9f, 0f));
                    var motes = AuraSystem(t, "Sparks", _rGlow, 60f, 0.6f, 0.06f, 0.12f, 6f, 120);
                    CircleShape(motes, radius * 0.95f, 3.5f, up: false);
                    var mr = motes.GetComponent<ParticleSystemRenderer>();
                    mr.renderMode = ParticleSystemRenderMode.Stretch; mr.lengthScale = 2f; mr.velocityScale = 0.05f;
                    SetColorOverLifetime(motes, Gradient2(p.Core, p.Edge, 1f, 0f));
                    break;
                }
            }
            return fx;
        }

        /// <summary>Pale ice glow around the whole body plus a frost ring and rising flakes (the pack's shield sphere is an untextured solid).</summary>
        private static BuiltFx WithFrostShell(BuiltFx fx)
        {
            var p = PaletteFrost;
            var holder = new GameObject("FrostShell");
            holder.transform.SetParent(fx.Root.transform, false);
            var shell = AuraSystem(holder.transform, "Shell", _rGlow, 4f, 0.8f, 2.6f, 2.6f, 0f, 6);
            shell.transform.localPosition = Vector3.up * 1f;
            main_Local(shell); DisableShape(shell);
            SetColorOverLifetime(shell, Gradient2(p.Mid, p.Core, 0.55f, 0.35f));
            var ring = AuraSystem(holder.transform, "FloorRing", _rRing, 1.2f, 1f, 1.6f, 1.6f, 0f, 4);
            ring.transform.localPosition = Vector3.up * 0.04f;
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            main_Local(ring); DisableShape(ring);
            SetColorOverLifetime(ring, Gradient2(p.Core, p.Mid, 0.9f, 0f));
            var flakes = AuraSystem(holder.transform, "Flakes", _rGlow, 18f, 1f, 0.06f, 0.12f, 0.6f, 30);
            CircleShape(flakes, 0.5f, 0.1f, up: true);
            SetColorOverLifetime(flakes, Gradient2(p.Core, p.Mid, 1f, 0f));
            return fx;
        }

        private static void main_Local(ParticleSystem system)
        {
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
        }

        private static float HueOf(Palette p)
        {
            Color.RGBToHSV(p.Mid, out float h, out _, out _);
            return h;
        }
    }
}
