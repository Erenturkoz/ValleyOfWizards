using System;
using System.Collections.Generic;
using BuyucuArena.Feedback;
using BuyucuArena.Player;
using BuyucuArena.Spells;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Hit-feel wiring and placeholder spell effects.
    /// - <see cref="Build"/> creates particle prefabs, materials and textures under Assets/_Project/Effects
    ///   and assigns them to the FireBolt and Blast spell definitions.
    /// - <see cref="ConfigurePlayer"/> / <see cref="ConfigureCamera"/> are called by the player prefab and
    ///   scene builders to add local hit feedback (flash, hit-stop, camera impulse).
    /// Menu: Buyucu Arena → Build Feedback Assets.
    /// Element visuals (statuses, zones, reactions, the newer spells) live in ElementVisualsBuilder.cs.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        public const string EffectsFolder = "Assets/_Project/Effects";
        private const string MaterialsFolder = EffectsFolder + "/Materials";
        private const string TexturesFolder = EffectsFolder + "/Textures";
        private const string PrefabsFolder = EffectsFolder + "/Prefabs";

        public const string FlashMaterialPath = MaterialsFolder + "/DamageFlash.mat";
        private const string AdditiveMaterialPath = MaterialsFolder + "/ParticleAdditive.mat";
        private const string SmokeMaterialPath = MaterialsFolder + "/ParticleSmoke.mat";
        private const string TrailMaterialPath = MaterialsFolder + "/FireTrail.mat";
        private const string ShockwaveMaterialPath = MaterialsFolder + "/Shockwave.mat";
        private const string TelegraphMaterialPath = MaterialsFolder + "/BlastTelegraph.mat";
        private const string SoftDotTexturePath = TexturesFolder + "/SoftDot.asset";
        private const string RingTexturePath = TexturesFolder + "/Ring.asset";
        private const string TelegraphTexturePath = TexturesFolder + "/TelegraphRing.asset";

        public const string FireBoltProjectilePath = PrefabsFolder + "/FireBoltProjectile.prefab";
        public const string FireBoltImpactPath = PrefabsFolder + "/FireBoltImpact.prefab";
        public const string BlastTelegraphPath = PrefabsFolder + "/BlastTelegraph.prefab";
        public const string BlastExplosionPath = PrefabsFolder + "/BlastExplosion.prefab";

        /// <summary>Name of the pivot under "Graphics" that holds the renderers; it is what flashes and freezes.</summary>
        public const string ModelPivotName = "Model";

        private const string ParticlesUnlitShader = "Universal Render Pipeline/Particles/Unlit";
        private const string UnlitShader = "Universal Render Pipeline/Unlit";

        private static readonly Color FireCore = new(1f, 0.85f, 0.45f);
        private static readonly Color FireMid = new(1f, 0.45f, 0.08f);
        private static readonly Color FireEdge = new(0.75f, 0.1f, 0.02f);

        // ------------------------------------------------------------------ public entry points

        [MenuItem("Buyucu Arena/Build Feedback Assets")]
        public static void Build()
        {
            EnsureFolders();
            _kenney = null;
            var kenney = K;

            var softDot = LoadOrCreateRadialTexture(SoftDotTexturePath, 64, r => (1f - r) * (1f - r));
            var ring = LoadOrCreateRadialTexture(RingTexturePath, 128, r => Gaussian(r, 0.88f, 0.06f));
            var telegraphTex = LoadOrCreateRadialTexture(TelegraphTexturePath, 256,
                r => Mathf.Max(Gaussian(r, 0.95f, 0.025f), r < 0.94f ? 0.16f : 0f));

            var additive = LoadOrCreateMaterial(AdditiveMaterialPath, ParticlesUnlitShader);
            SetupTransparent(additive, additiveBlend: true, softDot, Color.white);
            var smoke = LoadOrCreateMaterial(SmokeMaterialPath, ParticlesUnlitShader);
            SetupTransparent(smoke, additiveBlend: false, softDot, Color.white);
            var trail = LoadOrCreateMaterial(TrailMaterialPath, ParticlesUnlitShader);
            SetupTransparent(trail, additiveBlend: true, null, Color.white);
            var shockwave = LoadOrCreateMaterial(ShockwaveMaterialPath, ParticlesUnlitShader);
            SetupTransparent(shockwave, additiveBlend: true, ring, Color.white);
            var telegraph = LoadOrCreateMaterial(TelegraphMaterialPath, UnlitShader);
            SetupTransparent(telegraph, additiveBlend: false, telegraphTex, new Color(1f, 0.3f, 0.1f, 0.9f));
            LoadOrCreateFlashMaterial();

            var fireBoltDef = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellAssetBuilder.FireBoltPath);
            var blastDef = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellAssetBuilder.BlastPath);
            if (fireBoltDef == null || blastDef == null)
            {
                SpellAssetBuilder.Build();
                fireBoltDef = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellAssetBuilder.FireBoltPath);
                blastDef = AssetDatabase.LoadAssetAtPath<SpellDefinition>(SpellAssetBuilder.BlastPath);
            }
            // The explosion's size is baked from Blast.Radius here, at build time: rerun this
            // builder after changing the radius. The prefab expects an unscaled spawn.
            float blastRadius = blastDef.Radius > 0f ? blastDef.Radius : 3f;

            var projectile = SavePrefab(BuildFireBoltProjectile(additive, trail, kenney), FireBoltProjectilePath);
            var impact = SavePrefab(BuildFireBoltImpact(additive, kenney.Smoke), FireBoltImpactPath);
            var telegraphPrefab = SavePrefab(BuildBlastTelegraph(telegraph), BlastTelegraphPath);
            var explosion = SavePrefab(BuildBlastExplosion(additive, kenney, shockwave, blastRadius), BlastExplosionPath);

            fireBoltDef.ProjectileVisual = projectile;
            fireBoltDef.ImpactVisual = impact;
            fireBoltDef.TelegraphVisual = null;
            EditorUtility.SetDirty(fireBoltDef);

            blastDef.ProjectileVisual = null;
            blastDef.ImpactVisual = explosion;
            blastDef.TelegraphVisual = telegraphPrefab;
            EditorUtility.SetDirty(blastDef);

            BuildElementVisuals(additive, smoke, trail, shockwave, softDot, telegraphTex);

            AssetDatabase.SaveAssets();
            Debug.Log("[FeedbackAssetBuilder] Effect prefabs built and assigned to spell definitions.");
        }

        /// <summary>
        /// Adds local hit feedback to a player root that is being built. Call after the "Graphics"
        /// child, its renderers and <see cref="PlayerCombat"/> exist, before saving the prefab.
        /// Renderer-bearing children of Graphics are moved under a "Model" pivot: FishNet smooths
        /// Graphics itself, while hit-stop only offsets the pivot. CameraTarget stays on Graphics
        /// so the camera never freezes.
        /// </summary>
        public static void ConfigurePlayer(GameObject playerRoot)
        {
            if (playerRoot == null)
                throw new ArgumentNullException(nameof(playerRoot));
            if (playerRoot.GetComponent<PlayerCombat>() == null)
                throw new InvalidOperationException("[FeedbackAssetBuilder] Add PlayerCombat before ConfigurePlayer.");

            var graphics = playerRoot.transform.Find("Graphics")
                ?? throw new InvalidOperationException("[FeedbackAssetBuilder] Player has no 'Graphics' child.");

            var model = graphics.Find(ModelPivotName);
            if (model == null)
            {
                model = new GameObject(ModelPivotName).transform;
                model.SetParent(graphics, false);
            }

            var toMove = new List<Transform>();
            foreach (Transform child in graphics)
            {
                if (child != model && child.GetComponentInChildren<Renderer>(true) != null)
                    toMove.Add(child);
            }
            foreach (var child in toMove)
                child.SetParent(model, false);

            var renderers = model.GetComponentsInChildren<Renderer>(true);

            var hitStop = GetOrAdd<HitStop>(playerRoot);
            SetField(hitStop, "target", p => p.objectReferenceValue = model);

            var flash = GetOrAdd<DamageFlash>(playerRoot);
            SetField(flash, "flashMaterial", p => p.objectReferenceValue = LoadOrCreateFlashMaterial());
            SetField(flash, "renderers", p =>
            {
                p.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            });

            var impulse = GetOrAdd<CinemachineImpulseSource>(playerRoot);
            impulse.ImpulseDefinition = new CinemachineImpulseDefinition
            {
                ImpulseChannel = 1,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump,
                CustomImpulseShape = new AnimationCurve(),
                ImpulseDuration = 0.22f,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
                DissipationDistance = 100f,
                DissipationRate = 0.25f,
                PropagationSpeed = 343f
            };
            impulse.DefaultVelocity = Vector3.down;
            EditorUtility.SetDirty(impulse);

            var feedback = GetOrAdd<HitFeedback>(playerRoot);
            SetField(feedback, "combat", p => p.objectReferenceValue = playerRoot.GetComponent<PlayerCombat>());
            SetField(feedback, "networkObject", p => p.objectReferenceValue = playerRoot.GetComponent<FishNet.Object.NetworkObject>());
            SetField(feedback, "impulseSource", p => p.objectReferenceValue = impulse);
            SetField(feedback, "damageFlash", p => p.objectReferenceValue = flash);
            SetField(feedback, "hitStop", p => p.objectReferenceValue = hitStop);
            SetField(feedback, "modelPivot", p => p.objectReferenceValue = model);

            ConfigureStatusVisuals(playerRoot, graphics, renderers);
        }

        /// <summary>Adds an impulse listener so the local camera reacts to hit shakes.</summary>
        public static void ConfigureCamera(GameObject virtualCamera)
        {
            if (virtualCamera == null)
                throw new ArgumentNullException(nameof(virtualCamera));

            var listener = GetOrAdd<CinemachineImpulseListener>(virtualCamera);
            listener.ApplyAfter = CinemachineCore.Stage.Noise;
            listener.ChannelMask = 1;
            listener.Gain = 1f;
            listener.Use2DDistance = false;
            listener.UseCameraSpace = true;
            listener.SignalCombinationMode = CinemachineImpulseListener.SignalCombinationModes.Additive;
            listener.ReactionSettings = new CinemachineImpulseListener.ImpulseReaction
            {
                AmplitudeGain = 1f,
                FrequencyGain = 1f,
                Duration = 0.5f
            };
            EditorUtility.SetDirty(listener);
        }

        // ------------------------------------------------------------------ effect prefabs

        /// <summary>Plain GameObject moved by spell code: glowing core, ember trail, streak. No collider.</summary>
        private static GameObject BuildFireBoltProjectile(Material additive, Material trailMaterial, KenneyMats kenney)
        {
            var root = new GameObject("FireBoltProjectile");

            var core = CreateSystem("Core", root.transform, additive);
            var main = core.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 0.12f;
            main.startSpeed = 0f;
            main.startSize = 0.6f;
            main.startColor = FireCore;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 30;
            var emission = core.emission;
            emission.rateOverTime = 60f;
            var shape = core.shape;
            shape.enabled = false;
            SetColorOverLifetime(core, Gradient2(FireCore, FireMid, 1f, 0f));
            SetSizeOverLifetime(core, 1f, 0.6f);

            var flame = CreateSystem("Flame", root.transform, kenney.Fire);
            main = flame.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.25f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.75f);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            emission = flame.emission;
            emission.rateOverTime = 45f;
            shape = flame.shape;
            shape.enabled = false;
            SetColorOverLifetime(flame, Gradient3(FireCore, FireMid, FireEdge, 0.9f, 0f));
            SetSizeOverLifetime(flame, 1f, 0.4f);

            var embers = CreateSystem("Embers", root.transform, additive);
            main = embers.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            emission = embers.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 25f;
            shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
            SetColorOverLifetime(embers, Gradient3(FireCore, FireMid, FireEdge, 1f, 0f));
            SetSizeOverLifetime(embers, 1f, 0f);

            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = 0.18f;
            trail.minVertexDistance = 0.1f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.28f, 1f, 0f);
            trail.colorGradient = Gradient2(FireMid, FireEdge, 0.9f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return root;
        }

        /// <summary>Short auto-playing burst (≈0.9 s); the spawner destroys it after 2 s.</summary>
        private static GameObject BuildFireBoltImpact(Material additive, Material smoke)
        {
            var root = new GameObject("FireBoltImpact");
            CreateFlash(root.transform, additive, 1.4f);
            CreateSparks(root.transform, additive, 24, 3f, 7f, 0.25f, 0.5f, 0.08f, 0.18f);
            CreateSmoke(root.transform, smoke, 6, 0.5f, 1.2f, 0.5f, 0.9f, 0.6f, 0.9f);
            return root;
        }

        /// <summary>
        /// Ground ring authored for radius 1 m (2 × 2 m quad); the spawner scales the root on X/Z by Radius.
        /// Static meshes only, so non-uniform scale is safe.
        /// </summary>
        private static GameObject BuildBlastTelegraph(Material telegraph)
        {
            var root = new GameObject("BlastTelegraph");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Ring";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(2f, 2f, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = telegraph;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return root;
        }

        /// <summary>Explosion sized for the Blast radius at build time (unscaled prefab), ≤ 1.2 s.</summary>
        private static GameObject BuildBlastExplosion(Material additive, KenneyMats kenney, Material shockwave, float radius)
        {
            var root = new GameObject("BlastExplosion");
            CreateFlash(root.transform, additive, radius * 1.6f);

            var fireball = CreateSystem("Fireball", root.transform, kenney.Fire);
            var main = fireball.main;
            ConfigureBurstMain(ref main, 0.35f, 0.7f, radius * 0.8f, radius * 2f, 1.3f, 2.2f);
            main.gravityModifier = -0.2f;
            SetBurst(fireball, 30);
            SetSphereShape(fireball, 0.3f);
            SetColorOverLifetime(fireball, Gradient3(FireCore, FireMid, FireEdge, 1f, 0f));
            SetSizeOverLifetime(fireball, 1f, 0.3f);

            var ring = CreateSystem("Shockwave", root.transform, shockwave);
            main = ring.main;
            ConfigureBurstMain(ref main, 0.35f, 0.35f, 0f, 0f, radius * 2f, radius * 2f);
            SetBurst(ring, 1);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ring.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var shape = ring.shape;
            shape.enabled = false;
            SetColorOverLifetime(ring, Gradient2(FireCore, FireMid, 1f, 0f));
            SetSizeOverLifetime(ring, 0.2f, 1f);

            CreateSparks(root.transform, additive, 30, 6f, 12f, 0.3f, 0.6f, 0.1f, 0.22f);
            CreateSmoke(root.transform, kenney.Smoke, 10, 0.5f, 1.5f, 1.2f, 2f, 0.8f, 1.2f);
            return root;
        }

        private static void CreateFlash(Transform parent, Material material, float size)
        {
            var flash = CreateSystem("Flash", parent, material);
            var main = flash.main;
            ConfigureBurstMain(ref main, 0.12f, 0.12f, 0f, 0f, size, size);
            SetBurst(flash, 1);
            var shape = flash.shape;
            shape.enabled = false;
            SetColorOverLifetime(flash, Gradient2(Color.white, FireCore, 1f, 0f));
            SetSizeOverLifetime(flash, 0.7f, 1.2f);
        }

        private static void CreateSparks(Transform parent, Material material, int count, float minSpeed, float maxSpeed,
            float minLife, float maxLife, float minSize, float maxSize)
        {
            var sparks = CreateSystem("Sparks", parent, material);
            var main = sparks.main;
            ConfigureBurstMain(ref main, minLife, maxLife, minSpeed, maxSpeed, minSize, maxSize);
            main.gravityModifier = 0.8f;
            SetBurst(sparks, count);
            SetSphereShape(sparks, 0.1f);
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.04f;
            SetColorOverLifetime(sparks, Gradient3(FireCore, FireMid, FireEdge, 1f, 0f));
            SetSizeOverLifetime(sparks, 1f, 0f);
        }

        private static void CreateSmoke(Transform parent, Material material, int count, float minSpeed, float maxSpeed,
            float minSize, float maxSize, float minLife, float maxLife)
        {
            var smoke = CreateSystem("Smoke", parent, material);
            var main = smoke.main;
            ConfigureBurstMain(ref main, minLife, maxLife, minSpeed, maxSpeed, minSize, maxSize);
            main.gravityModifier = -0.05f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            SetBurst(smoke, count);
            SetSphereShape(smoke, 0.2f);
            var dark = new Color(0.2f, 0.17f, 0.15f);
            SetColorOverLifetime(smoke, Gradient2(dark, dark, 0.5f, 0f));
            SetSizeOverLifetime(smoke, 0.6f, 1.2f);
        }

        // ------------------------------------------------------------------ particle helpers

        private static ParticleSystem CreateSystem(string name, Transform parent, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            ApplyKenneyRotation(ps, material);
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void ConfigureBurstMain(ref ParticleSystem.MainModule main, float minLife, float maxLife,
            float minSpeed, float maxSpeed, float minSize, float maxSize)
        {
            main.loop = false;
            main.duration = Mathf.Max(0.1f, maxLife);
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
        }

        private static void SetBurst(ParticleSystem ps, int count)
        {
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var main = ps.main;
            main.maxParticles = Mathf.Max(count, 1);
        }

        private static void SetSphereShape(ParticleSystem ps, float radius)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
        }

        private static void SetColorOverLifetime(ParticleSystem ps, Gradient gradient)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetSizeOverLifetime(ParticleSystem ps, float from, float to)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        private static Gradient Gradient2(Color a, Color b, float alphaStart, float alphaEnd)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                new[] { new GradientAlphaKey(alphaStart, 0f), new GradientAlphaKey(alphaEnd, 1f) });
            return g;
        }

        private static Gradient Gradient3(Color a, Color b, Color c, float alphaStart, float alphaEnd)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.4f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(alphaStart, 0f), new GradientAlphaKey(alphaStart, 0.5f), new GradientAlphaKey(alphaEnd, 1f) });
            return g;
        }

        // ------------------------------------------------------------------ assets

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Project", "Effects");
            EnsureFolder(EffectsFolder, "Materials");
            EnsureFolder(EffectsFolder, "Textures");
            EnsureFolder(EffectsFolder, "Prefabs");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static Material LoadOrCreateFlashMaterial()
        {
            EnsureFolders();
            var material = LoadOrCreateMaterial(FlashMaterialPath, UnlitShader);
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateMaterial(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName)
                ?? throw new InvalidOperationException($"[FeedbackAssetBuilder] Shader not found: {shaderName}");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            return material;
        }

        /// <summary>
        /// Sets URP surface/blend properties, keywords and queue by hand (the URP ShaderGUI that
        /// normally does this lives in an editor assembly this project does not reference).
        /// </summary>
        private static void SetupTransparent(Material m, bool additiveBlend, Texture texture, Color color)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additiveBlend ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additiveBlend ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additiveBlend ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHAMODULATE_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
        }

        /// <summary>White texture whose alpha is a function of normalized radius (0 centre, 1 edge).</summary>
        private static Texture2D LoadOrCreateRadialTexture(string path, int size, Func<float, float> alphaByRadius)
        {
            // Reuse an existing asset (keeps its GUID and references) but rewrite its pixels.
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
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = r >= 1f ? 0f : Mathf.Clamp01(alphaByRadius(r));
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

        private static float Gaussian(float x, float centre, float width)
        {
            float d = (x - centre) / width;
            return Mathf.Exp(-d * d);
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ component helpers

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void SetField(Object target, string fieldName, Action<SerializedProperty> assign)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName)
                ?? throw new MissingFieldException(target.GetType().Name, fieldName);
            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
