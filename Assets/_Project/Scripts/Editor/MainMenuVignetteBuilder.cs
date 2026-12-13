using System.Collections.Generic;
using System.IO;
using BuyucuArena.Feedback;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the live dungeon vignette behind the main menu: a small KayKit dungeon corner lit by
    /// shadowless torches in dark fog, the three class Mages idling on the right of the frame (the menu
    /// column owns the left), floating embers and glints from Kenney particle textures, a faint arcane
    /// circle under the Mages and a slowly drifting camera. Plain GameObjects only: nothing here is
    /// networked. Called by <see cref="MainMenuSceneBuilder"/> on a fresh scene, so it never has to
    /// clean up after itself.
    /// </summary>
    public static class MainMenuVignetteBuilder
    {
        public const string RootName = "MenuVignette";
        public const string MagesName = "Mages";
        public const string EmberMaterialPath = "Assets/_Project/Arena/Materials/MenuEmber.mat";
        public const string GlintMaterialPath = "Assets/_Project/Arena/Materials/MenuGlint.mat";
        public const string CircleMaterialPath = "Assets/_Project/Arena/Materials/MenuCircle.mat";
        public const string FlameMaterialPath = "Assets/_Project/Arena/Materials/MenuFlame.mat";
        public const string GlowMaterialPath = "Assets/_Project/Arena/Materials/MenuGlow.mat";
        public const int MaxPointLights = 4;

        private const string KenneyFolder = "Assets/ThirdParty/Kenney/ParticlePack";
        private const string EmberTexturePath = KenneyFolder + "/magic_05.png";
        private const string GlintTexturePath = KenneyFolder + "/star_01.png";
        private const string CircleTexturePath = KenneyFolder + "/magic_01.png";
        private const string FlameTexturePath = KenneyFolder + "/flame_05.png";
        private const string GlowTexturePath = KenneyFolder + "/circle_05.png";
        private const string ParticlesUnlitShader = "Universal Render Pipeline/Particles/Unlit";

        private static readonly Color FogColor = new Color(0.035f, 0.03f, 0.05f);
        private static readonly Color TorchColor = new Color(1f, 0.58f, 0.26f);

        /// <summary>Mage ground positions (x, z) per class kit 0 fire, 1 frost, 2 storm; fire stands in front.</summary>
        private static readonly Vector3[] MageSpots =
        {
            new Vector3(2.75f, 0f, 0.55f),
            new Vector3(1.05f, 0f, 1.55f),
            new Vector3(4.5f, 0f, 1.6f),
        };

        public static readonly Vector3 CameraPosition = new Vector3(-0.3f, 1.85f, -5.6f);
        public static readonly Vector3 CameraTarget = new Vector3(1.2f, 1.15f, 1.2f);
        public const float CameraFieldOfView = 40f;

        private static Material _dungeon;
        private static readonly List<Vector3> _torchFlames = new List<Vector3>();

        /// <summary>Creates the vignette root (dungeon, Mages, lights, particles) in the open scene.</summary>
        public static GameObject CreateVignette()
        {
            _dungeon = AssetDatabase.LoadAssetAtPath<Material>(DungeonDressing.MaterialPath)
                ?? throw new System.InvalidOperationException($"Missing {DungeonDressing.MaterialPath}. Build Arena_Dev once first.");

            _torchFlames.Clear();
            var root = new GameObject(RootName).transform;
            BuildRoom(NewGroup("Room", root));
            BuildLights(NewGroup("Lights", root));
            BuildMages(NewGroup(MagesName, root));
            BuildParticles(NewGroup("Particles", root));
            return root.gameObject;
        }

        /// <summary>Dark fog, flat ambient, a weak cool rim from the default directional light, solid camera background + drift.</summary>
        public static void ConfigureSceneLighting(Camera camera)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.15f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.055f;

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                light.color = new Color(0.6f, 0.66f, 1f);
                light.intensity = 0.45f;
                // Shadowless like the torches: the vignette must stay cheap behind the menu.
                light.shadows = LightShadows.None;
                light.transform.rotation = Quaternion.Euler(38f, 200f, 0f);
            }

            if (camera == null) return;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FogColor;
            camera.fieldOfView = CameraFieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.transform.position = CameraPosition;
            camera.transform.rotation = Quaternion.LookRotation(CameraTarget - CameraPosition, Vector3.up);
            if (camera.GetComponent<MenuCameraDrift>() == null) camera.gameObject.AddComponent<MenuCameraDrift>();
        }

        // ---------- Room ----------

        private static void BuildRoom(Transform parent)
        {
            // Floor: 4 m tiles, top face at y = 0 (the rocky variant's rocks poke up, so it would sink: plain only).
            for (int ix = -3; ix < 4; ix++)
            for (int iz = -2; iz < 3; iz++)
                PlaceByWidth("floor_tile_large", parent, new Vector3(ix * 4f, 0f, iz * 4f + 2f), (ix + iz) % 2 == 0 ? 0f : 90f, 4f, true);

            // Back wall (z = 9.5), facing the camera; arch behind the Mages.
            string[] back = { "wall", "wall_pillar", "wall", "wall_arched", "wall_cracked", "wall_pillar", "wall" };
            for (int i = 0; i < back.Length; i++)
            {
                PlaceWall(back[i], parent, new Vector3(-10f + i * 4f, 0f, 9.5f), false);
                // A second course above so the hall reads tall instead of ending in a black void.
                PlaceWall(i % 3 == 1 ? "wall_cracked" : "wall", parent, new Vector3(-10f + i * 4f, 4f, 9.5f), false);
            }

            // Right wall (x = 12) closing the frame.
            for (int i = 0; i < 4; i++)
            {
                PlaceWall(i == 1 ? "wall_cracked" : "wall", parent, new Vector3(12f, 0f, -2f + i * 4f), true);
                PlaceWall("wall", parent, new Vector3(12f, 4f, -2f + i * 4f), true);
            }

            // Framing pillars and props.
            PlaceByHeight("pillar_decorated", parent, new Vector3(-1.9f, 0f, 4.6f), 0f, 4f);
            PlaceByHeight("pillar", parent, new Vector3(7.6f, 0f, 3.8f), 0f, 4f);
            PlaceByHeight("column", parent, new Vector3(-6.5f, 0f, 6.5f), 0f, 4.4f);
            PlaceByHeight("chest", parent, new Vector3(6.1f, 0f, 2.2f), -28f, 0.8f);
            PlaceByHeight("barrel_large_decorated", parent, new Vector3(9.6f, 0f, 6.9f), 15f, 1.2f);
            PlaceByHeight("barrel_small_stack", parent, new Vector3(8.3f, 0f, 8.1f), -10f, 1f);
            PlaceByHeight("crates_stacked", parent, new Vector3(10.6f, 0f, 3.2f), 90f, 1.3f);
            PlaceByHeight("box_small_decorated", parent, new Vector3(-4.2f, 0f, 7.4f), 20f, 0.6f);

            // Class banners on the back wall, between and behind the Mages.
            PlaceBanner("banner_patternA_blue", parent, -0.8f);
            PlaceBanner("banner_patternA_red", parent, 3.2f);
            PlaceBanner("banner_patternA_yellow", parent, 7.2f);

            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private static void PlaceWall(string key, Transform parent, Vector3 bottomCentre, bool alongZ)
        {
            var piece = PlaceByHeight(key, parent, bottomCentre, alongZ ? 90f : 0f, 4f, true);
            piece.name = key;
        }

        private static void PlaceBanner(string key, Transform parent, float x)
        {
            // Yaw 180 turns the banner's front toward the camera (same convention as DungeonDressing's north wall).
            var banner = PlaceByHeight(key, parent, new Vector3(x, 1.3f, 9.5f), 180f, 2.6f, true);
            // Hang it just in front of the wall face (walls are ~1 m thick, centred on z = 9.5).
            var bounds = WorldBounds(banner);
            float wallFace = 9.5f - 0.5f;
            banner.transform.position += new Vector3(0f, 0f, wallFace - bounds.max.z - 0.02f);
        }

        // ---------- Lights ----------

        private static void BuildLights(Transform parent)
        {
            // Two torches on the back wall and one on the right wall, all shadowless (cheap).
            AddTorch(parent, new Vector3(1.2f, 2.3f, 9f), 0f);
            AddTorch(parent, new Vector3(5.2f, 2.3f, 9f), 0f);
            AddTorch(parent, new Vector3(11.5f, 2.3f, 2.5f), 90f);

            // Soft arcane key light in front of the Mages so their faces read against the torches.
            AddPointLight(parent, "ArcaneFill", new Vector3(3.2f, 2.8f, -2f), new Color(0.62f, 0.55f, 1f), 2.6f, 11f);
        }

        private static void AddTorch(Transform parent, Vector3 mount, float yaw)
        {
            var torch = PlaceByHeight("torch_mounted", parent, mount, yaw + 180f, 0.9f, true);
            // Back of the mount sits on the wall face.
            var bounds = WorldBounds(torch);
            var outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float depth = Mathf.Abs(Vector3.Dot(bounds.size, new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z))));
            torch.transform.position -= outward * (depth * 0.5f);
            var flameAt = mount + Vector3.up * 0.75f - outward * 0.45f;
            AddPointLight(torch.transform, "TorchLight", flameAt - outward * 0.3f, TorchColor, 3.2f, 10f);
            _torchFlames.Add(flameAt);
        }

        private static void AddPointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        // ---------- Mages ----------

        private static void BuildMages(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MageVisualBuilder.PrefabPath)
                ?? throw new System.InvalidOperationException($"Missing {MageVisualBuilder.PrefabPath}");
            var classMaterials = new Material[ClassPalette.KitCount];
            for (int kit = 0; kit < ClassPalette.KitCount; kit++)
            {
                string path = ClassTextureBuilder.ClassMaterialPath(kit);
                classMaterials[kit] = AssetDatabase.LoadAssetAtPath<Material>(path)
                    ?? throw new System.InvalidOperationException($"Missing {path}");
            }

            float[] yawJitter = { 0f, 14f, -12f };
            float[] startTimes = { 0f, 0.37f, 0.71f };
            float[] speeds = { 1f, 0.93f, 1.06f };
            // The menu composition has three placed figures, independent of the playable kit count.
            for (int kit = 0; kit < MageSpots.Length; kit++)
            {
                var mage = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                mage.name = "Mage_" + kit;
                var spot = MageSpots[kit];
                mage.transform.position = spot;
                var toCamera = CameraPosition - spot;
                toCamera.y = 0f;
                mage.transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up) *
                                          Quaternion.Euler(0f, yawJitter[kit], 0f);

                foreach (var r in mage.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!IsClassMaterial(r.sharedMaterial, classMaterials)) continue;
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = classMaterials[kit];
                    r.sharedMaterials = materials;
                }

                mage.AddComponent<MenuIdleOffset>().Configure(startTimes[kit], speeds[kit]);
            }
        }

        private static bool IsClassMaterial(Material material, Material[] classMaterials)
        {
            if (material == null) return false;
            foreach (var m in classMaterials)
                if (m == material) return true;
            return false;
        }

        // ---------- Particles ----------

        private static void BuildParticles(Transform parent)
        {
            var ember = LoadOrCreateAdditive(EmberMaterialPath, EmberTexturePath, Color.white);
            var glint = LoadOrCreateAdditive(GlintMaterialPath, GlintTexturePath, Color.white);
            var circle = LoadOrCreateAdditive(CircleMaterialPath, CircleTexturePath, new Color(0.55f, 0.42f, 1f, 0.6f));
            var flame = LoadOrCreateAdditive(FlameMaterialPath, FlameTexturePath, Color.white);
            var glow = LoadOrCreateAdditive(GlowMaterialPath, GlowTexturePath, new Color(1f, 0.55f, 0.2f, 0.45f));

            foreach (var at in _torchFlames)
            {
                BuildTorchFlame(parent, flame, at);
                BuildTorchGlow(parent, glow, at);
            }
            BuildEmbers(parent, ember);
            BuildGlints(parent, glint);
            BuildArcaneCircle(parent, circle);
        }

        private static void BuildEmbers(Transform parent, Material material)
        {
            var ps = NewSystem("Embers", parent, new Vector3(3.2f, 0.25f, 3f), material);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.2f), new Color(1f, 0.82f, 0.45f));
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.02f;

            var emission = ps.emission;
            emission.rateOverTime = 18f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            // A box emits along its local +Z; pitched -90 that points up, so local X/Y span the floor
            // (13 m wide, 9 m deep) and local Z is the thin 0.4 m layer just above it.
            shape.scale = new Vector3(13f, 9f, 0.4f);
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.15f;

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = FadeInOut(new Color(1f, 0.7f, 0.35f), new Color(1f, 0.35f, 0.12f), 0.15f, 0.65f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f));
        }

        private static void BuildTorchFlame(Transform parent, Material material, Vector3 position)
        {
            var ps = NewSystem("TorchFlame", parent, position, material);
            var main = ps.main;
            main.duration = 2f;
            main.loop = true;
            main.prewarm = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.22f), new Color(1f, 0.85f, 0.45f));
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 16f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = FadeInOut(new Color(1f, 0.85f, 0.5f), new Color(1f, 0.3f, 0.08f), 0.1f, 0.5f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        }

        /// <summary>A soft, slowly breathing halo around a torch flame (a few big, overlapping glow sprites).</summary>
        private static void BuildTorchGlow(Transform parent, Material material, Vector3 position)
        {
            var ps = NewSystem("TorchGlow", parent, position + Vector3.up * 0.1f, material);
            var main = ps.main;
            main.duration = 2f;
            main.loop = true;
            main.prewarm = true;
            main.useUnscaledTime = true;
            main.startLifetime = 1.6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.3f, 1.8f);
            main.maxParticles = 6;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 2.5f;

            var shape = ps.shape;
            shape.enabled = false;

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = FadeInOut(Color.white, Color.white, 0.4f, 0.6f);
        }

        private static void BuildGlints(Transform parent, Material material)
        {
            var ps = NewSystem("Glints", parent, new Vector3(2.8f, 1.4f, 1.2f), material);
            var main = ps.main;
            main.duration = 6f;
            main.loop = true;
            main.prewarm = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.62f, 1f), new Color(1f, 0.88f, 0.6f));
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 4f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.5f, 2.2f, 2.5f);

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = FadeInOut(Color.white, Color.white, 0.3f, 0.6f);

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        }

        private static void BuildArcaneCircle(Transform parent, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ArcaneCircle";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            var pivot = new GameObject("ArcaneCirclePivot").transform;
            pivot.SetParent(parent, false);
            pivot.position = new Vector3(2.75f, 0.02f, 1.2f);
            quad.transform.SetParent(pivot, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = Vector3.one * 5.2f;
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var spinner = pivot.gameObject.AddComponent<Spinner>();
            var so = new SerializedObject(spinner);
            so.FindProperty("degreesPerSecond").floatValue = 5f;
            so.FindProperty("unscaledTime").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ParticleSystem NewSystem(string name, Transform parent, Vector3 position, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static ParticleSystem.MinMaxGradient FadeInOut(Color start, Color end, float fadeIn, float fadeOut)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn),
                    new GradientAlphaKey(1f, fadeOut), new GradientAlphaKey(0f, 1f),
                });
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        /// <summary>URP Particles/Unlit, additive, double-sided, fogged, tinted by <paramref name="color"/>.</summary>
        private static Material LoadOrCreateAdditive(string path, string texturePath, Color color)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)
                ?? throw new System.InvalidOperationException($"Missing {texturePath}");
            var shader = Shader.Find(ParticlesUnlitShader)
                ?? throw new System.InvalidOperationException($"Shader not found: {ParticlesUnlitShader}");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            // Already set up: leave the asset untouched (no dirtying on every build or test run).
            if (material != null && material.shader == shader && material.GetTexture("_BaseMap") == texture &&
                material.GetColor("_BaseColor") == color && Mathf.Approximately(material.GetFloat("_Blend"), 2f) &&
                Mathf.Approximately(material.GetFloat("_DstBlend"), (float)BlendMode.One))
                return material;
            if (material == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- KayKit placement helpers ----------

        private static Transform NewGroup(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>Uniformly scales a KayKit piece to <paramref name="height"/> and stands its bounds' bottom centre on <paramref name="bottomCentre"/>.</summary>
        private static GameObject PlaceByHeight(string key, Transform parent, Vector3 bottomCentre, float yaw, float height,
            bool thinAxisZ = false)
        {
            var (wrapper, bounds) = Instantiate(key, parent, yaw, thinAxisZ);
            float scale = height / bounds.size.y;
            return Finish(wrapper, bounds, scale, bottomCentre);
        }

        /// <summary>Uniformly scales a flat piece to <paramref name="width"/> wide; with <paramref name="topAtY"/> its top face sits on y.</summary>
        private static GameObject PlaceByWidth(string key, Transform parent, Vector3 position, float yaw, float width, bool topAtY)
        {
            var (wrapper, bounds) = Instantiate(key, parent, yaw, false);
            float scale = width / Mathf.Max(bounds.size.x, bounds.size.z);
            var bottom = topAtY ? position - Vector3.up * (bounds.size.y * scale) : position;
            var piece = Finish(wrapper, bounds, scale, bottom);
            foreach (var r in piece.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            return piece;
        }

        private static (GameObject wrapper, Bounds bounds) Instantiate(string key, Transform parent, float yaw, bool thinAxisZ)
        {
            string path = $"{KayKitPaths.DungeonFolder}/{key}.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path)
                ?? throw new System.InvalidOperationException($"Missing dungeon piece: {path}");
            var wrapper = new GameObject(key);
            wrapper.transform.SetParent(parent, false);

            // A model-prefab instance keeps the scene small (only transform/material overrides are saved).
            // KayKit models import without colliders (KayKitImportSettings), so nothing to strip.
            var mesh = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            mesh.name = "Mesh";
            var bounds = WorldBounds(mesh);
            if (thinAxisZ && bounds.size.x < bounds.size.z)
            {
                mesh.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * mesh.transform.rotation;
                bounds = WorldBounds(mesh);
            }
            mesh.transform.SetParent(wrapper.transform, true);
            mesh.transform.position -= bounds.center;

            foreach (var renderer in mesh.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = _dungeon;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
            wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return (wrapper, new Bounds(Vector3.zero, bounds.size));
        }

        private static GameObject Finish(GameObject wrapper, Bounds bounds, float scale, Vector3 bottomCentre)
        {
            wrapper.transform.localScale = Vector3.one * scale;
            wrapper.transform.position = bottomCentre + Vector3.up * (bounds.size.y * scale * 0.5f);
            return wrapper;
        }

        private static Bounds WorldBounds(GameObject root)
        {
            bool has = false;
            var result = new Bounds();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                var matrix = filter.transform.localToWorldMatrix;
                var b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var point = matrix.MultiplyPoint3x4(corner);
                    if (!has) { result = new Bounds(point, Vector3.zero); has = true; }
                    else result.Encapsulate(point);
                }
            }
            if (!has) throw new System.InvalidOperationException($"No mesh bounds in {root.name}.");
            return result;
        }

        /// <summary>Point lights under the vignette root (test hook).</summary>
        public static List<Light> PointLights(GameObject vignette)
        {
            var result = new List<Light>();
            foreach (var light in vignette.GetComponentsInChildren<Light>(true))
                if (light.type == LightType.Point) result.Add(light);
            return result;
        }
    }
}
