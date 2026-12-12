using System;
using BuyucuArena.Feedback;
using BuyucuArena.Pickups;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the potion, crate and burst prefabs under Assets/_Project/Pickups. Bottles, crates and barrels are
    /// KayKit Dungeon Pack models (CC0); the pack has no red or blue bottle, so the colour comes from copied
    /// materials (tint plus emission). Called from <see cref="PickupSceneBuilder"/>.
    /// </summary>
    public static class PickupPrefabBuilder
    {
        public const string Folder = "Assets/_Project/Pickups";
        private const string MaterialsFolder = Folder + "/Materials";
        private const string TexturesFolder = Folder + "/Textures";
        private const string PrefabsFolder = Folder + "/Prefabs";
        private const string ParticlesUnlit = "Universal Render Pipeline/Particles/Unlit";
        private const string Lit = "Universal Render Pipeline/Lit";
        private const float BottleHeight = 0.8f;
        private const float GlowDiameter = 2.4f;
        private static readonly string[] CrateModels = { "box_large", "barrel_large", "box_stacked" };
        private static readonly Color HealthColor = new(1f, 0.22f, 0.2f);
        private static readonly Color EnergyColor = new(0.25f, 0.55f, 1f);

        public readonly struct Result
        {
            public readonly PotionVisual Potion;
            public readonly GameObject[] Crates;
            public readonly GameObject HealthBurst, EnergyBurst, CrateBurst;

            public Result(PotionVisual potion, GameObject[] crates, GameObject healthBurst, GameObject energyBurst,
                GameObject crateBurst)
            {
                Potion = potion;
                Crates = crates;
                HealthBurst = healthBurst;
                EnergyBurst = energyBurst;
                CrateBurst = crateBurst;
            }
        }

        public static Result Build()
        {
            EnsureFolder("Assets/_Project", "Pickups");
            EnsureFolder(Folder, "Materials");
            EnsureFolder(Folder, "Textures");
            EnsureFolder(Folder, "Prefabs");
            EnsureBottles();

            var glowTexture = LoadOrCreateGlowTexture(TexturesFolder + "/PotionGlow.asset");
            var healthGlow = Transparent(MaterialsFolder + "/GlowHealth.mat", glowTexture, new Color(HealthColor.r, HealthColor.g, HealthColor.b, 0.6f), true);
            var energyGlow = Transparent(MaterialsFolder + "/GlowEnergy.mat", glowTexture, new Color(EnergyColor.r, EnergyColor.g, EnergyColor.b, 0.6f), true);
            var spark = Transparent(MaterialsFolder + "/PickupSpark.mat", glowTexture, Color.white, true);
            var dust = Transparent(MaterialsFolder + "/CrateDust.mat", glowTexture, Color.white, false);
            var chip = LoadOrCreateMaterial(MaterialsFolder + "/WoodChip.mat", ParticlesUnlit);
            chip.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(chip);
            var dungeon = DungeonMaterial();
            var healthBottle = BottleMaterial(MaterialsFolder + "/PotionHealth.mat", HealthColor);
            var energyBottle = BottleMaterial(MaterialsFolder + "/PotionEnergy.mat", EnergyColor);

            var potion = BuildPotion(healthBottle, energyBottle, healthGlow, energyGlow, spark);
            var crates = new GameObject[CrateModels.Length];
            for (int i = 0; i < crates.Length; i++) crates[i] = BuildCrate(CrateModels[i], dungeon);
            var result = new Result(potion, crates,
                BuildPotionBurst("PotionBurstHealth", HealthColor, spark),
                BuildPotionBurst("PotionBurstEnergy", EnergyColor, spark),
                BuildCrateBurst(chip, dust));
            AssetDatabase.SaveAssets();
            return result;
        }

        private static void EnsureBottles()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.HealthBottleModel) != null &&
                AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.EnergyBottleModel) != null) return;
            KayKitImporter.Import();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.HealthBottleModel) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(KayKitPaths.EnergyBottleModel) == null)
                throw new InvalidOperationException(
                    "[PickupPrefabBuilder] Bottle models are missing. Download KayKit_Dungeon_Pack_1.1_FREE to the Downloads folder and run KayKitImporter.Import.");
        }

        // ------------------------------------------------------------------ potion

        private static PotionVisual BuildPotion(Material healthBottle, Material energyBottle, Material healthGlow,
            Material energyGlow, Material spark)
        {
            var root = new GameObject("Potion");
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            var spin = new GameObject("Spin").transform;
            spin.SetParent(pivot, false);
            var health = Model(KayKitPaths.HealthBottleModel, "BottleHealth", spin, healthBottle, BottleHeight, true, -BottleHeight * 0.5f);
            var energy = Model(KayKitPaths.EnergyBottleModel, "BottleEnergy", spin, energyBottle, BottleHeight, true, -BottleHeight * 0.5f);
            var glowH = GroundGlow("GlowHealth", root.transform, healthGlow);
            var glowE = GroundGlow("GlowEnergy", root.transform, energyGlow);
            var motesH = Motes("MotesHealth", root.transform, spark, HealthColor);
            var motesE = Motes("MotesEnergy", root.transform, spark, EnergyColor);

            var lightObject = new GameObject("GlowLight");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6f;
            light.intensity = 3f;
            light.color = HealthColor;
            light.shadows = LightShadows.None;

            var visual = root.AddComponent<PotionVisual>();
            var data = new SerializedObject(visual);
            data.FindProperty("pivot").objectReferenceValue = pivot;
            data.FindProperty("spin").objectReferenceValue = spin;
            data.FindProperty("healthModel").objectReferenceValue = health;
            data.FindProperty("energyModel").objectReferenceValue = energy;
            data.FindProperty("healthGlow").objectReferenceValue = glowH;
            data.FindProperty("energyGlow").objectReferenceValue = glowE;
            data.FindProperty("healthMotes").objectReferenceValue = motesH;
            data.FindProperty("energyMotes").objectReferenceValue = motesE;
            data.FindProperty("glowLight").objectReferenceValue = light;
            data.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, PrefabsFolder + "/Potion.prefab").GetComponent<PotionVisual>();
        }

        private static GameObject GroundGlow(string name, Transform parent, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(GlowDiameter, GlowDiameter, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad;
        }

        private static GameObject Motes(string name, Transform parent, Material material, Color color)
        {
            var system = NewSystem(name, parent, material, true);
            system.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            system.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 1.6f;
            main.startSpeed = 0.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startColor = new Color(color.r, color.g, color.b, 0.9f);
            main.maxParticles = 12;
            var emission = system.emission;
            emission.rateOverTime = 6f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 0f;
            shape.radius = 0.45f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(AlphaFade(Color.white, 1f, 0f));
            return system.gameObject;
        }

        // ------------------------------------------------------------------ crates

        private static GameObject BuildCrate(string modelName, Material material)
        {
            string path = KayKitPaths.DungeonFolder + "/" + modelName + ".fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                throw new InvalidOperationException("[PickupPrefabBuilder] Missing model " + path);
            float half = PickupLayout.CrateSize * 0.5f;
            var root = new GameObject("Crate_" + modelName);
            var collider = root.AddComponent<BoxCollider>();
            collider.size = Vector3.one * PickupLayout.CrateSize;
            var wrapper = new GameObject("Model").transform;
            wrapper.SetParent(root.transform, false);
            wrapper.localPosition = new Vector3(0f, -half, 0f);
            Model(path, modelName, wrapper, material, PickupLayout.CrateSize * 0.97f, false, 0f);
            var crate = root.AddComponent<BreakableCrate>();
            var data = new SerializedObject(crate);
            data.FindProperty("model").objectReferenceValue = wrapper;
            data.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, PrefabsFolder + "/Crate_" + modelName + ".prefab");
        }

        /// <summary>
        /// Instantiates a model under <paramref name="parent"/>, scales it uniformly to a target height (or
        /// largest extent), centres it on X/Z and puts its bottom at <paramref name="bottomY"/>.
        /// </summary>
        private static GameObject Model(string assetPath, string name, Transform parent, Material material,
            float target, bool byHeight, float bottomY)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.name = name;
            model.transform.SetParent(parent, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var bounds = Measure(model, parent);
            float extent = byHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float scale = extent > 0.0001f ? target / extent : 1f;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(-bounds.center.x * scale, bottomY - bounds.min.y * scale,
                -bounds.center.z * scale);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                Array.Fill(materials, material);
                renderer.sharedMaterials = materials;
            }
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            return model;
        }

        /// <summary>Bounds of the model in the parent's local space, measured at unit scale.</summary>
        private static Bounds Measure(GameObject model, Transform parent)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var world = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) world.Encapsulate(renderers[i].bounds);
            var min = parent.InverseTransformPoint(world.min);
            var max = parent.InverseTransformPoint(world.max);
            var local = new Bounds(min, Vector3.zero);
            local.Encapsulate(max);
            return local;
        }

        // ------------------------------------------------------------------ bursts

        private static GameObject BuildPotionBurst(string name, Color color, Material spark)
        {
            var root = new GameObject(name);
            var flash = NewSystem("Flash", root.transform, spark, false);
            var flashMain = flash.main;
            Burst(flash, 1, 0.3f, 0.3f, 0f, 0f, 2.4f, 2.4f);
            flashMain.startColor = Color.white;
            var flashShape = flash.shape; flashShape.enabled = false;
            Fade(flash, color, Color.white);

            var sparks = NewSystem("Sparks", root.transform, spark, false);
            Burst(sparks, 26, 0.6f, 1.1f, 1.5f, 4f, 0.12f, 0.24f);
            var sparkMain = sparks.main;
            sparkMain.gravityModifier = 0.25f;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            Fade(sparks, Color.Lerp(color, Color.white, 0.5f), color);

            var rise = NewSystem("Rise", root.transform, spark, false);
            Burst(rise, 8, 0.9f, 1.3f, 0.6f, 1.4f, 0.1f, 0.2f);
            var riseShape = rise.shape;
            riseShape.shapeType = ParticleSystemShapeType.Cone;
            riseShape.angle = 0f;
            riseShape.radius = 0.5f;
            rise.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Fade(rise, color, color);
            return EffectPrefab(root, 1.4f, PrefabsFolder + "/" + name + ".prefab");
        }

        private static GameObject BuildCrateBurst(Material chip, Material dust)
        {
            var root = new GameObject("CrateBreakBurst");
            var chips = NewSystem("WoodChips", root.transform, chip, false);
            Burst(chips, 16, 0.9f, 1.3f, 2.5f, 5.5f, 0.1f, 0.22f);
            var main = chips.main;
            main.gravityModifier = 2.4f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.38f, 0.24f, 0.12f), new Color(0.65f, 0.45f, 0.24f));
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var shape = chips.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            var spinning = chips.rotationOverLifetime;
            spinning.enabled = true;
            spinning.separateAxes = false;
            spinning.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var renderer = chips.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

            var puff = NewSystem("Dust", root.transform, dust, false);
            Burst(puff, 8, 0.6f, 0.9f, 0.8f, 1.8f, 0.7f, 1.3f);
            var puffShape = puff.shape;
            puffShape.shapeType = ParticleSystemShapeType.Sphere;
            puffShape.radius = 0.4f;
            var puffMain = puff.main;
            puffMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var tan = new Color(0.62f, 0.5f, 0.36f);
            Fade(puff, tan, tan, 0.55f);
            var grow = puff.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.3f));
            return EffectPrefab(root, 1.6f, PrefabsFolder + "/CrateBreakBurst.prefab");
        }

        private static GameObject EffectPrefab(GameObject root, float lifetime, string path)
        {
            var effect = root.AddComponent<PooledEffect>();
            var data = new SerializedObject(effect);
            data.FindProperty("lifetime").floatValue = lifetime;
            data.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, path);
        }

        private static ParticleSystem NewSystem(string name, Transform parent, Material material, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = loop;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static void Burst(ParticleSystem system, int count, float minLife, float maxLife, float minSpeed,
            float maxSpeed, float minSize, float maxSize)
        {
            var main = system.main;
            main.loop = false;
            main.duration = Mathf.Max(0.1f, maxLife);
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.maxParticles = Mathf.Max(count, 1);
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        private static void Fade(ParticleSystem system, Color from, Color to, float alpha = 1f)
        {
            var colors = system.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha, 0.4f), new GradientAlphaKey(0f, 1f) });
            colors.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static Gradient AlphaFade(Color color, float from, float to)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(from, 0.25f), new GradientAlphaKey(to, 1f) });
            return gradient;
        }

        // ------------------------------------------------------------------ assets

        private static Material DungeonMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(DungeonDressing.MaterialPath);
            if (existing != null) return existing;
            var material = LoadOrCreateMaterial(MaterialsFolder + "/CrateLit.mat", Lit);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(KayKitPaths.DungeonFolder + "/dungeon_texture.png"));
            material.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.75f, 1f));
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BottleMaterial(string path, Color tint)
        {
            var material = LoadOrCreateMaterial(path, Lit);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(KayKitPaths.DungeonFolder + "/dungeon_texture.png"));
            material.SetColor("_BaseColor", Color.Lerp(Color.white, tint, 0.55f));
            material.SetFloat("_Smoothness", 0.6f);
            material.SetFloat("_Metallic", 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", tint * 1.1f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Transparent(string path, Texture texture, Color color, bool additive)
        {
            var m = LoadOrCreateMaterial(path, ParticlesUnlit);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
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
            return m;
        }

        private static Material LoadOrCreateMaterial(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName)
                ?? throw new InvalidOperationException($"[PickupPrefabBuilder] Shader not found: {shaderName}");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader) material.shader = shader;
            return material;
        }

        private static Texture2D LoadOrCreateGlowTexture(string path)
        {
            const int size = 64;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool exists = texture != null;
            if (!exists) texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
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
                    float a = r >= 1f ? 0f : (1f - r) * (1f - r);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            if (exists) EditorUtility.SetDirty(texture);
            else AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
