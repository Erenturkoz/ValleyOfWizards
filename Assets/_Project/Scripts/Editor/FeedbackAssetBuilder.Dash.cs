using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Movement;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// The class dashes: one pooled effect per class (Ateş flare and burning trail, Buz ice streak with floor
    /// shards, Fırtına lightning at both ends with a thin arc, Su splash, Toprak dust with a ground crack at the
    /// slam) and the look of the fire trail zone (kind 4). Everything is procedural from the shared materials, so no
    /// new third-party asset is involved. Each effect is authored with feet at the origin and +Z along the heading,
    /// and read at run time by <see cref="DashVisuals"/> through <see cref="DashDefinition.Visual"/> and
    /// <see cref="DashDefinition.LandVisual"/>. The classes differ by shape, not only by colour: upward flames,
    /// a long low streak, a thin jagged line, thrown droplets, rolling dust.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        private const string FireTrailScorchMaterialPath = MaterialsFolder + "/FireTrailScorch.mat";
        private const string FireTrailGlowMaterialPath = MaterialsFolder + "/FireTrailGlow.mat";
        private const string FireTrailDiscMaterialPath = MaterialsFolder + "/FireTrailDisc.mat";
        private const float FallbackSlamRadius = 3f;

        private static void ApplyDashVfx(ElementCatalog catalog)
        {
            if (_rGlow == null && !PrepareReadabilityMaterials()) return;
            if (_rRock == null) PrepareEarthAssets();

            var softDisc = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftDiscTexturePath);
            AssetDatabase.DeleteAsset(FireTrailDiscMaterialPath);
            // A dark soft-edged scorch under an orange-yellow additive glow: burnt ground, not a coloured disc.
            var scorch = LoadOrCreateMaterial(FireTrailScorchMaterialPath, UnlitShader);
            SetupTransparent(scorch, additiveBlend: false, softDisc, new Color(0.05f, 0.025f, 0.015f, 0.8f));
            // Every scorch is drawn before any glow, so overlapping pieces cannot cover a neighbour's glow.
            scorch.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
            var glowDisc = LoadOrCreateMaterial(FireTrailGlowMaterialPath, UnlitShader);
            SetupTransparent(glowDisc, additiveBlend: true, softDisc, new Color(1f, 0.55f, 0.12f, 0.6f));
            if (catalog != null) PackZone(catalog, 4, SaveVfx(BuildFireTrailZone(scorch, glowDisc), pooled: true));

            AssignDash("Fire", SaveVfx(BuildFireDash(), pooled: true), null);
            AssignDash("Frost", SaveVfx(BuildFrostDash(), pooled: true), null);
            AssignDash("Storm", SaveVfx(BuildStormDash(withArc: true), pooled: true),
                SaveVfx(BuildStormDash(withArc: false), pooled: true));
            AssignDash("Water", SaveVfx(BuildWaterDash(), pooled: true), null);

            var earth = AssetDatabase.LoadAssetAtPath<DashDefinition>($"{DashAssetBuilder.Folder}/EarthDash.asset");
            float slam = earth != null && earth.SlamRadius > 0f ? earth.SlamRadius : FallbackSlamRadius;
            AssignDash("Earth", SaveVfx(BuildEarthDash(), pooled: true), SaveVfx(BuildEarthSlam(slam), pooled: true));
        }

        private static void AssignDash(string name, GameObject visual, GameObject landVisual)
        {
            var dash = AssetDatabase.LoadAssetAtPath<DashDefinition>($"{DashAssetBuilder.Folder}/{name}Dash.asset");
            if (dash == null)
            {
                Debug.LogWarning($"[FeedbackAssetBuilder] Dash asset {name} is missing; its visual was not assigned.");
                return;
            }
            dash.Visual = visual;
            dash.LandVisual = landVisual;
            EditorUtility.SetDirty(dash);
        }

        /// <summary>Orange-yellow flames. The class palette's dark red edge turns pink under additive blending, so fire dashes use this.</summary>
        private static Gradient FlameColours(float alphaStart = 0.95f) =>
            Gradient3(new Color(1f, 0.9f, 0.45f), new Color(1f, 0.5f, 0.08f), new Color(0.7f, 0.18f, 0.03f), alphaStart, 0f);

        private static BuiltFx LoopFx(string name) =>
            new() { Root = new GameObject(name), Mode = Playback.Loop };

        /// <summary>Particles shot straight backwards along the heading: a streak that stays behind the runner.</summary>
        private static ParticleSystem BackStreak(Transform parent, string name, Material material, Palette p,
            float rate, float life, float speed, Vector2 size, float y, float length)
        {
            var streak = AuraSystem(parent, name, material, rate, life, size.x, size.y, speed, Mathf.CeilToInt(rate * life * 1.4f) + 6);
            streak.transform.localPosition = new Vector3(0f, y, 0f);
            streak.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var shape = streak.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5f;
            shape.radius = 0.25f;
            shape.radiusThickness = 1f;
            Stretch(streak, length, 0.18f);
            SetColorOverLifetime(streak, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            SetSizeOverLifetime(streak, 1f, 0.3f);
            return streak;
        }

        // ------------------------------------------------------------------ Ateş: flare and flames

        private static BuiltFx BuildFireDash()
        {
            var p = PaletteFire;
            var fx = LoopFx("Dash_Fire");
            var t = fx.Root.transform;

            var flare = AuraSystem(t, "Flare", _rGlow, 8f, 0.22f, 1.5f, 2.2f, 0f, 6);
            flare.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            main_Local(flare);
            DisableShape(flare);
            SetColorOverLifetime(flare, Gradient2(p.Core, p.Mid, 0.9f, 0f));

            var streak = BackStreak(t, "Streak", _rGlow, p, 40f, 0.3f, 4f, new Vector2(0.12f, 0.2f), 0.7f, 4f);
            SetColorOverLifetime(streak, FlameColours(1f));

            var flames = AuraSystem(t, "Flames", K.Tongue, 36f, 0.6f, 1.1f, 1.6f, 0.6f, 50);
            CircleShape(flames, 0.3f, 0.2f, up: true);
            SetColorOverLifetime(flames, FlameColours());
            SetSizeOverLifetime(flames, 1f, 0.35f);

            var embers = AuraSystem(t, "Embers", _rGlow, 50f, 0.7f, 0.08f, 0.15f, 1.4f, 60);
            CircleShape(embers, 0.35f, 0.3f, up: true);
            SetColorOverLifetime(embers, FlameColours(1f));
            return fx;
        }

        /// <summary>
        /// The burning floor left behind (zone kind 4, radius 1 m, 1.5 s): a dark soft scorch a little wider than the
        /// zone, so neighbouring pieces merge into one strip, an orange-yellow glow in the middle, tall low flames and
        /// embers. No hard outline and no light; much smaller than Yanan Zemin.
        /// </summary>
        private static BuiltFx BuildFireTrailZone(Material scorchMaterial, Material glowMaterial)
        {
            var fx = LoopFx("Zone_FireTrail");
            var root = fx.Root.transform;

            var scorch = CreateGroundDisc(root, scorchMaterial, out var scorchRenderer);
            scorch.localScale = new Vector3(1.3f, 1f, 1.3f);
            fx.RadialTransforms.Add(scorch);
            fx.Meshes.Add(scorchRenderer);

            var glow = CreateGroundDisc(root, glowMaterial, out var glowRenderer);
            glow.localScale = new Vector3(0.85f, 1f, 0.85f);
            glowRenderer.transform.localPosition += Vector3.up * 0.015f;
            fx.RadialTransforms.Add(glow);
            fx.Meshes.Add(glowRenderer);

            var flames = AuraSystem(root, "Flames", K.Tongue, 30f, 0.65f, 0.8f, 1.2f, 0.55f, 40);
            FlatCone(flames, 0.85f, 6f);
            flames.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            SetColorOverLifetime(flames, FlameColours());
            SetSizeOverLifetime(flames, 0.8f, 0.4f);
            fx.Radial.Add(flames);

            var embers = AuraSystem(root, "Embers", _rGlow, 26f, 0.9f, 0.06f, 0.12f, 1.3f, 40);
            FlatCone(embers, 0.9f, 14f);
            embers.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            SetColorOverLifetime(embers, FlameColours(1f));
            fx.Radial.Add(embers);
            return fx;
        }

        // ------------------------------------------------------------------ Buz: streak and floor shards

        private static BuiltFx BuildFrostDash()
        {
            var p = PaletteFrost;
            var fx = LoopFx("Dash_Frost");
            var t = fx.Root.transform;

            BackStreak(t, "Streak", _rGlow, p, 46f, 0.34f, 4.5f, new Vector2(0.16f, 0.26f), 0.18f, 5f);

            var shards = AuraSystem(t, "Shards", K.Glint, 26f, 0.6f, 0.16f, 0.3f, 0.5f, 30);
            FlatCone(shards, 0.45f, 25f);
            shards.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            SetColorOverLifetime(shards, Gradient2(p.Core, p.Mid, 1f, 0f));

            var frost = AuraSystem(t, "Frost", K.Mist, 14f, 0.8f, 0.9f, 1.3f, 0f, 20);
            SetSphereShape(frost, 0.2f);
            Horizontal(frost);
            frost.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            SetColorOverLifetime(frost, Gradient2(p.Core, p.Mid, 0.45f, 0f));
            return fx;
        }

        // ------------------------------------------------------------------ Fırtına: lightning at both ends

        /// <summary>One flash of lightning. With the arc it is the departure (plays at the start point); without it, the arrival.</summary>
        private static BuiltFx BuildStormDash(bool withArc)
        {
            var p = PaletteStorm;
            var fx = new BuiltFx { Root = new GameObject(withArc ? "Dash_Storm" : "Dash_StormLand"), Mode = Playback.OneShot };
            var t = fx.Root.transform;

            var flash = CreateSystem("Flash", t, _rGlow);
            var main = flash.main;
            ConfigureBurstMain(ref main, 0.16f, 0.16f, 0f, 0f, 2.2f, 2.2f);
            SetBurst(flash, 1);
            DisableShape(flash);
            SetColorOverLifetime(flash, Gradient2(p.Core, p.Mid, 1f, 0f));
            SetSizeOverLifetime(flash, 0.7f, 1.3f);
            flash.transform.localPosition = new Vector3(0f, 1f, 0f);

            var bolts = CreateSystem("Bolts", t, K.Bolt);
            main = bolts.main;
            ConfigureBurstMain(ref main, 0.18f, 0.26f, 0f, 0f, 1.6f, 2.4f);
            SetBurst(bolts, 3);
            SetSphereShape(bolts, 0.3f);
            SetColorOverLifetime(bolts, Gradient2(p.Core, p.Mid, 1f, 0f));
            bolts.transform.localPosition = new Vector3(0f, 1f, 0f);

            var sparks = Burst("Sparks", t, _rGlow, 18, new Vector2(0.25f, 0.4f), new Vector2(3f, 7f), new Vector2(0.06f, 0.12f),
                Hot(p), 1f, 0.2f, 0.4f);
            Stretch(sparks, 2.5f, 0.06f);
            sparks.transform.localPosition = new Vector3(0f, 1f, 0f);

            Ring(t, _rRing, 2.2f, 0.3f, p.Core, p.Mid, 0.2f, 1f);

            if (withArc)
            {
                // A wide faint glow with a thin white-hot core on the same jagged path.
                AddArcLine(t, "ArcGlow", p, 0.035f, 0.08f, Gradient2(p.Mid, p.Edge, 0.7f, 0.5f), fx);
                AddArcLine(t, "ArcCore", p, 0.012f, 0.03f, Gradient2(Color.white, p.Core, 1f, 1f), fx);
            }
            return fx;
        }

        private static void AddArcLine(Transform parent, string name, Palette p, float tip, float middle, Gradient colour, BuiltFx fx)
        {
            var arc = new GameObject(name);
            arc.transform.SetParent(parent, false);
            var line = arc.AddComponent<LineRenderer>();
            line.sharedMaterial = _rTrail;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.numCapVertices = 2;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, tip), new Keyframe(0.5f, middle), new Keyframe(1f, tip));
            line.colorGradient = colour;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            DashVisuals.PlaceArc(line, 4.5f, 7);
            fx.Meshes.Add(line);
        }

        // ------------------------------------------------------------------ Su: splash

        private static BuiltFx BuildWaterDash()
        {
            var p = PaletteWater;
            var fx = LoopFx("Dash_Water");
            var t = fx.Root.transform;

            Droplets(t, "Splash_Drops", p, 16, new Vector2(3f, 6f), new Vector2(0.1f, 0.18f), 45f, 1.8f, 0f, 0.3f);
            Ripples(t, p, 1.1f, 2, 0.1f, 0.5f);

            var drops = AuraSystem(t, "Drops", _rGlow, 70f, 0.5f, 0.07f, 0.13f, 2.2f, 80);
            FlatCone(drops, 0.4f, 35f);
            drops.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            var dropMain = drops.main;
            dropMain.gravityModifier = 1.6f;
            Stretch(drops, 2f, 0.07f);
            SetColorOverLifetime(drops, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));

            var foam = AuraSystem(t, "Foam", _rCore, 30f, 0.4f, 0.25f, 0.45f, 0.3f, 40);
            FlatCone(foam, 0.4f, 60f);
            foam.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            SetColorOverLifetime(foam, Gradient3(p.Core, p.Mid, p.Edge, 0.9f, 0f));
            return fx;
        }

        // ------------------------------------------------------------------ Toprak: dust and the slam

        private static BuiltFx BuildEarthDash()
        {
            var p = PaletteEarth;
            var fx = LoopFx("Dash_Earth");
            var t = fx.Root.transform;

            var dust = AuraSystem(t, "Dust", K.Smoke, 34f, 0.7f, 0.6f, 1f, 0.5f, 40);
            FlatCone(dust, 0.4f, 40f);
            dust.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            SetColorOverLifetime(dust, Gradient2(Color.Lerp(p.Core, p.Mid, 0.5f), p.Edge, 0.5f, 0f));
            SetSizeOverLifetime(dust, 0.6f, 1.4f);

            var chunks = RockBurst(t, "Chunks", p, 6, new Vector2(0.5f, 0.8f), new Vector2(1.5f, 3.5f), new Vector2(0.12f, 0.22f), 2.6f);
            chunks.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = chunks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.3f;
            return fx;
        }

        /// <summary>Where the Earth dash lands: rock, a wave of dust and a crack in the floor, at the slam radius.</summary>
        private static BuiltFx BuildEarthSlam(float radius)
        {
            var p = PaletteEarth;
            var fx = EarthFx("Dash_EarthSlam", p, radius, 18, 7f, radius * 0.4f);
            var t = fx.Root.transform;
            // A pale crack reads on the dark floor; two layers double its opacity and it stays about two seconds.
            var crack = new Palette("#FFF1D0", "#F0C890", "#D9A860");
            Crack(t, crack, radius, 0f, 2f);
            Crack(t, crack, radius * 0.8f, 0.03f, 2f);
            // The dust wave is sped up so it really reaches the slam radius (travel = speed x about 0.55 s).
            AddFoamWave(t, p, radius * 1.25f, 1.6f, 70, 0.05f, dust: true);
            var ring = Ring(t, _rRing, radius * 2f, 0.6f, p.Core, p.Mid, 0.3f, 1f);
            ring.name = "SlamRing";
            return fx;
        }
    }
}
