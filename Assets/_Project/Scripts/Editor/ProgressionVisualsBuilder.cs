using BuyucuArena.Feedback;
using BuyucuArena.Player;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Progression visuals, generated from code (part of <see cref="FeedbackAssetBuilder"/>, run by
    /// <see cref="FeedbackAssetBuilder.Build"/>):
    /// - level-up burst, milestone burst and the high-level auras (player space, feet at 0) used by
    ///   <see cref="LevelVisuals"/>; <see cref="ConfigureLevelVisuals"/> wires them on the player prefab.
    /// - telegraph and impact effects for the ultimate spells Meteor, Buzul Çağı and Kasırga.
    ///   Telegraphs are authored at radius 1 m (SpellWorld scales the root on X/Z by the radius),
    ///   their particle systems use Shape scaling so particle sizes stay put. Impacts are sized for
    ///   the spell's base radius at build time (SpellWorld rescales by resolved/base radius) and
    ///   finish within 2 s, when SpellWorld destroys them.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        private const string ProgressionPrefabsFolder = PrefabsFolder + "/Progression";
        public const string LevelUpBurstPath = ProgressionPrefabsFolder + "/LevelUpBurst.prefab";
        public const string LevelUpMilestonePath = ProgressionPrefabsFolder + "/LevelUpMilestone.prefab";
        public const string LevelAuraPath = ProgressionPrefabsFolder + "/LevelAura.prefab";
        public const string LevelAuraMaxPath = ProgressionPrefabsFolder + "/LevelAuraMax.prefab";

        private const string MeteorPath = SpellsFolder + "/Meteor.asset";
        private const string GlacialAgePath = SpellsFolder + "/GlacialAge.asset";
        private const string CyclonePath = SpellsFolder + "/Cyclone.asset";

        private const string MeteorRuneTexturePath = TexturesFolder + "/MeteorRune.asset";
        private const string FrostRuneTexturePath = TexturesFolder + "/FrostRune.asset";
        private const string CycloneRuneTexturePath = TexturesFolder + "/CycloneRune.asset";
        private const string MeteorTelegraphMaterialPath = MaterialsFolder + "/MeteorTelegraph.mat";
        private const string MeteorRuneMaterialPath = MaterialsFolder + "/MeteorRune.mat";
        private const string GlacialTelegraphMaterialPath = MaterialsFolder + "/GlacialTelegraph.mat";
        private const string GlacialRuneMaterialPath = MaterialsFolder + "/GlacialRune.mat";
        private const string CycloneTelegraphMaterialPath = MaterialsFolder + "/CycloneTelegraph.mat";
        private const string CycloneRuneMaterialPath = MaterialsFolder + "/CycloneRune.mat";
        private const string IceSpikeMaterialPath = MaterialsFolder + "/IceSpike.mat";

        private static readonly Color LevelCore = new(1f, 0.97f, 0.82f);
        private static readonly Color LevelGold = new(1f, 0.8f, 0.3f);
        private static readonly Color LevelDeep = new(1f, 0.55f, 0.12f);
        private static readonly Color RockHot = new(0.6f, 0.28f, 0.1f);
        private static readonly Color RockDark = new(0.12f, 0.1f, 0.09f);
        private static readonly Color DustLight = new(0.75f, 0.72f, 0.62f);
        private static readonly Color DustDark = new(0.55f, 0.52f, 0.45f);

        // ------------------------------------------------------------------ entry points

        /// <summary>
        /// Adds <see cref="LevelVisuals"/> to a player root that is being built and wires the
        /// generated effect prefabs. Call after <see cref="ConfigurePlayer"/> and after
        /// <see cref="Build"/> has generated the prefabs.
        /// </summary>
        public static void ConfigureLevelVisuals(GameObject playerRoot)
        {
            if (playerRoot == null)
                throw new System.ArgumentNullException(nameof(playerRoot));
            var progression = playerRoot.GetComponent<PlayerProgression>();
            if (progression == null)
            {
                Debug.LogWarning("[FeedbackAssetBuilder] Player has no PlayerProgression; level visuals skipped.");
                return;
            }
            var graphics = playerRoot.transform.Find("Graphics")
                ?? throw new System.InvalidOperationException("[FeedbackAssetBuilder] Player has no 'Graphics' child.");

            var visuals = GetOrAdd<LevelVisuals>(playerRoot);
            SetField(visuals, "progression", p => p.objectReferenceValue = progression);
            SetField(visuals, "anchor", p => p.objectReferenceValue = graphics);
            SetField(visuals, "milestoneLevels", p =>
            {
                byte[] levels = { 3, 7, 12, 15 };
                p.arraySize = levels.Length;
                for (int i = 0; i < levels.Length; i++) p.GetArrayElementAtIndex(i).intValue = levels[i];
            });
            SetField(visuals, "auraLevel", p => p.intValue = 10);
            SetField(visuals, "auraMaxLevel", p => p.intValue = 15);
            SetField(visuals, "levelUpEffect", p => p.objectReferenceValue = LoadEffect(LevelUpBurstPath));
            SetField(visuals, "milestoneEffect", p => p.objectReferenceValue = LoadEffect(LevelUpMilestonePath));
            SetField(visuals, "auraEffect", p => p.objectReferenceValue = LoadEffect(LevelAuraPath));
            SetField(visuals, "auraMaxEffect", p => p.objectReferenceValue = LoadEffect(LevelAuraMaxPath));
        }

        private static GameObject LoadEffect(string path)
        {
            // The pack-based variant (same file name under Assets/_Project/VFX/Prefabs) wins when it exists.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                VfxPrefabsFolder + "/" + System.IO.Path.GetFileName(path));
            if (prefab == null)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                Debug.LogWarning($"[FeedbackAssetBuilder] Missing {path}; run Build Feedback Assets first.");
            return prefab;
        }

        private static void BuildProgressionVisuals(Mats m, Texture2D telegraphTex)
        {
            EnsureFolder(PrefabsFolder, "Progression");

            // ---- level feedback
            SavePrefab(BuildLevelUpBurst(m), LevelUpBurstPath);
            SavePrefab(BuildLevelUpMilestone(m), LevelUpMilestonePath);
            SavePrefab(BuildLevelAura(m), LevelAuraPath);
            SavePrefab(BuildLevelAuraMax(m), LevelAuraMaxPath);

            // ---- ultimate spell materials
            var meteorRune = LoadOrCreateTexture(MeteorRuneTexturePath, 256, MeteorRuneAlpha);
            var frostRune = LoadOrCreateTexture(FrostRuneTexturePath, 256, FrostRuneAlpha);
            var cycloneRune = LoadOrCreateTexture(CycloneRuneTexturePath, 256, CycloneRuneAlpha);

            var meteorRing = LoadOrCreateMaterial(MeteorTelegraphMaterialPath, UnlitShader);
            SetupTransparent(meteorRing, additiveBlend: false, telegraphTex, new Color(0.95f, 0.15f, 0.03f, 0.95f));
            var meteorRuneMat = LoadOrCreateMaterial(MeteorRuneMaterialPath, UnlitShader);
            SetupTransparent(meteorRuneMat, additiveBlend: true, meteorRune, new Color(1f, 0.45f, 0.08f, 0.9f));
            var glacialRing = LoadOrCreateMaterial(GlacialTelegraphMaterialPath, UnlitShader);
            SetupTransparent(glacialRing, additiveBlend: false, telegraphTex, new Color(0.5f, 0.85f, 1f, 0.95f));
            var glacialRuneMat = LoadOrCreateMaterial(GlacialRuneMaterialPath, UnlitShader);
            SetupTransparent(glacialRuneMat, additiveBlend: true, frostRune, new Color(0.65f, 0.92f, 1f, 0.9f));
            var cycloneRing = LoadOrCreateMaterial(CycloneTelegraphMaterialPath, UnlitShader);
            SetupTransparent(cycloneRing, additiveBlend: false, telegraphTex, new Color(0.6f, 1f, 0.85f, 0.95f));
            var cycloneRuneMat = LoadOrCreateMaterial(CycloneRuneMaterialPath, UnlitShader);
            SetupTransparent(cycloneRuneMat, additiveBlend: true, cycloneRune, new Color(0.8f, 1f, 0.92f, 0.85f));
            var iceSpike = LoadOrCreateMaterial(IceSpikeMaterialPath, ParticlesUnlitShader);
            SetupTransparent(iceSpike, additiveBlend: false, null, new Color(0.82f, 0.96f, 1f, 0.75f));
            ApplyUrpImportValidation(meteorRing, meteorRuneMat, glacialRing, glacialRuneMat, cycloneRing, cycloneRuneMat, iceSpike);

            // ---- ultimate spells
            var meteor = AssetDatabase.LoadAssetAtPath<SpellDefinition>(MeteorPath);
            float meteorRadius = meteor != null && meteor.Radius > 0f ? meteor.Radius : 6f;
            AssignSpell(meteor, MeteorPath, null,
                SavePrefab(BuildMeteorImpact(m, meteorRadius), PrefabsFolder + "/MeteorImpact.prefab"),
                SavePrefab(BuildMeteorTelegraph(m, meteorRing, meteorRuneMat), PrefabsFolder + "/MeteorTelegraph.prefab"));

            var glacial = AssetDatabase.LoadAssetAtPath<SpellDefinition>(GlacialAgePath);
            float glacialRadius = glacial != null && glacial.Radius > 0f ? glacial.Radius : 7f;
            AssignSpell(glacial, GlacialAgePath, null,
                SavePrefab(BuildGlacialImpact(m, iceSpike, glacialRadius), PrefabsFolder + "/GlacialAgeImpact.prefab"),
                SavePrefab(BuildGlacialTelegraph(m, glacialRing, glacialRuneMat), PrefabsFolder + "/GlacialAgeTelegraph.prefab"));

            var cyclone = AssetDatabase.LoadAssetAtPath<SpellDefinition>(CyclonePath);
            float cycloneRadius = cyclone != null && cyclone.Radius > 0f ? cyclone.Radius : 6f;
            AssignSpell(cyclone, CyclonePath, null,
                SavePrefab(BuildCycloneImpact(m, cycloneRadius), PrefabsFolder + "/CycloneImpact.prefab"),
                SavePrefab(BuildCycloneTelegraph(m, cycloneRing, cycloneRuneMat), PrefabsFolder + "/CycloneTelegraph.prefab"));
        }

        // ------------------------------------------------------------------ level feedback (player space)

        /// <summary>Gold ground ripple, chest flash, sparks rising around the body and a quick light streak.</summary>
        private static GameObject BuildLevelUpBurst(Mats m)
        {
            var root = new GameObject("LevelUpBurst");
            Ring(root.transform, m.Shockwave, 4f, 0.5f, LevelCore, LevelGold, 0.15f, 1f);
            ColoredFlash(Center(root.transform, 1.1f), m.Additive, 2.4f, Color.white, LevelGold);

            var rise = Burst("Rise", root.transform, m.Additive, 30, new Vector2(0.6f, 1f), new Vector2(2f, 4.5f),
                new Vector2(0.06f, 0.12f), Gradient2(LevelCore, LevelGold, 1f, 0f), gravity: -0.1f);
            FlatCone(rise, 0.6f, 8f);
            Stretch(rise, 1.2f, 0.04f);
            LocalSpace(rise);

            var beam = Burst("Beam", root.transform, m.Additive, 10, new Vector2(0.25f, 0.4f), new Vector2(9f, 13f),
                new Vector2(0.25f, 0.4f), Gradient2(LevelCore, LevelGold, 0.9f, 0f), sizeFrom: 1f, sizeTo: 0.4f);
            FlatCone(beam, 0.15f, 0f);
            Stretch(beam, 3f, 0.06f);
            LocalSpace(beam);

            SetupPooled(root, 1.1f);
            return root;
        }

        /// <summary>
        /// Milestone (levels 3, 8, 10): double ripple, bigger flash, a tall light pillar, a golden
        /// spiral climbing the body and stars thrown out.
        /// </summary>
        private static GameObject BuildLevelUpMilestone(Mats m)
        {
            var root = new GameObject("LevelUpMilestone");
            Ring(root.transform, m.Shockwave, 7f, 0.6f, LevelCore, LevelGold, 0.1f, 1f);
            var ring2 = Ring(root.transform, m.Shockwave, 4.5f, 0.6f, LevelGold, LevelDeep, 0.1f, 1f);
            ring2.gameObject.name = "Ring2"; // siblings need unique names or a prefab overwrite mixes them up
            SetBursts(ring2, (0.15f, 1));
            var c = Center(root.transform, 1.1f);
            ColoredFlash(c, m.Additive, 4f, Color.white, LevelGold);

            var rise = Burst("Rise", root.transform, m.Additive, 60, new Vector2(0.8f, 1.3f), new Vector2(3f, 6f),
                new Vector2(0.07f, 0.14f), Gradient2(LevelCore, LevelGold, 1f, 0f), gravity: -0.1f);
            FlatCone(rise, 0.7f, 10f);
            Stretch(rise, 1.2f, 0.04f);
            LocalSpace(rise);

            var pillar = Burst("Pillar", root.transform, m.Additive, 24, new Vector2(0.35f, 0.5f), new Vector2(12f, 16f),
                new Vector2(0.35f, 0.55f), Gradient2(LevelCore, LevelGold, 0.95f, 0f), sizeFrom: 1f, sizeTo: 0.4f);
            FlatCone(pillar, 0.2f, 0f);
            Stretch(pillar, 4f, 0.06f);
            LocalSpace(pillar);

            var spiral = Emitting("Spiral", root.transform, m.Additive, 0.6f, 60f, new Vector2(0.5f, 0.7f),
                Vector2.zero, new Vector2(0.08f, 0.14f), Gradient2(LevelCore, LevelGold, 1f, 0f));
            FlatCircle(spiral, 0.8f);
            OrbitUp(spiral, 8f, -0.5f, 3f);
            LocalSpace(spiral);

            var stars = Burst("Stars", c, m.Star, 10, new Vector2(0.7f, 1f), new Vector2(3f, 5f),
                new Vector2(0.25f, 0.4f), Gradient2(LevelGold, LevelDeep, 1f, 0f), sizeFrom: 1f, sizeTo: 0.3f, gravity: 0.6f);
            var starsMain = stars.main;
            starsMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            SetupPooled(root, 1.6f);
            return root;
        }

        /// <summary>Level 8–9: a slowly breathing gold halo at the feet and a few motes drifting up.</summary>
        private static GameObject BuildLevelAura(Mats m)
        {
            var root = new GameObject("LevelAura");
            Halo(root.transform, m.Shockwave, 1.8f, 0.5f, 0.6f);
            var motes = Loop("Motes", root.transform, K.Glint, 6f, new Vector2(1.2f, 1.8f),
                new Vector2(0.2f, 0.5f), new Vector2(0.1f, 0.18f), Gradient2(LevelCore, LevelGold, 0.9f, 0f),
                worldSpace: true, gravity: -0.05f);
            Ellipsoid(motes, new Vector3(0.5f, 0.9f, 0.5f), new Vector3(0f, 0.9f, 0f));
            SetupPooled(root, 1.8f);
            return root;
        }

        /// <summary>
        /// Level 10: brighter, faster halo, more motes, two wisps circling the chest leaving light
        /// ribbons and light streaks rising above the head (visible from across the arena).
        /// </summary>
        private static GameObject BuildLevelAuraMax(Mats m)
        {
            var root = new GameObject("LevelAuraMax");
            Halo(root.transform, m.Shockwave, 2.4f, 0.85f, 0.45f);
            var motes = Loop("Motes", root.transform, K.Glint, 14f, new Vector2(1.2f, 1.8f),
                new Vector2(0.3f, 0.7f), new Vector2(0.1f, 0.2f), Gradient2(LevelCore, LevelGold, 1f, 0f),
                worldSpace: true, gravity: -0.08f);
            Ellipsoid(motes, new Vector3(0.55f, 0.9f, 0.55f), new Vector3(0f, 0.9f, 0f));

            var orbit = new GameObject("Orbit");
            orbit.transform.SetParent(root.transform, false);
            orbit.transform.localPosition = new Vector3(0f, 1f, 0f);
            var spinner = orbit.AddComponent<Spinner>();
            SetField(spinner, "degreesPerSecond", p => p.floatValue = 200f);
            for (int i = 0; i < 2; i++)
            {
                var wisp = Loop("Wisp" + i, orbit.transform, m.Additive, 40f, new Vector2(0.35f, 0.45f),
                    Vector2.zero, new Vector2(0.1f, 0.16f), Gradient2(LevelCore, LevelGold, 0.9f, 0f),
                    worldSpace: true, sizeFrom: 1f, sizeTo: 0.2f);
                wisp.transform.localPosition = new Vector3(i == 0 ? 0.7f : -0.7f, 0f, 0f);
                DisableShape(wisp);
            }

            var crown = Loop("Crown", root.transform, m.Additive, 10f, new Vector2(0.6f, 0.9f),
                new Vector2(3f, 5f), new Vector2(0.1f, 0.18f), Gradient2(LevelCore, LevelGold, 0.7f, 0f),
                worldSpace: false);
            FlatCone(crown, 0.25f, 4f);
            crown.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            Stretch(crown, 2.5f, 0.05f);

            SetupPooled(root, 1f);
            return root;
        }

        /// <summary>Ground ring that fades in and out and grows slightly; two overlap for a steady breathing pulse.</summary>
        private static ParticleSystem Halo(Transform parent, Material shockwave, float size, float alpha, float period)
        {
            var halo = CreateSystem("Halo", parent, shockwave);
            var main = halo.main;
            main.loop = true;
            main.duration = period;
            main.startLifetime = period * 2f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            SetBurst(halo, 1);
            main.maxParticles = 3;
            halo.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            halo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            DisableShape(halo);
            SetColorOverLifetime(halo, GradientFadeInOut(LevelCore, LevelGold, alpha));
            SetSizeOverLifetime(halo, 0.8f, 1.1f);
            return halo;
        }

        // ------------------------------------------------------------------ ultimate telegraphs (radius 1 m)

        /// <summary>
        /// Shared telegraph base: the element-coloured warning ring plus a spinning rune disc.
        /// Static meshes only on the root's scaled axes; the rune spins around Y, which stays
        /// uniform because SpellWorld scales X and Z equally.
        /// </summary>
        private static GameObject BuildUltimateTelegraphBase(string name, Material ring, Material rune,
            float runeDegreesPerSecond, float runeRadius)
        {
            var root = new GameObject(name);
            CreateMesh(PrimitiveType.Quad, "Ring", root.transform, new Vector3(0f, 0.03f, 0f),
                Quaternion.Euler(90f, 0f, 0f), new Vector3(2f, 2f, 1f), ring);
            var runeRoot = new GameObject("Rune");
            runeRoot.transform.SetParent(root.transform, false);
            runeRoot.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            var spinner = runeRoot.AddComponent<Spinner>();
            SetField(spinner, "degreesPerSecond", p => p.floatValue = runeDegreesPerSecond);
            CreateMesh(PrimitiveType.Quad, "Quad", runeRoot.transform, Vector3.zero,
                Quaternion.Euler(90f, 0f, 0f), new Vector3(runeRadius * 2f, runeRadius * 2f, 1f), rune);
            return root;
        }

        /// <summary>
        /// Meteor: blood-red ring with a slowly turning fire rune, a burning star hanging in the sky
        /// over the target, embers raining from it and heat rising from the ground.
        /// </summary>
        private static GameObject BuildMeteorTelegraph(Mats m, Material ring, Material rune)
        {
            var root = BuildUltimateTelegraphBase("MeteorTelegraph", ring, rune, 45f, 0.92f);

            var sky = Loop("SkyGlow", root.transform, K.Fire, 25f, new Vector2(0.2f, 0.25f), Vector2.zero,
                new Vector2(2.2f, 2.6f), Gradient2(FireCore, FireMid, 1f, 0f), worldSpace: false, sizeFrom: 1f, sizeTo: 0.7f);
            sky.transform.localPosition = new Vector3(0f, 9f, 0f);
            DisableShape(sky);

            var fall = Loop("FallingEmbers", root.transform, m.Additive, 30f, new Vector2(0.55f, 0.7f),
                new Vector2(13f, 16f), new Vector2(0.15f, 0.3f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: true, sizeFrom: 1f, sizeTo: 0.4f);
            fall.transform.localPosition = new Vector3(0f, 9f, 0f);
            DownCone(fall, 0.1f, 22f);
            Stretch(fall, 1.5f, 0.06f);

            var heat = Loop("Heat", root.transform, m.Additive, 30f, new Vector2(0.5f, 0.9f),
                new Vector2(0.5f, 1.5f), new Vector2(0.08f, 0.16f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: true, gravity: -0.1f);
            FlatCone(heat, 0.9f, 5f);

            ShapeScaled(sky, fall, heat);
            return root;
        }

        /// <summary>Buzul Çağı: ice-blue ring with a snowflake rune, snow falling over the area and frost mist creeping on the ground.</summary>
        private static GameObject BuildGlacialTelegraph(Mats m, Material ring, Material rune)
        {
            var root = BuildUltimateTelegraphBase("GlacialAgeTelegraph", ring, rune, -40f, 0.92f);

            var snow = Loop("Snowfall", root.transform, K.Glint, 60f, new Vector2(1.4f, 1.7f),
                new Vector2(3f, 4f), new Vector2(0.1f, 0.2f), Gradient2(Color.white, FrostCore, 1f, 0.2f),
                worldSpace: true, sizeFrom: 1f, sizeTo: 0.6f);
            snow.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            DownCone(snow, 0.9f, 0f);

            var frost = Loop("GroundFrost", root.transform, K.Mist, 14f, new Vector2(0.9f, 1.3f),
                new Vector2(0.1f, 0.4f), new Vector2(0.5f, 0.9f), Gradient2(FrostCore, FrostMid, 0.4f, 0f),
                worldSpace: true, sizeFrom: 0.6f, sizeTo: 1.3f);
            FlatCone(frost, 0.9f, 70f);

            ShapeScaled(snow, frost);
            return root;
        }

        /// <summary>Kasırga: pale-green ring with a fast spiral rune, wind streaks and dust swirling inward.</summary>
        private static GameObject BuildCycloneTelegraph(Mats m, Material ring, Material rune)
        {
            var root = BuildUltimateTelegraphBase("CycloneTelegraph", ring, rune, 360f, 0.92f);

            var swirl = Loop("Swirl", root.transform, m.Additive, 45f, new Vector2(0.6f, 0.8f), Vector2.zero,
                new Vector2(0.06f, 0.12f), Gradient2(WindCore, WindMid, 0.8f, 0f), worldSpace: true);
            FlatCircle(swirl, 1f);
            swirl.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            OrbitUp(swirl, 2.5f, -1.5f, 0.6f);
            Stretch(swirl, 2f, 0.08f);

            var dust = Loop("Dust", root.transform, K.Smoke, 8f, new Vector2(0.8f, 1.2f),
                new Vector2(0.3f, 0.8f), new Vector2(0.5f, 0.9f), Gradient2(DustLight, DustDark, 0.35f, 0f),
                worldSpace: true, sizeFrom: 0.6f, sizeTo: 1.3f);
            FlatCone(dust, 0.9f, 60f);
            OrbitUp(dust, 1.5f, -0.5f, 0.3f);

            ShapeScaled(swirl, dust);
            return root;
        }

        // ------------------------------------------------------------------ ultimate impacts (unscaled, base radius)

        /// <summary>
        /// Meteor: blinding flash, a fireball filling the radius, a fire pillar thrown up, two
        /// shockwaves, glowing rocks flung out, sparks, ground embers and a smoke cloud (≤ 1.8 s).
        /// </summary>
        private static GameObject BuildMeteorImpact(Mats m, float radius)
        {
            var root = new GameObject("MeteorImpact");
            var c = Center(root.transform, 1f);
            ColoredFlash(c, m.Additive, radius * 1.6f, Color.white, FireCore);

            var fireball = Burst("Fireball", c, K.Fire, 40, new Vector2(0.5f, 0.9f),
                new Vector2(radius * 0.6f, radius * 1.6f), new Vector2(radius * 0.25f, radius * 0.45f),
                Gradient3(FireCore, FireMid, FireEdge, 1f, 0f), sizeFrom: 1f, sizeTo: 0.3f, gravity: -0.2f);
            SetSphereShape(fireball, 0.5f);
            AddDrag(fireball, 2f);

            var pillar = Burst("Pillar", root.transform, K.Fire, 24, new Vector2(0.4f, 0.7f), new Vector2(10f, 18f),
                new Vector2(1.2f, 2.2f), Gradient3(Color.white, FireCore, FireMid, 1f, 0f), sizeFrom: 1f, sizeTo: 0.2f);
            FlatCone(pillar, radius * 0.15f, 10f);

            Ring(root.transform, m.Shockwave, radius * 2.4f, 0.4f, FireCore, FireMid, 0.1f, 1f);
            var ring2 = Ring(root.transform, m.Shockwave, radius * 1.7f, 0.5f, FireMid, FireEdge, 0.1f, 1f);
            ring2.gameObject.name = "Ring2"; // siblings need unique names or a prefab overwrite mixes them up
            SetBursts(ring2, (0.12f, 1));

            var rocks = Burst("Rocks", root.transform, m.Smoke, 26, new Vector2(0.8f, 1.2f), new Vector2(7f, 13f),
                new Vector2(0.2f, 0.45f), Gradient3(RockHot, RockDark, RockDark, 1f, 0f), sizeFrom: 1f, sizeTo: 0.8f, gravity: 2.2f);
            FlatCone(rocks, radius * 0.2f, 45f);
            var rocksMain = rocks.main;
            rocksMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            CreateSparks(root.transform, m.Additive, 40, 8f, 16f, 0.4f, 0.8f, 0.1f, 0.22f);
            CreateSmoke(root.transform, K.Smoke, 14, 1f, 3f, radius * 0.35f, radius * 0.6f, 1.2f, 1.8f);

            var embers = Burst("GroundEmbers", root.transform, m.Additive, 40, new Vector2(0.8f, 1.4f),
                new Vector2(0.5f, 2f), new Vector2(0.08f, 0.16f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f), gravity: -0.2f);
            FlatCone(embers, radius * 0.8f, 10f);
            return root;
        }

        /// <summary>
        /// Buzul Çağı: white-blue flash, a field of ice spikes bursting out of the ground across the
        /// radius (mesh particles), a frost shockwave, freezing mist rolling outward, flying shards
        /// and drifting snow (≤ 1.8 s).
        /// </summary>
        private static GameObject BuildGlacialImpact(Mats m, Material iceSpike, float radius)
        {
            var root = new GameObject("GlacialAgeImpact");
            var c = Center(root.transform, 1f);
            ColoredFlash(c, m.Additive, radius * 1.3f, Color.white, FrostMid);

            var cube = BuiltinMesh(PrimitiveType.Cube);
            IceSpikes("IceSpikes", root.transform, iceSpike, cube, 28, radius * 0.85f,
                new Vector2(0.3f, 0.55f), new Vector2(2f, 4f));
            IceSpikes("CenterSpikes", root.transform, iceSpike, cube, 5, radius * 0.2f,
                new Vector2(0.6f, 0.9f), new Vector2(4f, 6f));

            Ring(root.transform, m.Shockwave, radius * 2.3f, 0.45f, FrostCore, FrostMid, 0.1f, 1f);

            var mist = Burst("FreezeMist", root.transform, K.Mist, 26, new Vector2(1.1f, 1.6f),
                new Vector2(radius * 0.8f, radius * 1.3f), new Vector2(1.4f, 2.4f), Gradient2(FrostCore, FrostMid, 0.45f, 0f),
                sizeFrom: 0.6f, sizeTo: 1.4f);
            FlatCircle(mist, radius * 0.2f);
            mist.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            AddDrag(mist, 3f);

            var shards = Burst("Shards", c, m.Additive, 40, new Vector2(0.5f, 0.9f), new Vector2(6f, 12f),
                new Vector2(0.1f, 0.22f), Gradient3(Color.white, FrostCore, FrostEdge, 1f, 0f), gravity: 1.2f);
            Stretch(shards, 1.2f, 0.04f);

            var snow = Burst("Snow", root.transform, K.Glint, 50, new Vector2(1.2f, 1.7f), new Vector2(0.2f, 0.8f),
                new Vector2(0.1f, 0.2f), Gradient2(Color.white, FrostCore, 1f, 0f), gravity: 0.05f);
            FlatCone(snow, radius * 0.9f, 30f);
            snow.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            return root;
        }

        /// <summary>
        /// Kasırga: a spinning wind funnel widening upward, an outer ring of gusts pulling inward,
        /// debris whirled up, rain flung out of the vortex (it makes targets Wet), a dust ring and
        /// a shockwave (≤ 1.8 s).
        /// </summary>
        private static GameObject BuildCycloneImpact(Mats m, float radius)
        {
            var root = new GameObject("CycloneImpact");
            ColoredFlash(Center(root.transform, 1.5f), m.Additive, radius * 0.9f, WindCore, WindMid);
            Ring(root.transform, m.Shockwave, radius * 2.2f, 0.45f, WindCore, WindMid, 0.15f, 1f);

            var funnel = Emitting("Funnel", root.transform, m.Additive, 0.9f, 110f, new Vector2(0.7f, 0.9f),
                new Vector2(6f, 8f), new Vector2(0.12f, 0.25f), Gradient2(WindCore, WindMid, 0.8f, 0f));
            FlatCone(funnel, radius * 0.12f, 20f);
            OrbitUp(funnel, 6f, 0f, 0f);
            Stretch(funnel, 1.5f, 0.04f);
            LocalSpace(funnel);

            var gusts = Emitting("Gusts", root.transform, m.Additive, 0.9f, 50f, new Vector2(0.6f, 0.8f),
                new Vector2(2f, 3f), new Vector2(0.08f, 0.14f), Gradient2(WindCore, WindMid, 0.6f, 0f));
            FlatCone(gusts, radius * 0.6f, 35f);
            OrbitUp(gusts, 4f, -2f, 1f);
            Stretch(gusts, 2.5f, 0.06f);
            LocalSpace(gusts);

            var debris = Emitting("Debris", root.transform, K.Smoke, 0.9f, 30f, new Vector2(0.8f, 0.9f),
                new Vector2(4f, 7f), new Vector2(0.12f, 0.25f), Gradient2(DustDark, RockDark, 0.9f, 0f));
            FlatCone(debris, radius * 0.25f, 25f);
            OrbitUp(debris, 5f, 0f, 0f);
            var debrisMain = debris.main;
            debrisMain.gravityModifier = 0.3f;
            debrisMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            LocalSpace(debris);

            var rain = Burst("Rain", root.transform, m.Smoke, 0, new Vector2(0.5f, 0.8f), new Vector2(6f, 10f),
                new Vector2(0.05f, 0.09f), Gradient2(WaterMid, WaterEdge, 1f, 0.3f), sizeFrom: 1f, sizeTo: 0.8f, gravity: 1.2f);
            SetBursts(rain, (0.35f, 40));
            SetSphereShape(rain, 1f);
            rain.transform.localPosition = new Vector3(0f, 3f, 0f);
            Stretch(rain, 1.4f, 0.06f);

            var dust = Burst("Dust", root.transform, K.Smoke, 18, new Vector2(0.6f, 1f),
                new Vector2(radius * 1f, radius * 1.5f), new Vector2(0.8f, 1.4f), Gradient2(DustLight, DustDark, 0.45f, 0f),
                sizeFrom: 0.6f, sizeTo: 1.4f);
            FlatCircle(dust, radius * 0.3f);
            dust.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            AddDrag(dust, 2.5f);
            return root;
        }

        /// <summary>
        /// Ice spikes as mesh particles (stretched cubes) scattered on a ground disc: they grow out
        /// of the ground within 0.15 s, hold, then fade. Pivot is the cube centre, so half sits below
        /// the ground and the visible height is half the Y size.
        /// </summary>
        private static ParticleSystem IceSpikes(string name, Transform parent, Material material, Mesh mesh, int count,
            float radius, Vector2 width, Vector2 height)
        {
            var spikes = Burst(name, parent, material, count, new Vector2(1.5f, 1.8f), Vector2.zero, Vector2.one,
                Gradient3(Color.white, FrostCore, FrostMid, 1f, 0f));
            FlatCone(spikes, radius, 0f);
            var main = spikes.main;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(width.x, width.y);
            main.startSizeY = new ParticleSystem.MinMaxCurve(height.x, height.y);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(width.x, width.y);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

            var renderer = spikes.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.alignment = ParticleSystemRenderSpace.World;

            var sol = spikes.sizeOverLifetime;
            sol.enabled = true;
            sol.separateAxes = false;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.1f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            return spikes;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// Writes the values URP's MaterialPostprocessor (BaseShaderGUI/ParticleGUI.SetMaterialKeywords)
        /// adds when it reimports a transparent material, so a freshly created material is saved
        /// in the same state a second build run would leave it in (idempotent builds). Mirrors
        /// URP's own order: DepthOnly pass (ZWrite off) before ShadowCaster (not opaque).
        /// </summary>
        private static void ApplyUrpImportValidation(params Material[] materials)
        {
            foreach (var m in materials)
            {
                if (m.HasProperty("_Cull"))
                    m.doubleSidedGI = (int)m.GetFloat("_Cull") != (int)UnityEngine.Rendering.CullMode.Back;
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
                if (m.HasProperty("_Color") && m.HasProperty("_BaseColor"))
                    m.SetColor("_Color", m.GetColor("_BaseColor"));
                if (m.HasProperty("_CameraFadeParams"))
                    m.SetVector("_CameraFadeParams", new Vector4(0f, Mathf.Infinity, 0f, 0f));
                EditorUtility.SetDirty(m);
            }
        }

        private static void LocalSpace(ParticleSystem ps)
        {
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
        }

        /// <summary>
        /// For systems under a telegraph root that SpellWorld scales on X/Z: the emitter shape
        /// follows the radius, particle sizes do not.
        /// </summary>
        private static void ShapeScaled(params ParticleSystem[] systems)
        {
            foreach (var ps in systems)
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Shape;
            }
        }

        /// <summary>Cone emitting straight down: the system is turned +90° on X so its +Z points down.</summary>
        private static void DownCone(ParticleSystem ps, float radius, float angle)
        {
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.arc = 360f;
        }

        /// <summary>
        /// Swirl around the vertical axis for systems laid flat by <see cref="FlatCone"/> or
        /// <see cref="FlatCircle"/> (turned -90° on X, so local +Z is world up).
        /// </summary>
        private static void OrbitUp(ParticleSystem ps, float angularSpeed, float radial, float lift)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(lift);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(angularSpeed);
            vel.radial = new ParticleSystem.MinMaxCurve(radial);
        }

        private static Mesh BuiltinMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        // ------------------------------------------------------------------ rune textures ((u, v) in [-1, 1]²)

        /// <summary>Fire rune: outer and inner circles, eight teeth pointing inward, a bright centre.</summary>
        private static float MeteorRuneAlpha(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float theta = Mathf.Atan2(v, u);
            float a = Mathf.Max(Gaussian(r, 0.8f, 0.025f), Gaussian(r, 0.5f, 0.02f) * 0.8f);
            float sector = Mathf.Repeat(theta / (Mathf.PI * 2f) * 8f, 1f);
            float d = Mathf.Abs(sector - 0.5f);
            if (r > 0.55f && r < 0.78f)
            {
                float width = (r - 0.55f) / 0.23f * 0.22f;
                if (d < width) a = Mathf.Max(a, 0.85f * Mathf.Clamp01((width - d) / 0.03f));
            }
            a = Mathf.Max(a, Gaussian(r, 0f, 0.07f));
            return a;
        }

        /// <summary>Frost rune: a hexagon outline, six snowflake arms with side branches and an inner circle.</summary>
        private static float FrostRuneAlpha(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float theta = Mathf.Atan2(v, u);
            const float sixth = Mathf.PI / 3f;

            // Hexagon: distance to the flat edges.
            float hexAngle = Mathf.Repeat(theta, sixth) - sixth * 0.5f;
            float hex = r * Mathf.Cos(hexAngle) / Mathf.Cos(sixth * 0.5f);
            float a = Gaussian(hex, 0.84f, 0.022f);

            // Arms along multiples of 60°.
            float armAngle = Mathf.Repeat(theta + sixth * 0.5f, sixth) - sixth * 0.5f;
            float along = r * Mathf.Cos(armAngle);
            float across = Mathf.Abs(r * Mathf.Sin(armAngle));
            if (along < 0.78f)
                a = Mathf.Max(a, Gaussian(across, 0f, 0.018f));

            // V branches at 0.45 and 0.62 along each arm.
            for (int i = 0; i < 2; i++)
            {
                float start = i == 0 ? 0.45f : 0.62f;
                float t = along - start;
                if (t > 0f && t < 0.14f)
                    a = Mathf.Max(a, Gaussian(across - t * 0.9f, 0f, 0.015f));
            }

            a = Mathf.Max(a, Gaussian(r, 0.25f, 0.018f) * 0.8f);
            return a;
        }

        /// <summary>Wind rune: three spiral arms winding into the centre plus a faint outer circle.</summary>
        private static float CycloneRuneAlpha(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float theta = Mathf.Atan2(v, u);
            float phase = theta * 3f + r * 9f;
            float s = Mathf.Pow((Mathf.Cos(phase) + 1f) * 0.5f, 6f);
            float window = Mathf.Clamp01((r - 0.1f) / 0.15f) * Mathf.Clamp01((0.95f - r) / 0.15f);
            return Mathf.Max(s * window * 0.9f, Gaussian(r, 0.9f, 0.02f) * 0.6f);
        }
    }
}
