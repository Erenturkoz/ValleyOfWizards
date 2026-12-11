using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Build-time helpers for turning an imported pack prefab into a gameplay-safe, project-owned
    /// effect: stripping pack scripts/lights/audio, fixing looping, measuring real extents by
    /// simulating the particles, recolouring by hue and capping particle counts. Works on clones;
    /// the pack prefabs themselves are never modified.
    /// </summary>
    public static class VfxPrefabTools
    {
        public const string FallbackMaterialPath = "Assets/_Project/VFX/Materials/FxFallback.mat";

        public static GameObject Clone(string path)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                Debug.LogWarning($"[VfxTools] Pack prefab not found: {path}");
                return null;
            }
            var clone = Object.Instantiate(source);
            clone.name = source.name;
            // Keep the authored root rotation: several pack effects (ground hits, explosions) emit
            // along local +Z and only point up because of it.
            clone.transform.SetPositionAndRotation(Vector3.zero, source.transform.rotation);
            clone.transform.localScale = Vector3.one;
            Sanitize(clone);
            return clone;
        }

        // ------------------------------------------------------------------ sanitising

        /// <summary>
        /// Removes everything a pack effect could use to interfere with gameplay or rendering:
        /// every MonoBehaviour that is not ours (Cartoon FX camera shake/lights, Magic Arsenal
        /// projectile movers), lights, audio, colliders, particle lights/collision, and renderers
        /// whose material cannot render in URP.
        /// </summary>
        public static void Sanitize(GameObject root)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                var ns = behaviour.GetType().Namespace;
                if (ns == null || !ns.StartsWith("BuyucuArena"))
                    Object.DestroyImmediate(behaviour);
            }
            foreach (var light in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light);
            foreach (var audio in root.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(audio);
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var body in root.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);

            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var collision = system.collision; collision.enabled = false;
                var trigger = system.trigger; trigger.enabled = false;
                var lights = system.lights; lights.enabled = false;
            }
            RemoveUnrenderable(root);
        }

        private static void RemoveUnrenderable(GameObject root)
        {
            var doomed = new List<GameObject>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer psr && psr.renderMode == ParticleSystemRenderMode.None)
                {
                    // Render mode None draws no quads: such a system only shows trails (or only drove
                    // the particle lights we just disabled). Light-only systems now render nothing, so
                    // drop them; trail-only ones keep their trail material and lose the unused slot 0.
                    var system = psr.GetComponent<ParticleSystem>();
                    if (system == null || !system.trails.enabled)
                    {
                        if (renderer.gameObject != root) doomed.Add(renderer.gameObject);
                        continue;
                    }
                    var slots = psr.sharedMaterials;
                    if (slots.Length > 0 && slots[0] != null && !VfxPackImporter.IsUrpCompatible(slots[0]))
                    {
                        slots[0] = null;
                        psr.sharedMaterials = slots;
                    }
                    if (!VfxPackImporter.IsUrpCompatible(psr.trailMaterial) && renderer.gameObject != root)
                        doomed.Add(renderer.gameObject);
                    continue;
                }
                bool bad = false;
                var used = renderer.sharedMaterials;
                var particle = renderer as ParticleSystemRenderer;
                // A particle renderer has a second slot for trails; pack prefabs leave it null when
                // trails are off. That empty slot is not a broken material.
                bool trails = particle != null && particle.GetComponent<ParticleSystem>().trails.enabled;
                for (int slot = 0; slot < used.Length; slot++)
                {
                    if (used[slot] == null && particle != null && slot >= 1 && !trails) continue;
                    if (!VfxPackImporter.IsUrpCompatible(used[slot])) bad = true;
                }
                if (!bad) continue;
                if (renderer.gameObject == root)
                {
                    var fallback = AssetDatabase.LoadAssetAtPath<Material>(FallbackMaterialPath);
                    if (fallback != null) renderer.sharedMaterial = fallback;
                }
                else doomed.Add(renderer.gameObject);
            }
            foreach (var go in doomed)
                if (go != null) Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ looping and lifetime

        public static void SetLoop(GameObject root, bool loop)
        {
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.loop = loop;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.None;
            }
        }

        /// <summary>Particle sizes follow the scale of the layer they sit in.</summary>
        public static void UseHierarchyScaling(GameObject root)
        {
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        }

        /// <summary>Longest particle life: how long a stopped looping effect keeps fading.</summary>
        public static float TailSeconds(GameObject root)
        {
            float tail = 0f;
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                tail = Mathf.Max(tail, MaxOf(system.main.startLifetime) / Mathf.Max(0.01f, system.main.simulationSpeed));
            return tail;
        }

        /// <summary>Time a non-looping effect needs to finish: delay + emission + longest life.</summary>
        public static float OneShotSeconds(GameObject root)
        {
            float total = 0f;
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                float speed = Mathf.Max(0.01f, main.simulationSpeed);
                total = Mathf.Max(total, (MaxOf(main.startDelay) + main.duration + MaxOf(main.startLifetime)) / speed);
            }
            return total;
        }

        public static float MaxOf(ParticleSystem.MinMaxCurve curve)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant: return curve.constant;
                case ParticleSystemCurveMode.TwoConstants: return curve.constantMax;
                default:
                    var shape = curve.mode == ParticleSystemCurveMode.TwoCurves ? curve.curveMax : curve.curve;
                    float best = 0f;
                    if (shape != null)
                        for (int i = 0; i <= 8; i++) best = Mathf.Max(best, shape.Evaluate(i / 8f));
                    return best * curve.curveMultiplier;
            }
        }

        // ------------------------------------------------------------------ measuring

        /// <summary>
        /// Horizontal radius (m) that holds 90 % of the particles over the effect's life, found by
        /// simulating every system with a fixed seed. Includes half the particle size. 0 when
        /// nothing could be measured. <paramref name="height"/> is the highest particle edge.
        /// </summary>
        public static float MeasureRadius(GameObject root, out float height)
        {
            height = 0f;
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            var distances = new List<float>(256);
            float horizon = Mathf.Clamp(Mathf.Max(TailSeconds(root) * 1.2f, 0.6f), 0.6f, 4f);
            var buffer = new ParticleSystem.Particle[2048];
            foreach (var system in systems)
            {
                bool auto = system.useAutoRandomSeed;
                system.useAutoRandomSeed = false;
                system.randomSeed = 7;
                bool world = system.main.simulationSpace == ParticleSystemSimulationSpace.World;
                for (int step = 1; step <= 8; step++)
                {
                    system.Simulate(horizon * step / 8f, false, true, true);
                    int count = system.GetParticles(buffer, buffer.Length);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 position = world ? buffer[i].position : system.transform.TransformPoint(buffer[i].position);
                        // Measure in the upright world frame: a clone keeps its authored root rotation.
                        Vector3 local = position - root.transform.position;
                        float half = buffer[i].GetCurrentSize(system) * 0.5f;
                        distances.Add(Mathf.Sqrt(local.x * local.x + local.z * local.z) + half);
                        height = Mathf.Max(height, local.y + half);
                    }
                }
                system.Clear(false);
                system.useAutoRandomSeed = auto;
            }
            if (distances.Count == 0) return 0f;
            distances.Sort();
            return distances[Mathf.Min(distances.Count - 1, Mathf.FloorToInt(distances.Count * 0.9f))];
        }

        // ------------------------------------------------------------------ recolouring

        /// <summary>Mean hue (0..1) of the saturated colours in the effect, -1 if it has none.</summary>
        public static float DominantHue(GameObject root)
        {
            double x = 0, y = 0;
            foreach (var color in AllColors(root))
            {
                Color.RGBToHSV(color, out float h, out float s, out float v);
                if (s < 0.25f) continue;
                float weight = s * Mathf.Min(v, 2f);
                x += Math.Cos(h * Math.PI * 2) * weight;
                y += Math.Sin(h * Math.PI * 2) * weight;
            }
            if (Math.Abs(x) < 1e-6 && Math.Abs(y) < 1e-6) return -1f;
            double hue = Math.Atan2(y, x) / (Math.PI * 2);
            return (float)(hue < 0 ? hue + 1 : hue);
        }

        /// <summary>Rotates every saturated particle colour so the effect's dominant hue becomes <paramref name="targetHue"/>.</summary>
        public static void ShiftHue(GameObject root, float targetHue)
        {
            float current = DominantHue(root);
            if (current < 0f) current = targetHue; // all white/grey: only the tint pass below applies
            float delta = targetHue - current;
            MapColors(root, c =>
            {
                Color.RGBToHSV(c, out float h, out float s, out float v);
                if (v < 0.05f) return c;
                // Saturated colours rotate with the effect; whites and greys take the element colour.
                float newHue = s < 0.3f ? targetHue : Mathf.Repeat(h + delta, 1f);
                var shifted = Color.HSVToRGB(newHue, Mathf.Max(s, 0.7f), v, true);
                shifted.a = c.a;
                return shifted;
            });
        }

        /// <summary>Repaints every particle colour in <paramref name="target"/>, keeping each key's brightness and alpha (for muted palettes the hue shift cannot reach).</summary>
        public static void Colorize(GameObject root, Color target) =>
            MapColors(root, c =>
            {
                float v = Mathf.Max(c.r, c.g, c.b);
                return new Color(target.r * v, target.g * v, target.b * v, c.a);
            });

        /// <summary>Multiplies RGB of every particle colour (darken smoke, tint white effects).</summary>
        public static void Multiply(GameObject root, Color tint) =>
            MapColors(root, c => new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a * tint.a));

        private static IEnumerable<Color> AllColors(GameObject root)
        {
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                foreach (var c in GradientColors(system.main.startColor)) yield return c;
                var over = system.colorOverLifetime;
                if (over.enabled) foreach (var c in GradientColors(over.color)) yield return c;
            }
        }

        private static IEnumerable<Color> GradientColors(ParticleSystem.MinMaxGradient g)
        {
            switch (g.mode)
            {
                case ParticleSystemGradientMode.Color: yield return g.color; break;
                case ParticleSystemGradientMode.TwoColors: yield return g.colorMin; yield return g.colorMax; break;
                case ParticleSystemGradientMode.Gradient:
                case ParticleSystemGradientMode.RandomColor:
                    if (g.gradient != null) foreach (var k in g.gradient.colorKeys) yield return k.color;
                    break;
                case ParticleSystemGradientMode.TwoGradients:
                    if (g.gradientMin != null) foreach (var k in g.gradientMin.colorKeys) yield return k.color;
                    if (g.gradientMax != null) foreach (var k in g.gradientMax.colorKeys) yield return k.color;
                    break;
            }
        }

        private static void MapColors(GameObject root, Func<Color, Color> map)
        {
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.startColor = Map(main.startColor, map);
                var over = system.colorOverLifetime;
                if (over.enabled) over.color = Map(over.color, map);
                var bySpeed = system.colorBySpeed;
                if (bySpeed.enabled) bySpeed.color = Map(bySpeed.color, map);
                var trails = system.trails;
                if (trails.enabled)
                {
                    trails.colorOverLifetime = Map(trails.colorOverLifetime, map);
                    trails.colorOverTrail = Map(trails.colorOverTrail, map);
                }
            }
            foreach (var trail in root.GetComponentsInChildren<TrailRenderer>(true))
                trail.colorGradient = MapGradient(trail.colorGradient, map);
        }

        private static ParticleSystem.MinMaxGradient Map(ParticleSystem.MinMaxGradient g, Func<Color, Color> map)
        {
            switch (g.mode)
            {
                case ParticleSystemGradientMode.Color: g.color = map(g.color); break;
                case ParticleSystemGradientMode.TwoColors: g.colorMin = map(g.colorMin); g.colorMax = map(g.colorMax); break;
                case ParticleSystemGradientMode.Gradient:
                case ParticleSystemGradientMode.RandomColor: g.gradient = MapGradient(g.gradient, map); break;
                case ParticleSystemGradientMode.TwoGradients:
                    g.gradientMin = MapGradient(g.gradientMin, map);
                    g.gradientMax = MapGradient(g.gradientMax, map);
                    break;
            }
            return g;
        }

        private static Gradient MapGradient(Gradient source, Func<Color, Color> map)
        {
            if (source == null) return null;
            var keys = source.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = map(keys[i].color);
            var copy = new Gradient { mode = source.mode };
            copy.SetKeys(keys, source.alphaKeys);
            return copy;
        }

        // ------------------------------------------------------------------ density and shape

        /// <summary>
        /// Keeps each system at <paramref name="perSystem"/> particles and the effect at
        /// <paramref name="total"/>, thinning the emission rate and bursts by the same factor so
        /// the look is the same, only sparser.
        /// </summary>
        public static void CapParticles(GameObject root, int perSystem, int total)
        {
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            long sum = 0;
            foreach (var system in systems) sum += Mathf.Min(system.main.maxParticles, perSystem);
            float share = sum > total ? (float)total / sum : 1f;
            foreach (var system in systems)
            {
                var main = system.main;
                int allowed = Mathf.Max(4, Mathf.FloorToInt(Mathf.Min(main.maxParticles, perSystem) * share));
                if (allowed >= main.maxParticles) continue;
                float factor = (float)allowed / main.maxParticles;
                ScaleEmission(system, factor);
                main.maxParticles = allowed;
            }
        }

        public static void ScaleEmission(GameObject root, float factor)
        {
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                ScaleEmission(system, factor);
        }

        private static void ScaleEmission(ParticleSystem system, float factor)
        {
            var emission = system.emission;
            emission.rateOverTimeMultiplier *= factor;
            emission.rateOverDistanceMultiplier *= factor;
            int count = emission.burstCount;
            if (count == 0) return;
            var bursts = new ParticleSystem.Burst[count];
            emission.GetBursts(bursts);
            for (int i = 0; i < count; i++)
            {
                bursts[i].minCount = (short)Mathf.Max(1, Mathf.RoundToInt(bursts[i].minCount * factor));
                bursts[i].maxCount = (short)Mathf.Max(bursts[i].minCount, Mathf.RoundToInt(bursts[i].maxCount * factor));
            }
            emission.SetBursts(bursts);
        }

        /// <summary>
        /// Replaces every shape with a flat disc of <paramref name="radius"/> metres that emits
        /// straight up (or straight down), so the effect spreads over an area of that size
        /// without scaling the particles. Emission is thinned or thickened with the area.
        /// </summary>
        public static void ToDiscEmitters(GameObject root, float radius, bool down, float sourceRadius)
        {
            float areaFactor = sourceRadius > 0.05f ? Mathf.Clamp((radius * radius) / (sourceRadius * sourceRadius), 0.1f, 40f) : 1f;
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var position = system.transform.localPosition;
                system.transform.localPosition = new Vector3(0f, position.y, 0f);
                system.transform.localRotation = Quaternion.Euler(down ? 90f : -90f, 0f, 0f);
                var shape = system.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 5f;
                shape.radius = radius;
                shape.radiusThickness = 1f;
                shape.arc = 360f;
                shape.position = Vector3.zero;
                shape.rotation = Vector3.zero;
                shape.scale = Vector3.one;
                ScaleEmission(system, areaFactor);
                var main = system.main;
                main.maxParticles = Mathf.CeilToInt(main.maxParticles * areaFactor) + 8;
            }
        }

        public static void SetSortingBoost(GameObject root, int order)
        {
            foreach (var renderer in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                renderer.sortingOrder = order;
        }
    }
}
