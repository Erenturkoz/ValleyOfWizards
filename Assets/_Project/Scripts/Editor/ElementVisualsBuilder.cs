using System;
using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Player;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Placeholder element visuals, generated from code (part of <see cref="FeedbackAssetBuilder"/>):
    /// - status effects (player space, feet at 0) → <see cref="StatusDefinition"/>.Visual
    /// - ground zones (authored at radius 1 m, resized at runtime) → <see cref="ZoneDefinition"/>.Visual
    /// - reaction bursts (spawned at the victim's feet) → <see cref="ReactionDefinition"/>.Visual
    /// - projectile/impact/telegraph visuals for Ice Lance, Shatter, Rain Cloud, Lightning, Wind Blast.
    /// Level feedback and the ultimate spells' visuals live in ProgressionVisualsBuilder.cs.
    /// <see cref="ConfigureScene"/> adds the scene-side <see cref="ZoneVisuals"/> and <see cref="ReactionVisuals"/>.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        private const string ElementPrefabsFolder = PrefabsFolder + "/Elements";
        private const string StarTexturePath = TexturesFolder + "/Star.asset";
        private const string SoftDiscTexturePath = TexturesFolder + "/SoftDisc.asset";
        private const string StarMaterialPath = MaterialsFolder + "/ParticleStar.mat";
        private const string IceShellMaterialPath = MaterialsFolder + "/IceShell.mat";
        private const string IceCrystalMaterialPath = MaterialsFolder + "/IceCrystal.mat";
        private const string EmberDiscMaterialPath = MaterialsFolder + "/EmberDisc.mat";
        private const string FirestormDiscMaterialPath = MaterialsFolder + "/FirestormDisc.mat";
        private const string RainTelegraphMaterialPath = MaterialsFolder + "/RainTelegraph.mat";
        private const string WindTelegraphMaterialPath = MaterialsFolder + "/WindTelegraph.mat";

        private const string SpellsFolder = "Assets/_Project/Spells";
        private const string IceLancePath = SpellsFolder + "/IceLance.asset";
        private const string ShatterPath = SpellsFolder + "/Shatter.asset";
        private const string RainCloudPath = SpellsFolder + "/RainCloud.asset";
        private const string LightningPath = SpellsFolder + "/Lightning.asset";
        private const string WindBlastPath = SpellsFolder + "/WindBlast.asset";

        public const string ElementVisualsObjectName = "ElementVisuals";

        private static readonly Color FrostCore = new(0.88f, 0.97f, 1f);
        private static readonly Color FrostMid = new(0.45f, 0.8f, 1f);
        private static readonly Color FrostEdge = new(0.2f, 0.45f, 0.95f);
        private static readonly Color WaterCore = new(0.6f, 0.85f, 1f);
        private static readonly Color WaterMid = new(0.2f, 0.5f, 1f);
        private static readonly Color WaterEdge = new(0.1f, 0.25f, 0.8f);
        private static readonly Color BoltCore = new(1f, 1f, 0.88f);
        private static readonly Color BoltMid = new(1f, 0.88f, 0.3f);
        private static readonly Color BoltEdge = new(0.6f, 0.45f, 1f);
        private static readonly Color WindCore = new(0.92f, 1f, 0.96f);
        private static readonly Color WindMid = new(0.65f, 0.95f, 0.88f);
        private static readonly Color StarYellow = new(1f, 0.9f, 0.15f);
        private static readonly Color SteamWhite = new(0.92f, 0.95f, 1f);
        private static readonly Color SmokeDark = new(0.2f, 0.17f, 0.15f);

        private struct Mats
        {
            public Material Additive, Smoke, Trail, Shockwave, Star, IceShell, IceCrystal,
                EmberDisc, FirestormDisc, RainTelegraph, WindTelegraph;
        }

        // ------------------------------------------------------------------ entry points

        /// <summary>
        /// Adds the scene objects that show ground zones and reaction bursts. Call while building
        /// a scene (after <see cref="Build"/> so the definitions carry their visuals). Idempotent.
        /// </summary>
        public static void ConfigureScene()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            if (catalog == null)
                Debug.LogWarning("[FeedbackAssetBuilder] Element catalog not found; zone and reaction visuals will show nothing.");

            var go = GameObject.Find(ElementVisualsObjectName);
            if (go == null)
                go = new GameObject(ElementVisualsObjectName);

            var zones = GetOrAdd<ZoneVisuals>(go);
            SetField(zones, "catalog", p => p.objectReferenceValue = catalog);
            var reactions = GetOrAdd<ReactionVisuals>(go);
            SetField(reactions, "catalog", p => p.objectReferenceValue = catalog);
            GetOrAdd<CastVisuals>(go);
            GetOrAdd<DashVisuals>(go);
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        private static void ConfigureStatusVisuals(GameObject playerRoot, Transform graphics, Renderer[] modelRenderers)
        {
            var status = playerRoot.GetComponent<PlayerStatus>();
            if (status == null)
            {
                Debug.LogWarning("[FeedbackAssetBuilder] Player has no PlayerStatus; status visuals skipped.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            var visuals = GetOrAdd<StatusVisuals>(playerRoot);
            SetField(visuals, "status", p => p.objectReferenceValue = status);
            SetField(visuals, "catalog", p => p.objectReferenceValue = catalog);
            SetField(visuals, "anchor", p => p.objectReferenceValue = graphics);
            SetField(visuals, "tintRenderers", p => AssignArray(p, modelRenderers));
        }

        private static void BuildElementVisuals(Material additive, Material smoke, Material trail, Material shockwave,
            Texture2D softDot, Texture2D telegraphTex)
        {
            EnsureFolder(PrefabsFolder, "Elements");

            var star = LoadOrCreateTexture(StarTexturePath, 64, StarAlpha);
            var softDisc = LoadOrCreateRadialTexture(SoftDiscTexturePath, 128,
                r => Mathf.Clamp01((1f - Mathf.Pow(r, 2.5f)) * 0.75f + Gaussian(r, 0.85f, 0.08f) * 0.35f));

            var m = new Mats { Additive = additive, Smoke = smoke, Trail = trail, Shockwave = shockwave };
            m.Star = LoadOrCreateMaterial(StarMaterialPath, ParticlesUnlitShader);
            SetupTransparent(m.Star, additiveBlend: false, star, Color.white);
            m.IceShell = LoadOrCreateMaterial(IceShellMaterialPath, UnlitShader);
            SetupTransparent(m.IceShell, additiveBlend: false, null, new Color(0.72f, 0.92f, 1f, 0.38f));
            m.IceShell.SetFloat("_Cull", (float)CullMode.Back);
            m.IceCrystal = LoadOrCreateMaterial(IceCrystalMaterialPath, UnlitShader);
            SetupTransparent(m.IceCrystal, additiveBlend: false, null, new Color(0.82f, 0.95f, 1f, 0.8f));
            m.EmberDisc = LoadOrCreateMaterial(EmberDiscMaterialPath, UnlitShader);
            SetupTransparent(m.EmberDisc, additiveBlend: true, softDisc, new Color(1f, 0.36f, 0.05f, 0.85f));
            m.FirestormDisc = LoadOrCreateMaterial(FirestormDiscMaterialPath, UnlitShader);
            SetupTransparent(m.FirestormDisc, additiveBlend: true, softDisc, new Color(1f, 0.5f, 0.1f, 1f));
            m.RainTelegraph = LoadOrCreateMaterial(RainTelegraphMaterialPath, UnlitShader);
            SetupTransparent(m.RainTelegraph, additiveBlend: false, telegraphTex, new Color(0.25f, 0.55f, 1f, 0.9f));
            m.WindTelegraph = LoadOrCreateMaterial(WindTelegraphMaterialPath, UnlitShader);
            SetupTransparent(m.WindTelegraph, additiveBlend: false, telegraphTex, new Color(0.75f, 1f, 0.95f, 0.9f));

            // ---- statuses
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            if (catalog == null)
            {
                SpellAssetBuilder.Build();
                catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            }

            AssignStatus(catalog, StatusKind.Burning, SaveElementPrefab(BuildStatusBurning(m)));
            AssignStatus(catalog, StatusKind.Wet, SaveElementPrefab(BuildStatusWet(m)));
            AssignStatus(catalog, StatusKind.Chilled, SaveElementPrefab(BuildStatusChilled(m)));
            AssignStatus(catalog, StatusKind.Frozen, SaveElementPrefab(BuildStatusFrozen(m)));
            AssignStatus(catalog, StatusKind.Stunned, SaveElementPrefab(BuildStatusStunned(m)));

            // ---- zones (kind ids as in SpellAssetBuilder: 1 Burning Ground, 2 Firestorm)
            AssignZone(catalog, 1, SaveElementPrefab(BuildZoneBurningGround(m)));
            AssignZone(catalog, 2, SaveElementPrefab(BuildZoneFirestorm(m)));

            // ---- reactions (ids as in the plan's table)
            AssignReaction(catalog, 1, SaveElementPrefab(BuildReactionShatter(m)));
            AssignReaction(catalog, 2, SaveElementPrefab(BuildReactionMelt(m)));
            AssignReaction(catalog, 3, SaveElementPrefab(BuildReactionFreeze(m)));
            AssignReaction(catalog, 4, SaveElementPrefab(BuildReactionElectrocute(m)));
            AssignReaction(catalog, 5, SaveElementPrefab(BuildReactionSteam(m)));
            AssignReaction(catalog, 6, SaveElementPrefab(BuildReactionFirestorm(m)));

            // ---- spells
            var iceLance = AssetDatabase.LoadAssetAtPath<SpellDefinition>(IceLancePath);
            AssignSpell(iceLance, IceLancePath,
                SavePrefab(BuildIceLanceProjectile(m), PrefabsFolder + "/IceLanceProjectile.prefab"),
                SavePrefab(BuildIceImpact("IceLanceImpact", m, 1f), PrefabsFolder + "/IceLanceImpact.prefab"),
                null);

            var shatter = AssetDatabase.LoadAssetAtPath<SpellDefinition>(ShatterPath);
            AssignSpell(shatter, ShatterPath,
                SavePrefab(BuildShatterProjectile(m), PrefabsFolder + "/ShatterProjectile.prefab"),
                SavePrefab(BuildIceImpact("ShatterImpact", m, 1.6f), PrefabsFolder + "/ShatterImpact.prefab"),
                null);

            var rain = AssetDatabase.LoadAssetAtPath<SpellDefinition>(RainCloudPath);
            float rainRadius = rain != null && rain.Radius > 0f ? rain.Radius : 4f;
            AssignSpell(rain, RainCloudPath, null,
                SavePrefab(BuildRainCloudBurst(m, rainRadius), PrefabsFolder + "/RainCloudBurst.prefab"),
                SavePrefab(BuildGroundTelegraph("RainCloudTelegraph", m.RainTelegraph), PrefabsFolder + "/RainCloudTelegraph.prefab"));

            var lightning = AssetDatabase.LoadAssetAtPath<SpellDefinition>(LightningPath);
            AssignSpell(lightning, LightningPath,
                SavePrefab(BuildLightningProjectile(m), PrefabsFolder + "/LightningProjectile.prefab"),
                SavePrefab(BuildLightningImpact(m), PrefabsFolder + "/LightningImpact.prefab"),
                null);

            var wind = AssetDatabase.LoadAssetAtPath<SpellDefinition>(WindBlastPath);
            float windRadius = wind != null && wind.Radius > 0f ? wind.Radius : 3.5f;
            AssignSpell(wind, WindBlastPath, null,
                SavePrefab(BuildWindBlastBurst(m, windRadius), PrefabsFolder + "/WindBlastBurst.prefab"),
                SavePrefab(BuildGroundTelegraph("WindBlastTelegraph", m.WindTelegraph), PrefabsFolder + "/WindBlastTelegraph.prefab"));

            // ---- level feedback and ultimate spells (ProgressionVisualsBuilder.cs)
            BuildProgressionVisuals(m, telegraphTex);
            BuildSkillTreeSpellVisuals(m);
        }

        // Reuse the existing effect recipes, including their pooling/radius wiring.
        // Only their palette and the baked area radius differ; no new VFX systems.
        private static void BuildSkillTreeSpellVisuals(Mats m)
        {
            AssignVariant("Spark", new Color(1f, 0.7f, 0.3f),
                BuildFireBoltProjectile(m.Additive, m.Trail), BuildFireBoltImpact(m.Additive, K.Smoke), null);
            AssignVariant("LavaPool", new Color(1f, 0.3f, 0.15f), null,
                BuildBlastExplosion(m.Additive, m.Shockwave, 4f), BuildGroundTelegraph("LavaTelegraph", m.RainTelegraph));
            AssignVariant("Blizzard", new Color(0.65f, 0.9f, 1f), null,
                BuildRainCloudBurst(m, 5f), BuildGroundTelegraph("BlizzardTelegraph", m.RainTelegraph));
            AssignVariant("IceShards", new Color(0.55f, 0.8f, 1f),
                BuildShatterProjectile(m), BuildIceImpact("IceShardsImpact", m, 1f), null);
            AssignVariant("Tornado", new Color(0.5f, 1f, 0.7f), null,
                BuildWindBlastBurst(m, 4f), BuildGroundTelegraph("TornadoTelegraph", m.WindTelegraph));
            AssignVariant("StaticRain", new Color(1f, 0.85f, 0.4f), null,
                BuildRainCloudBurst(m, 4f), BuildGroundTelegraph("StaticRainTelegraph", m.RainTelegraph));
        }

        private static void AssignVariant(string name, Color tint, GameObject projectile, GameObject impact, GameObject telegraph)
        {
            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellsFolder + "/" + name + ".asset");
            AssignSpell(spell, SpellsFolder + "/" + name + ".asset",
                SaveTintedVariant(projectile, name + "Projectile", tint),
                SaveTintedVariant(impact, name + "Impact", tint),
                SaveTintedVariant(telegraph, name + "Telegraph", tint));
        }

        private static GameObject SaveTintedVariant(GameObject root, string name, Color tint)
        {
            if (root == null) return null;
            root.name = name;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null) continue;
                    string path = MaterialsFolder + "/" + name + "_" + source.name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(source);
                        AssetDatabase.CreateAsset(material, path);
                    }
                    else material.CopyPropertiesFromMaterial(source);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", source.GetColor("_BaseColor") * tint);
                    EditorUtility.SetDirty(material);
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
            }
            return SavePrefab(root, PrefabsFolder + "/" + name + ".prefab");
        }

        // ------------------------------------------------------------------ statuses (player space)

        /// <summary>Orange flames licking up the body plus rising embers.</summary>
        private static GameObject BuildStatusBurning(Mats m)
        {
            var root = new GameObject("StatusBurning");
            var flames = Loop("Flames", root.transform, K.Tongue, 22f, new Vector2(0.4f, 0.65f),
                new Vector2(0.2f, 0.5f), new Vector2(0.55f, 0.85f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: true, sizeFrom: 1f, sizeTo: 0.2f, gravity: -0.35f);
            Ellipsoid(flames, new Vector3(0.45f, 0.8f, 0.45f), new Vector3(0f, 0.95f, 0f));
            var embers = Loop("Embers", root.transform, m.Additive, 10f, new Vector2(0.6f, 1f),
                new Vector2(0.5f, 1.5f), new Vector2(0.05f, 0.1f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: true, gravity: -0.4f);
            Ellipsoid(embers, new Vector3(0.4f, 0.8f, 0.4f), new Vector3(0f, 1f, 0f));
            SetupPooled(root, 1f);
            return root;
        }

        /// <summary>Blue drops running off the body and dripping to the ground.</summary>
        private static GameObject BuildStatusWet(Mats m)
        {
            var root = new GameObject("StatusWet");
            var drips = Loop("Drips", root.transform, m.Smoke, 16f, new Vector2(0.45f, 0.75f),
                new Vector2(0f, 0.1f), new Vector2(0.07f, 0.12f), Gradient2(WaterMid, WaterEdge, 0.95f, 0.6f),
                worldSpace: true, sizeFrom: 1f, sizeTo: 0.8f, gravity: 1f);
            Ellipsoid(drips, new Vector3(0.45f, 0.75f, 0.45f), new Vector3(0f, 1.1f, 0f));
            Stretch(drips, 1.5f, 0.08f);
            var sheen = Loop("Sheen", root.transform, m.Additive, 6f, new Vector2(0.4f, 0.7f),
                new Vector2(0f, 0.05f), new Vector2(0.1f, 0.16f), Gradient2(WaterCore, WaterMid, 0.9f, 0f),
                worldSpace: false, sizeFrom: 0.5f, sizeTo: 1f);
            Ellipsoid(sheen, new Vector3(0.42f, 0.85f, 0.42f), new Vector3(0f, 1f, 0f));
            SetupPooled(root, 1f);
            return root;
        }

        /// <summary>Cold mist sinking around the legs (the model tint comes from StatusVisuals).</summary>
        private static GameObject BuildStatusChilled(Mats m)
        {
            var root = new GameObject("StatusChilled");
            var mist = Loop("FrostMist", root.transform, K.Mist, 10f, new Vector2(0.8f, 1.2f),
                new Vector2(0.05f, 0.2f), new Vector2(0.22f, 0.38f), Gradient2(FrostCore, FrostMid, 0.55f, 0f),
                worldSpace: true, sizeFrom: 0.6f, sizeTo: 1.3f, gravity: 0.03f);
            Ellipsoid(mist, new Vector3(0.45f, 0.5f, 0.45f), new Vector3(0f, 0.6f, 0f));
            var flakes = Loop("Snowflakes", root.transform, K.Glint, 6f, new Vector2(0.6f, 0.9f),
                new Vector2(0f, 0.1f), new Vector2(0.1f, 0.18f), Gradient2(Color.white, FrostCore, 1f, 0f),
                worldSpace: true, gravity: 0.15f);
            Ellipsoid(flakes, new Vector3(0.45f, 0.85f, 0.45f), new Vector3(0f, 1.1f, 0f));
            SetupPooled(root, 1.2f);
            return root;
        }

        /// <summary>Translucent ice shell over the body, ice crystals, cold mist and a freeze-on puff.</summary>
        private static GameObject BuildStatusFrozen(Mats m)
        {
            var root = new GameObject("StatusFrozen");
            var shell = CreateMesh(PrimitiveType.Capsule, "IceShell", root.transform, new Vector3(0f, 1f, 0f),
                Quaternion.identity, new Vector3(1.02f, 1.08f, 1.02f), m.IceShell);

            var crystals = new GameObject("Crystals").transform;
            crystals.SetParent(root.transform, false);
            var renderers = new Renderer[7];
            renderers[0] = shell;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f + (i % 2 == 0 ? 0f : 15f);
                bool low = i % 2 == 0;
                var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var pos = dir * 0.42f + Vector3.up * (low ? 0.3f : 1.45f);
                var rot = Quaternion.LookRotation(dir) * Quaternion.Euler(low ? 35f : 55f, 0f, 0f);
                var size = low ? new Vector3(0.2f, 0.75f, 0.2f) : new Vector3(0.14f, 0.5f, 0.14f);
                renderers[i + 1] = CreateMesh(PrimitiveType.Cube, "Crystal" + i, crystals, pos, rot, size, m.IceCrystal);
            }

            var mist = Loop("Mist", root.transform, K.Mist, 10f, new Vector2(0.8f, 1.2f),
                new Vector2(0.05f, 0.2f), new Vector2(0.3f, 0.5f), Gradient2(FrostCore, FrostMid, 0.5f, 0f),
                worldSpace: true, sizeFrom: 0.6f, sizeTo: 1.3f);
            Ellipsoid(mist, new Vector3(0.5f, 0.9f, 0.5f), new Vector3(0f, 1f, 0f));

            var puff = Burst("FreezePuff", root.transform, m.Additive, 18, new Vector2(0.25f, 0.45f),
                new Vector2(2f, 4f), new Vector2(0.08f, 0.16f), Gradient2(Color.white, FrostMid, 1f, 0f));
            puff.transform.localPosition = new Vector3(0f, 1f, 0f);
            Stretch(puff, 1f, 0.05f);

            SetupPooled(root, 0.8f, renderers);
            return root;
        }

        /// <summary>Three yellow stars circling above the head.</summary>
        private static GameObject BuildStatusStunned(Mats m)
        {
            var root = new GameObject("StatusStunned");
            var orbit = new GameObject("Orbit");
            orbit.transform.SetParent(root.transform, false);
            orbit.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            var spinner = orbit.AddComponent<Spinner>();
            SetField(spinner, "degreesPerSecond", p => p.floatValue = 240f);

            for (int i = 0; i < 3; i++)
            {
                // One constant star per system, re-emitted in place each loop (Local space, so it
                // turns with the orbit).
                var s = CreateSystem("Star" + i, orbit.transform, m.Star);
                float a = i * Mathf.PI * 2f / 3f;
                s.transform.localPosition = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.38f;
                var main = s.main;
                main.loop = true;
                main.duration = 0.5f;
                main.startLifetime = 0.52f;
                main.startSpeed = 0f;
                main.startSize = 0.3f;
                main.startColor = StarYellow;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 2;
                SetBurst(s, 1);
                main.maxParticles = 2;
                var shape = s.shape;
                shape.enabled = false;
            }

            var sparkle = Loop("Sparkle", orbit.transform, K.Glint, 10f, new Vector2(0.3f, 0.5f),
                new Vector2(0.1f, 0.3f), new Vector2(0.12f, 0.2f), Gradient2(Color.white, StarYellow, 1f, 0f),
                worldSpace: false);
            var sparkleShape = sparkle.shape;
            sparkleShape.shapeType = ParticleSystemShapeType.Sphere;
            sparkleShape.radius = 0.4f;
            sparkleShape.radiusThickness = 0f;

            SetupPooled(root, 0.6f);
            return root;
        }

        // ------------------------------------------------------------------ zones (radius 1 m)

        /// <summary>Glowing ember disc with low flames and a little smoke.</summary>
        private static GameObject BuildZoneBurningGround(Mats m)
        {
            var root = new GameObject("ZoneBurningGround");
            var disc = CreateGroundDisc(root.transform, m.EmberDisc, out var discRenderer);

            var embers = Loop("Embers", root.transform, m.Additive, 14f, new Vector2(0.6f, 1.1f),
                new Vector2(0.3f, 1f), new Vector2(0.06f, 0.14f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: true, gravity: -0.1f);
            FlatCone(embers, 0.9f, 5f);
            var flames = Loop("Flames", root.transform, K.Tongue, 6f, new Vector2(0.4f, 0.6f),
                new Vector2(0.5f, 1f), new Vector2(0.6f, 0.9f), Gradient3(FireCore, FireMid, FireEdge, 0.9f, 0f),
                worldSpace: true, sizeFrom: 1f, sizeTo: 0.2f);
            FlatCone(flames, 0.85f, 0f);
            var smoke = Loop("Smoke", root.transform, K.Smoke, 1.2f, new Vector2(1.5f, 2f),
                new Vector2(0.4f, 0.8f), new Vector2(0.8f, 1.4f), Gradient2(SmokeDark, SmokeDark, 0.35f, 0f),
                worldSpace: true, sizeFrom: 0.6f, sizeTo: 1.2f);
            FlatCone(smoke, 0.7f, 10f);

            SetupPooled(root, 2.1f, new Renderer[] { discRenderer }, new[] { disc },
                new[] { embers, flames, smoke });  // fade covers the longest smoke particle (2 s)
            return root;
        }

        /// <summary>Brighter disc plus a rotating flame column whose width follows the radius.</summary>
        private static GameObject BuildZoneFirestorm(Mats m)
        {
            var root = new GameObject("ZoneFirestorm");
            var disc = CreateGroundDisc(root.transform, m.FirestormDisc, out var discRenderer);

            var column = new GameObject("Column");
            column.transform.SetParent(root.transform, false);
            var spinner = column.AddComponent<Spinner>();
            SetField(spinner, "degreesPerSecond", p => p.floatValue = 220f);

            // Local space under the spinner: the flames turn with the column, a fire tornado.
            var outer = Loop("OuterFlames", column.transform, K.Fire, 8f, new Vector2(0.7f, 0.9f),
                new Vector2(3f, 5f), new Vector2(0.9f, 1.6f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: false, sizeFrom: 1f, sizeTo: 0.3f, gravity: -0.3f);
            FlatCone(outer, 0.55f, 0f);
            var core = Loop("CoreFlames", column.transform, K.Fire, 3f, new Vector2(0.6f, 0.8f),
                new Vector2(4f, 6f), new Vector2(0.6f, 1f), Gradient2(Color.white, FireCore, 1f, 0f),
                worldSpace: false, sizeFrom: 1f, sizeTo: 0.2f);
            FlatCone(core, 0.2f, 0f);
            var embers = Loop("Embers", column.transform, m.Additive, 6f, new Vector2(0.8f, 1.3f),
                new Vector2(2f, 5f), new Vector2(0.06f, 0.12f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f),
                worldSpace: false, gravity: -0.2f);
            FlatCone(embers, 0.9f, 15f);
            var smoke = Loop("Smoke", root.transform, K.Smoke, 1f, new Vector2(1.6f, 2.2f),
                new Vector2(1.5f, 2.5f), new Vector2(1.5f, 2.5f), Gradient2(SmokeDark, SmokeDark, 0.4f, 0f),
                worldSpace: true, sizeFrom: 0.6f, sizeTo: 1.3f);
            FlatCone(smoke, 0.6f, 10f);

            SetupPooled(root, 2.3f, new Renderer[] { discRenderer }, new[] { disc },
                new[] { outer, core, embers, smoke });  // fade covers the longest smoke particle (2.2 s)
            return root;
        }

        // ------------------------------------------------------------------ reactions (victim feet)

        /// <summary>Parçalanma: big ice explosion — flash, flying shards, chunks, cyan shockwave.</summary>
        private static GameObject BuildReactionShatter(Mats m)
        {
            var root = new GameObject("ReactionShatter");
            var c = Center(root.transform, 1f);
            ColoredFlash(c, m.Additive, 2.8f, Color.white, FrostMid);
            var shards = Burst("Shards", c, m.Additive, 40, new Vector2(0.4f, 0.8f), new Vector2(8f, 14f),
                new Vector2(0.12f, 0.25f), Gradient3(Color.white, FrostCore, FrostEdge, 1f, 0f), gravity: 1.2f);
            Stretch(shards, 1.2f, 0.04f);
            Burst("Chunks", c, m.Additive, 12, new Vector2(0.5f, 0.9f), new Vector2(4f, 8f),
                new Vector2(0.25f, 0.45f), Gradient2(FrostCore, FrostMid, 1f, 0f), gravity: 1.5f);
            Ring(root.transform, m.Shockwave, 6f, 0.35f, FrostCore, FrostMid, 0.2f, 1f);
            SetupPooled(root, 1.2f);
            return root;
        }

        /// <summary>Erime: orange flash, white steam rising, water droplets falling.</summary>
        private static GameObject BuildReactionMelt(Mats m)
        {
            var root = new GameObject("ReactionMelt");
            var c = Center(root.transform, 1f);
            ColoredFlash(c, m.Additive, 2f, FireCore, FireMid);
            Burst("Steam", c, K.Smoke, 14, new Vector2(0.8f, 1.3f), new Vector2(0.8f, 2f),
                new Vector2(0.6f, 1.2f), Gradient2(SteamWhite, SteamWhite, 0.8f, 0f), sizeFrom: 0.6f, sizeTo: 1.5f, gravity: -0.3f);
            var drops = Burst("Droplets", c, m.Smoke, 20, new Vector2(0.4f, 0.7f), new Vector2(2f, 5f),
                new Vector2(0.06f, 0.11f), Gradient2(WaterMid, WaterEdge, 1f, 0.4f), sizeFrom: 1f, sizeTo: 0.8f, gravity: 1.5f);
            Stretch(drops, 1.4f, 0.06f);
            Burst("Embers", c, m.Additive, 12, new Vector2(0.3f, 0.6f), new Vector2(3f, 6f),
                new Vector2(0.06f, 0.12f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f), gravity: 0.6f);
            SetupPooled(root, 1.4f);
            return root;
        }

        /// <summary>Dondurma: frost collapses inward, then crystals pop out — an implosion.</summary>
        private static GameObject BuildReactionFreeze(Mats m)
        {
            var root = new GameObject("ReactionFreeze");
            var c = Center(root.transform, 1f);
            Ring(root.transform, m.Shockwave, 5f, 0.35f, FrostCore, FrostMid, 1f, 0.15f);
            var converge = Burst("Converge", c, m.Additive, 30, new Vector2(0.3f, 0.33f), new Vector2(-4f, -3.5f),
                new Vector2(0.1f, 0.18f), Gradient2(FrostMid, Color.white, 0.4f, 1f), sizeFrom: 1f, sizeTo: 0.4f);
            SetSphereShape(converge, 1.3f);
            Stretch(converge, 1f, 0.05f);
            var pop = Burst("CrystalPop", c, K.Glint, 0, new Vector2(0.3f, 0.5f), new Vector2(3f, 6f),
                new Vector2(0.2f, 0.36f), Gradient3(Color.white, FrostCore, FrostEdge, 1f, 0f), gravity: 0.6f);
            SetBursts(pop, (0.3f, 18));
            var flash = ColoredFlash(c, m.Additive, 2.2f, Color.white, FrostMid);
            SetBursts(flash, (0.3f, 1));
            SetupPooled(root, 1.2f);
            return root;
        }

        /// <summary>Elektrik Çarpması: crackling yellow/violet arcs in three quick bursts.</summary>
        private static GameObject BuildReactionElectrocute(Mats m)
        {
            var root = new GameObject("ReactionElectrocute");
            var c = Center(root.transform, 1f);
            var flash = ColoredFlash(c, m.Additive, 2.2f, BoltCore, BoltMid);
            SetBursts(flash, (0f, 1), (0.15f, 1));
            var arcs = Burst("Arcs", c, m.Additive, 0, new Vector2(0.12f, 0.25f), new Vector2(10f, 18f),
                new Vector2(0.04f, 0.08f), Gradient3(BoltCore, BoltMid, BoltEdge, 1f, 0f), sizeFrom: 1f, sizeTo: 0.6f);
            SetBursts(arcs, (0f, 12), (0.1f, 10), (0.2f, 10));
            Stretch(arcs, 3f, 0.05f);
            AddNoise(arcs, 3f, 4f);
            var sparks = Burst("Sparks", c, m.Additive, 16, new Vector2(0.3f, 0.6f), new Vector2(3f, 7f),
                new Vector2(0.05f, 0.1f), Gradient2(BoltCore, BoltMid, 1f, 0f), gravity: 1f);
            Stretch(sparks, 1f, 0.04f);
            var forks = Burst("Forks", c, K.Bolt, 0, new Vector2(0.12f, 0.2f), Vector2.zero,
                new Vector2(1.1f, 1.7f), Gradient2(BoltCore, BoltMid, 1f, 0f), sizeFrom: 1f, sizeTo: 0.8f);
            SetBursts(forks, (0f, 3), (0.12f, 3), (0.24f, 3));
            SetSphereShape(forks, 0.35f);
            SetupPooled(root, 1f);
            return root;
        }

        /// <summary>Buhar Patlaması: white flash, large steam cloud, 3 m shockwave, droplets.</summary>
        private static GameObject BuildReactionSteam(Mats m)
        {
            var root = new GameObject("ReactionSteam");
            var c = Center(root.transform, 1.8f);
            ColoredFlash(c, m.Additive, 3f, Color.white, WaterCore);
            var cloud = Burst("SteamCloud", c, K.Smoke, 24, new Vector2(0.9f, 1.4f), new Vector2(2f, 5f),
                new Vector2(1.2f, 2.2f), Gradient2(SteamWhite, SteamWhite, 0.85f, 0f), sizeFrom: 0.5f, sizeTo: 1.4f, gravity: -0.1f);
            SetSphereShape(cloud, 0.5f);
            AddDrag(cloud, 3f);
            Ring(root.transform, m.Shockwave, 6f, 0.4f, Color.white, WaterCore, 0.2f, 1f);
            var drops = Burst("Droplets", c, m.Smoke, 24, new Vector2(0.4f, 0.8f), new Vector2(4f, 8f),
                new Vector2(0.06f, 0.11f), Gradient2(WaterMid, WaterEdge, 1f, 0.4f), sizeFrom: 1f, sizeTo: 0.8f, gravity: 1.5f);
            Stretch(drops, 1.4f, 0.05f);
            SetupPooled(root, 1.5f);
            return root;
        }

        /// <summary>Alev Fırtınası: a flare of fire thrown upward and wind streaks whipping outward.</summary>
        private static GameObject BuildReactionFirestorm(Mats m)
        {
            var root = new GameObject("ReactionFirestorm");
            var c = Center(root.transform, 0.3f);
            ColoredFlash(c, m.Additive, 3.5f, FireCore, FireMid);
            Ring(root.transform, m.Shockwave, 8f, 0.45f, FireCore, FireMid, 0.2f, 1f);
            var flare = Burst("Flare", c, K.Fire, 40, new Vector2(0.5f, 0.9f), new Vector2(4f, 9f),
                new Vector2(0.7f, 1.2f), Gradient3(FireCore, FireMid, FireEdge, 1f, 0f), sizeFrom: 1f, sizeTo: 0.3f, gravity: -0.2f);
            var flareShape = flare.shape;
            flareShape.shapeType = ParticleSystemShapeType.Cone;
            flareShape.angle = 30f;
            flareShape.radius = 0.5f;
            flare.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var wind = Burst("WindStreaks", c, m.Additive, 24, new Vector2(0.25f, 0.4f), new Vector2(6f, 10f),
                new Vector2(0.08f, 0.14f), Gradient2(WindCore, WindMid, 0.9f, 0f), sizeFrom: 1f, sizeTo: 0.5f);
            FlatCircle(wind, 0.5f);
            Stretch(wind, 2.5f, 0.05f);
            SetupPooled(root, 1.4f);
            return root;
        }

        // ------------------------------------------------------------------ spells

        /// <summary>Pale-blue ice shard with a frost trail. +Z is the flight direction.</summary>
        private static GameObject BuildIceLanceProjectile(Mats m)
        {
            var root = new GameObject("IceLanceProjectile");
            CreateMesh(PrimitiveType.Cube, "Shard", root.transform, Vector3.zero,
                Quaternion.Euler(0f, 0f, 45f), new Vector3(0.12f, 0.12f, 0.75f), m.IceCrystal);
            var core = Loop("Core", root.transform, m.Additive, 50f, new Vector2(0.1f, 0.12f),
                Vector2.zero, new Vector2(0.45f, 0.45f), Gradient2(FrostCore, FrostMid, 0.9f, 0f),
                worldSpace: false, sizeFrom: 1f, sizeTo: 0.6f);
            DisableShape(core);
            var frost = Loop("Frost", root.transform, K.Glint, 0f, new Vector2(0.25f, 0.45f),
                new Vector2(0f, 0.4f), new Vector2(0.12f, 0.26f), Gradient2(Color.white, FrostMid, 1f, 0f),
                worldSpace: true, gravity: 0.2f);
            RateOverDistance(frost, 20f, 120);
            AddTrail(root, m.Trail, 0.15f, 0.2f, FrostCore, FrostMid);
            return root;
        }

        /// <summary>Chunky spinning ice cluster that drills forward.</summary>
        private static GameObject BuildShatterProjectile(Mats m)
        {
            var root = new GameObject("ShatterProjectile");
            var cluster = new GameObject("Cluster");
            cluster.transform.SetParent(root.transform, false);
            cluster.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // local Y = flight axis
            var spinner = cluster.AddComponent<Spinner>();
            SetField(spinner, "degreesPerSecond", p => p.floatValue = 540f);
            for (int i = 0; i < 3; i++)
            {
                var rot = Quaternion.Euler(0f, i * 120f, 0f) * Quaternion.Euler(25f, 0f, 0f);
                CreateMesh(PrimitiveType.Cube, "Shard" + i, cluster.transform, rot * new Vector3(0f, 0f, 0.08f),
                    rot, new Vector3(0.18f, 0.6f, 0.18f), m.IceCrystal);
            }
            var core = Loop("Core", root.transform, m.Additive, 50f, new Vector2(0.1f, 0.12f),
                Vector2.zero, new Vector2(0.9f, 0.9f), Gradient2(FrostCore, FrostMid, 0.7f, 0f),
                worldSpace: false, sizeFrom: 1f, sizeTo: 0.6f);
            DisableShape(core);
            var snow = Loop("Snow", root.transform, m.Additive, 0f, new Vector2(0.3f, 0.5f),
                new Vector2(0.2f, 0.8f), new Vector2(0.08f, 0.16f), Gradient2(Color.white, FrostCore, 1f, 0f),
                worldSpace: true, gravity: 0.3f);
            SetSphereShape(snow, 0.25f);
            RateOverDistance(snow, 15f, 100);
            AddTrail(root, m.Trail, 0.2f, 0.45f, Color.white, FrostMid);
            return root;
        }

        /// <summary>Ice impact; <paramref name="scale"/> 1 for Ice Lance, larger for Shatter.</summary>
        private static GameObject BuildIceImpact(string name, Mats m, float scale)
        {
            var root = new GameObject(name);
            ColoredFlash(root.transform, m.Additive, 1.2f * scale, Color.white, FrostMid);
            var shards = Burst("Shards", root.transform, m.Additive, Mathf.RoundToInt(18 * scale), new Vector2(0.3f, 0.6f),
                new Vector2(3f * scale, 7f * scale), new Vector2(0.08f, 0.18f * scale),
                Gradient3(Color.white, FrostCore, FrostEdge, 1f, 0f), gravity: 1f);
            Stretch(shards, 1f, 0.04f);
            Burst("Mist", root.transform, K.Mist, 5, new Vector2(0.5f, 0.8f), new Vector2(0.3f, 0.8f),
                new Vector2(0.4f * scale, 0.7f * scale), Gradient2(FrostCore, FrostMid, 0.5f, 0f), sizeFrom: 0.6f, sizeTo: 1.3f);
            if (scale > 1.2f)
                Ring(root.transform, m.Shockwave, 1.6f * scale, 0.3f, FrostCore, FrostMid, 0.2f, 1f);
            return root;
        }

        /// <summary>Thin bright bolt with crackling sparks and a jagged trail.</summary>
        private static GameObject BuildLightningProjectile(Mats m)
        {
            var root = new GameObject("LightningProjectile");
            var core = Loop("Core", root.transform, m.Additive, 80f, new Vector2(0.06f, 0.08f),
                Vector2.zero, new Vector2(0.5f, 0.5f), Gradient2(BoltCore, BoltMid, 1f, 0f),
                worldSpace: false, sizeFrom: 1f, sizeTo: 0.5f);
            DisableShape(core);
            var crackle = Loop("Crackle", root.transform, m.Additive, 40f, new Vector2(0.06f, 0.12f),
                new Vector2(1f, 3f), new Vector2(0.03f, 0.06f), Gradient3(BoltCore, BoltMid, BoltEdge, 1f, 0f),
                worldSpace: false);
            Stretch(crackle, 2f, 0.05f);
            var arcs = Loop("Arcs", root.transform, m.Additive, 0f, new Vector2(0.1f, 0.18f),
                new Vector2(0.5f, 1.5f), new Vector2(0.04f, 0.08f), Gradient3(BoltCore, BoltMid, BoltEdge, 1f, 0f),
                worldSpace: true);
            RateOverDistance(arcs, 12f, 120);
            AddNoise(arcs, 2f, 3f);
            var forks = Loop("Forks", root.transform, K.Bolt, 16f, new Vector2(0.07f, 0.12f),
                Vector2.zero, new Vector2(0.7f, 1.1f), Gradient2(BoltCore, BoltMid, 1f, 0f),
                worldSpace: false, sizeFrom: 1f, sizeTo: 0.7f);
            DisableShape(forks);
            AddTrail(root, m.Trail, 0.12f, 0.12f, BoltCore, BoltEdge);
            return root;
        }

        private static GameObject BuildLightningImpact(Mats m)
        {
            var root = new GameObject("LightningImpact");
            var flash = ColoredFlash(root.transform, m.Additive, 1.6f, BoltCore, BoltMid);
            SetBursts(flash, (0f, 1), (0.08f, 1));
            var arcs = Burst("Arcs", root.transform, m.Additive, 0, new Vector2(0.1f, 0.2f), new Vector2(8f, 14f),
                new Vector2(0.04f, 0.07f), Gradient3(BoltCore, BoltMid, BoltEdge, 1f, 0f));
            SetBursts(arcs, (0f, 16), (0.08f, 10));
            Stretch(arcs, 2.5f, 0.05f);
            AddNoise(arcs, 3f, 4f);
            var forks = Burst("Forks", root.transform, K.Bolt, 0, new Vector2(0.1f, 0.18f), Vector2.zero,
                new Vector2(1f, 1.6f), Gradient2(BoltCore, BoltMid, 1f, 0f), sizeFrom: 1f, sizeTo: 0.8f);
            SetBursts(forks, (0f, 3), (0.08f, 2));
            SetSphereShape(forks, 0.25f);
            var sparks = Burst("Sparks", root.transform, m.Additive, 12, new Vector2(0.25f, 0.5f), new Vector2(3f, 6f),
                new Vector2(0.05f, 0.1f), Gradient2(BoltCore, BoltMid, 1f, 0f), gravity: 1f);
            Stretch(sparks, 1f, 0.04f);
            return root;
        }

        /// <summary>
        /// Ground ring authored for radius 1 m (2 × 2 m quad); SpellWorld scales the root on X/Z
        /// by the spell radius. Static mesh only, so non-uniform scale is safe.
        /// </summary>
        private static GameObject BuildGroundTelegraph(string name, Material material)
        {
            var root = new GameObject(name);
            CreateMesh(PrimitiveType.Quad, "Ring", root.transform, new Vector3(0f, 0.03f, 0f),
                Quaternion.Euler(90f, 0f, 0f), new Vector3(2f, 2f, 1f), material);
            return root;
        }

        /// <summary>
        /// Rain cloud sized for the spell radius at build time (unscaled prefab, ≤ 1.9 s because
        /// SpellWorld destroys impacts after 2 s): a grey cloud, a shower and splashes on the ground.
        /// </summary>
        private static GameObject BuildRainCloudBurst(Mats m, float radius)
        {
            var root = new GameObject("RainCloudBurst");
            const float cloudHeight = 4.5f;

            var cloud = Burst("Cloud", root.transform, K.Smoke, 16, new Vector2(1.6f, 1.8f), new Vector2(0.1f, 0.3f),
                new Vector2(1.8f, 2.8f), GradientFadeInOut(new Color(0.55f, 0.6f, 0.7f), new Color(0.4f, 0.45f, 0.55f), 0.85f),
                sizeFrom: 0.8f, sizeTo: 1.1f);
            cloud.transform.localPosition = new Vector3(0f, cloudHeight, 0f);
            Ellipsoid(cloud, new Vector3(radius * 0.8f, 0.4f, radius * 0.8f), Vector3.zero);

            var rain = Emitting("Rain", root.transform, m.Smoke, 1.2f, 170f, new Vector2(0.4f, 0.45f),
                new Vector2(9f, 11f), new Vector2(0.04f, 0.06f), Gradient2(WaterCore, WaterMid, 0.85f, 0.6f));
            rain.transform.localPosition = new Vector3(0f, cloudHeight - 0.3f, 0f);
            FlatCone(rain, radius * 0.9f, 0f);
            rain.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // cone axis straight down
            Stretch(rain, 2f, 0.06f);
            var rainMain = rain.main;
            rainMain.startDelay = 0.2f;

            var splash = Emitting("Splashes", root.transform, m.Additive, 1f, 70f, new Vector2(0.2f, 0.3f),
                new Vector2(1f, 2f), new Vector2(0.07f, 0.1f), Gradient2(WaterCore, WaterMid, 0.9f, 0f));
            FlatCone(splash, radius * 0.9f, 25f);
            splash.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var splashMain = splash.main;
            splashMain.startDelay = 0.6f;
            splashMain.gravityModifier = 0.5f;

            var wave = Ring(root.transform, m.Shockwave, radius * 2f, 0.4f, WaterCore, WaterMid, 0.3f, 1f);
            SetBursts(wave, (0.6f, 1));
            return root;
        }

        /// <summary>Wind gust sized for the spell radius at build time (unscaled prefab, &lt; 1 s).</summary>
        private static GameObject BuildWindBlastBurst(Mats m, float radius)
        {
            var root = new GameObject("WindBlastBurst");
            Ring(root.transform, m.Shockwave, radius * 2f, 0.35f, WindCore, WindMid, 0.3f, 1f);
            var twirl = Burst("Twirl", root.transform, K.Twirl, 0, new Vector2(0.4f, 0.4f), Vector2.zero,
                new Vector2(radius * 1.5f, radius * 1.5f), Gradient2(Color.white, WindMid, 1f, 0f), sizeFrom: 0.5f, sizeTo: 1f);
            SetBursts(twirl, (0f, 3));
            DisableShape(twirl);
            var twirlSpin = twirl.rotationOverLifetime;
            twirlSpin.enabled = true;
            twirlSpin.z = new ParticleSystem.MinMaxCurve(-6f, -4f);
            twirl.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            twirl.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var streaks = Burst("Streaks", root.transform, m.Additive, 36, new Vector2(0.25f, 0.35f),
                new Vector2(radius * 2.3f, radius * 3.4f), new Vector2(0.08f, 0.14f), Gradient2(WindCore, WindMid, 0.75f, 0f),
                sizeFrom: 1f, sizeTo: 0.5f);
            FlatCircle(streaks, 0.3f);
            streaks.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            Stretch(streaks, 3f, 0.05f);
            var dust = Burst("Dust", root.transform, K.Smoke, 16, new Vector2(0.5f, 0.8f),
                new Vector2(radius * 0.9f, radius * 1.4f), new Vector2(0.6f, 1f),
                Gradient2(new Color(0.75f, 0.7f, 0.6f), new Color(0.6f, 0.55f, 0.48f), 0.45f, 0f), sizeFrom: 0.6f, sizeTo: 1.4f);
            FlatCircle(dust, radius * 0.4f);
            dust.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            AddDrag(dust, 2f);
            return root;
        }

        // ------------------------------------------------------------------ building blocks

        private static Transform Center(Transform parent, float height)
        {
            var center = new GameObject("Center").transform;
            center.SetParent(parent, false);
            center.localPosition = new Vector3(0f, height, 0f);
            return center;
        }

        /// <summary>Flat glowing disc of radius 1 m under an unrotated root that can be scaled on X/Z.</summary>
        private static Transform CreateGroundDisc(Transform parent, Material material, out Renderer renderer)
        {
            var discRoot = new GameObject("Disc").transform;
            discRoot.SetParent(parent, false);
            renderer = CreateMesh(PrimitiveType.Quad, "Quad", discRoot, new Vector3(0f, 0.04f, 0f),
                Quaternion.Euler(90f, 0f, 0f), new Vector3(2f, 2f, 1f), material);
            return discRoot;
        }

        private static MeshRenderer CreateMesh(PrimitiveType type, string name, Transform parent, Vector3 position,
            Quaternion rotation, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static ParticleSystem Burst(string name, Transform parent, Material material, int count,
            Vector2 life, Vector2 speed, Vector2 size, Gradient color,
            float sizeFrom = 1f, float sizeTo = 0f, float gravity = 0f)
        {
            var ps = CreateSystem(name, parent, material);
            var main = ps.main;
            ConfigureBurstMain(ref main, life.x, life.y, speed.x, speed.y, size.x, size.y);
            main.gravityModifier = gravity;
            if (count > 0)
                SetBurst(ps, count);
            SetSphereShape(ps, 0.1f);
            SetColorOverLifetime(ps, color);
            SetSizeOverLifetime(ps, sizeFrom, sizeTo);
            return ps;
        }

        /// <summary>Non-looping system that emits at <paramref name="rate"/> for <paramref name="duration"/> seconds.</summary>
        private static ParticleSystem Emitting(string name, Transform parent, Material material, float duration, float rate,
            Vector2 life, Vector2 speed, Vector2 size, Gradient color)
        {
            var ps = CreateSystem(name, parent, material);
            var main = ps.main;
            ConfigureBurstMain(ref main, life.x, life.y, speed.x, speed.y, size.x, size.y);
            main.duration = duration;
            main.maxParticles = Mathf.CeilToInt(rate * life.y * 1.2f) + 8;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;
            SetSphereShape(ps, 0.1f);
            SetColorOverLifetime(ps, color);
            SetSizeOverLifetime(ps, 1f, 1f);
            return ps;
        }

        private static ParticleSystem Loop(string name, Transform parent, Material material, float rate,
            Vector2 life, Vector2 speed, Vector2 size, Gradient color, bool worldSpace,
            float sizeFrom = 1f, float sizeTo = 0f, float gravity = 0f)
        {
            var ps = CreateSystem(name, parent, material);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = Color.white;
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.Max(16, Mathf.CeilToInt(rate * life.y * 1.3f) + 4);
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;
            SetSphereShape(ps, 0.1f);
            SetColorOverLifetime(ps, color);
            SetSizeOverLifetime(ps, sizeFrom, sizeTo);
            return ps;
        }

        private static ParticleSystem ColoredFlash(Transform parent, Material additive, float size, Color a, Color b)
        {
            var flash = CreateSystem("Flash", parent, additive);
            var main = flash.main;
            ConfigureBurstMain(ref main, 0.12f, 0.12f, 0f, 0f, size, size);
            SetBurst(flash, 1);
            var shape = flash.shape;
            shape.enabled = false;
            SetColorOverLifetime(flash, Gradient2(a, b, 1f, 0f));
            SetSizeOverLifetime(flash, 0.7f, 1.2f);
            return flash;
        }

        /// <summary>Horizontal shockwave ring at ground level.</summary>
        private static ParticleSystem Ring(Transform parent, Material shockwave, float size, float life,
            Color a, Color b, float sizeFrom, float sizeTo)
        {
            var ring = CreateSystem("Ring", parent, shockwave);
            var main = ring.main;
            ConfigureBurstMain(ref main, life, life, 0f, 0f, size, size);
            SetBurst(ring, 1);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ring.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var shape = ring.shape;
            shape.enabled = false;
            SetColorOverLifetime(ring, Gradient2(a, b, 1f, 0f));
            SetSizeOverLifetime(ring, sizeFrom, sizeTo);
            return ring;
        }

        /// <summary>Replaces the bursts; extends duration and max particles to cover them all.</summary>
        private static void SetBursts(ParticleSystem ps, params (float Time, int Count)[] bursts)
        {
            var array = new ParticleSystem.Burst[bursts.Length];
            int total = 0;
            float last = 0f;
            for (int i = 0; i < bursts.Length; i++)
            {
                array[i] = new ParticleSystem.Burst(bursts[i].Time, (short)bursts[i].Count);
                total += bursts[i].Count;
                last = Mathf.Max(last, bursts[i].Time);
            }
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(array);
            var main = ps.main;
            main.duration = Mathf.Max(main.duration, last + 0.05f);
            main.maxParticles = Mathf.Max(total, 1);
        }

        private static void Ellipsoid(ParticleSystem ps, Vector3 scale, Vector3 position)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1f;
            shape.radiusThickness = 1f;
            shape.scale = scale;
            shape.position = position;
        }

        /// <summary>
        /// Horizontal disc emitting upward: a Cone's base lies in the local XY plane and it emits
        /// along +Z, so the system is turned -90° on X (+Z becomes up). Angle 0 = straight up.
        /// </summary>
        private static void FlatCone(ParticleSystem ps, float radius, float angle)
        {
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.arc = 360f;
        }

        /// <summary>
        /// Horizontal circle whose particles fly radially outward in the plane: the Circle shape
        /// lies in the local XY plane, so the system is turned -90° on X to make it horizontal.
        /// </summary>
        private static void FlatCircle(ParticleSystem ps, float radius)
        {
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.arc = 360f;
        }

        private static void DisableShape(ParticleSystem ps)
        {
            var shape = ps.shape;
            shape.enabled = false;
        }

        private static void Stretch(ParticleSystem ps, float lengthScale, float velocityScale)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = lengthScale;
            renderer.velocityScale = velocityScale;
        }

        private static void AddNoise(ParticleSystem ps, float strength, float frequency)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = 2f;
        }

        private static void AddDrag(ParticleSystem ps, float drag)
        {
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100f;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        private static void RateOverDistance(ParticleSystem ps, float rate, int maxParticles)
        {
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = rate;
            var main = ps.main;
            main.maxParticles = maxParticles;
        }

        private static void AddTrail(GameObject root, Material material, float time, float width, Color a, Color b)
        {
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = time;
            trail.minVertexDistance = 0.1f;
            trail.widthCurve = AnimationCurve.Linear(0f, width, 1f, 0f);
            trail.colorGradient = Gradient2(a, b, 0.9f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
        }

        private static Gradient GradientFadeInOut(Color a, Color b, float peakAlpha)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.2f),
                    new GradientAlphaKey(peakAlpha, 0.7f), new GradientAlphaKey(0f, 1f)
                });
            return g;
        }

        // ------------------------------------------------------------------ pooled effect + assignment

        private static void SetupPooled(GameObject root, float lifetime, Renderer[] meshes = null,
            Transform[] radialTransforms = null, ParticleSystem[] radialSystems = null)
        {
            var effect = GetOrAdd<PooledEffect>(root);
            SetField(effect, "lifetime", p => p.floatValue = lifetime);
            SetField(effect, "meshes", p => AssignArray(p, meshes));
            SetField(effect, "radialTransforms", p => AssignArray(p, radialTransforms));
            SetField(effect, "radialSystems", p => AssignArray(p, radialSystems));
        }

        private static void AssignArray(SerializedProperty property, Object[] items)
        {
            items ??= Array.Empty<Object>();
            property.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static GameObject SaveElementPrefab(GameObject root) =>
            SavePrefab(root, ElementPrefabsFolder + "/" + root.name + ".prefab");

        private static void AssignStatus(ElementCatalog catalog, StatusKind kind, GameObject prefab)
        {
            if (catalog != null && catalog.TryGetStatus(kind, out var definition))
                AssignVisual(definition, prefab);
            else
                Debug.LogWarning($"[FeedbackAssetBuilder] No status definition for {kind}; visual not assigned.");
        }

        private static void AssignZone(ElementCatalog catalog, byte kind, GameObject prefab)
        {
            if (catalog != null && catalog.TryGetZone(kind, out var definition))
                AssignVisual(definition, prefab);
            else
                Debug.LogWarning($"[FeedbackAssetBuilder] No zone definition for kind {kind}; visual not assigned.");
        }

        private static void AssignReaction(ElementCatalog catalog, byte id, GameObject prefab)
        {
            if (catalog != null && catalog.TryGetReaction(id, out var definition))
                AssignVisual(definition, prefab);
            else
                Debug.LogWarning($"[FeedbackAssetBuilder] No reaction definition for id {id}; visual not assigned.");
        }

        private static void AssignVisual(ScriptableObject definition, GameObject prefab)
        {
            SetField(definition, "visual", p => p.objectReferenceValue = prefab);
            EditorUtility.SetDirty(definition);
        }

        private static void AssignSpell(SpellDefinition spell, string path, GameObject projectile, GameObject impact, GameObject telegraph)
        {
            if (spell == null)
            {
                Debug.LogWarning($"[FeedbackAssetBuilder] Spell asset missing at {path}; run Build Spell Assets first.");
                return;
            }
            spell.ProjectileVisual = projectile;
            spell.ImpactVisual = impact;
            spell.TelegraphVisual = telegraph;
            EditorUtility.SetDirty(spell);
        }

        // ------------------------------------------------------------------ textures

        /// <summary>Five-pointed star, one point up, soft edge.</summary>
        private static float StarAlpha(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float theta = Mathf.Atan2(v, u) - Mathf.PI * 0.5f;
            float k = (Mathf.Cos(5f * theta) + 1f) * 0.5f;
            float boundary = Mathf.Lerp(0.42f, 0.95f, Mathf.Pow(k, 2.2f));
            return Mathf.Clamp01((boundary - r) / 0.06f);
        }

        /// <summary>White texture whose alpha is a function of (u, v) in [-1, 1]².</summary>
        private static Texture2D LoadOrCreateTexture(string path, int size, Func<float, float, float> alphaByUv)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool exists = texture != null;
            if (exists && (texture.width != size || texture.height != size || texture.format != TextureFormat.RGBA32))
                texture.Reinitialize(size, size, TextureFormat.RGBA32, true);
            if (!exists)
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = System.IO.Path.GetFileNameWithoutExtension(path);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(alphaByUv(u, v));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            if (exists)
                EditorUtility.SetDirty(texture);
            else
                AssetDatabase.CreateAsset(texture, path);
            return texture;
        }
    }
}
