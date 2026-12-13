using System;
using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Water and Earth class effects: opaque rock chunks (generated low-poly meshes, a noise texture and a
    /// lit opaque particle material), ground cracks, liquid splashes and ripples, telegraphs in class colours
    /// and the hazard-free Shallows zone. Casts, projectiles and links come from the shared readability pass
    /// (see <see cref="Looks"/>); this file adds impacts, telegraphs, decor and the zone.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        private const float HueTeal = 0.465f, HueClay = 0.089f;
        private static readonly Color EarthClay = new(0.75f, 0.56f, 0.33f, 1f);

        private const string MeshesFolder = EffectsFolder + "/Meshes";
        private const string RockTexturePath = TexturesFolder + "/RockNoise.asset";
        private const string CrackTexturePath = TexturesFolder + "/GroundCracks.asset";
        private const string RockMaterialPath = MaterialsFolder + "/RockChunk.mat";
        private const string RockBodyMaterialPath = MaterialsFolder + "/RockBody.mat";
        private const string CrackMaterialPath = MaterialsFolder + "/GroundCracks.mat";
        private const string WaterTelegraphMaterialPath = MaterialsFolder + "/WaterTelegraph.mat";
        private const string EarthTelegraphMaterialPath = MaterialsFolder + "/EarthTelegraph.mat";
        private const string ShallowsDiscMaterialPath = MaterialsFolder + "/ShallowsDisc.mat";

        private static Material _rRock, _rCrack;
        private static Mesh[] _rockMeshes;

        // ------------------------------------------------------------------ shared assets

        private static void PrepareEarthAssets()
        {
            EnsureFolder(EffectsFolder, "Meshes");
            var rockTexture = LoadOrCreateColorTexture(RockTexturePath, 64, TextureWrapMode.Repeat, RockPixel);
            _rRock = LoadOrCreateMaterial(RockMaterialPath, ParticlesLitShader);
            SetupOpaque(_rRock, rockTexture, Color.white);

            var crackTexture = LoadOrCreateColorTexture(CrackTexturePath, 256, TextureWrapMode.Clamp, CrackPixelMap());
            _rCrack = LoadOrCreateMaterial(CrackMaterialPath, ParticlesUnlitShader);
            SetupTransparent(_rCrack, additiveBlend: false, crackTexture, Color.white);

            _rockMeshes = new[]
            {
                BuildRockMesh(MeshesFolder + "/RockChunkA.asset", 11, new Vector3(1f, 0.8f, 0.9f)),
                BuildRockMesh(MeshesFolder + "/RockChunkB.asset", 29, new Vector3(1.1f, 0.65f, 0.8f)),
                BuildRockMesh(MeshesFolder + "/RockChunkC.asset", 47, new Vector3(0.85f, 1f, 0.95f)),
            };
        }

        private const string ParticlesLitShader = "Universal Render Pipeline/Particles/Lit";

        private static void SetupOpaque(Material m, Texture texture, Color color)
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetFloat("_Smoothness", 0.1f);
            m.SetFloat("_Metallic", 0f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = (int)RenderQueue.Geometry;
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
        }

        private static Color32 RockPixel(float u, float v)
        {
            float broad = Mathf.PerlinNoise(u * 4f + 3.1f, v * 4f + 7.7f);
            float fine = Mathf.PerlinNoise(u * 13f, v * 13f);
            float speck = Mathf.PerlinNoise(u * 40f + 9f, v * 40f) > 0.72f ? 0.18f : 0f;
            float g = Mathf.Clamp01(0.55f + broad * 0.3f + fine * 0.18f - speck);
            byte b = (byte)Mathf.RoundToInt(g * 255f);
            return new Color32(b, b, b, 255);
        }

        /// <summary>Radial fissures: a few long jagged cracks with side branches, thick at the middle, white on transparent.</summary>
        private static Func<float, float, Color32> CrackPixelMap()
        {
            var rng = new System.Random(5);
            var segments = new System.Collections.Generic.List<Vector4>();
            var widths = new System.Collections.Generic.List<Vector2>();
            const int main = 11;
            for (int i = 0; i < main; i++)
            {
                float angle = (i + (float)(rng.NextDouble() - 0.5) * 0.5f) * Mathf.PI * 2f / main;
                Vector2 at = Vector2.zero;
                float length = 0.72f + (float)rng.NextDouble() * 0.25f;
                int steps = 7;
                for (int s = 0; s < steps; s++)
                {
                    angle += (float)(rng.NextDouble() - 0.5) * 0.5f;
                    Vector2 next = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (length / steps);
                    float t0 = s / (float)steps, t1 = (s + 1) / (float)steps;
                    segments.Add(new Vector4(at.x, at.y, next.x, next.y));
                    widths.Add(new Vector2(Mathf.Lerp(0.045f, 0.012f, t0), Mathf.Lerp(0.045f, 0.012f, t1)));
                    if (s == 2 || s == 4)
                    {
                        float bAngle = angle + (rng.NextDouble() > 0.5 ? 0.9f : -0.9f);
                        Vector2 bEnd = next + new Vector2(Mathf.Cos(bAngle), Mathf.Sin(bAngle)) * 0.2f;
                        segments.Add(new Vector4(next.x, next.y, bEnd.x, bEnd.y));
                        widths.Add(new Vector2(0.02f, 0.006f));
                    }
                    at = next;
                }
            }
            return (u, v) =>
            {
                var p = new Vector2(u, v);
                float best = 0f;
                for (int i = 0; i < segments.Count; i++)
                {
                    var s = segments[i];
                    Vector2 a = new(s.x, s.y), b = new(s.z, s.w);
                    Vector2 ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                    float d = Vector2.Distance(p, a + ab * t);
                    float w = Mathf.Lerp(widths[i].x, widths[i].y, t);
                    best = Mathf.Max(best, Mathf.Clamp01(1.4f - d / w));
                }
                float edge = 1f - Mathf.SmoothStep(0.8f, 1f, p.magnitude);
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(best) * edge * 255f);
                return new Color32(255, 255, 255, alpha);
            };
        }

        private static Texture2D LoadOrCreateColorTexture(string path, int size, TextureWrapMode wrap, Func<float, float, Color32> pixel)
        {
            // Maps (0..1, 0..1) for the rock noise and (-1..1, -1..1) for the cracks: the callers pick their own domain.
            bool centred = path == CrackTexturePath;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool exists = texture != null;
            if (exists && (texture.width != size || texture.height != size || texture.format != TextureFormat.RGBA32))
                texture.Reinitialize(size, size, TextureFormat.RGBA32, true);
            if (!exists)
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = System.IO.Path.GetFileNameWithoutExtension(path);
            texture.wrapMode = wrap;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    pixels[y * size + x] = centred ? pixel(u * 2f - 1f, v * 2f - 1f) : pixel(u, v);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            if (exists) EditorUtility.SetDirty(texture);
            else AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        /// <summary>Jittered icosahedron with flat faces: a chunky rock, deterministic per seed.</summary>
        private static Mesh BuildRockMesh(string path, int seed, Vector3 squash)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var corners = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            var rng = new System.Random(seed);
            for (int i = 0; i < corners.Length; i++)
            {
                float r = 0.62f + (float)rng.NextDouble() * 0.38f;
                var c = corners[i].normalized * r * 0.5f;
                corners[i] = new Vector3(c.x * squash.x, c.y * squash.y, c.z * squash.z);
            }
            var faces = new[]
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            var vertices = new Vector3[faces.Length];
            var normals = new Vector3[faces.Length];
            var uvs = new Vector2[faces.Length];
            var triangles = new int[faces.Length];
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = corners[faces[f]], b = corners[faces[f + 1]], c = corners[faces[f + 2]];
                var normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, a + b + c) < 0f) { (b, c) = (c, b); normal = -normal; }
                vertices[f] = a; vertices[f + 1] = b; vertices[f + 2] = c;
                for (int k = 0; k < 3; k++)
                {
                    normals[f + k] = normal;
                    triangles[f + k] = f + k;
                    var v = vertices[f + k];
                    uvs[f + k] = new Vector2(v.x + v.z * 0.5f + 0.5f, v.y + v.z * 0.5f + 0.5f);
                }
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool exists = mesh != null;
            if (!exists) mesh = new Mesh();
            mesh.Clear();
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            if (exists) EditorUtility.SetDirty(mesh);
            else AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ------------------------------------------------------------------ particle helpers (rock, dust, water)

        /// <summary>Burst of opaque spinning rock chunks. <paramref name="local"/> keeps them in the cast's local space.</summary>
        private static ParticleSystem RockBurst(Transform parent, string name, Palette p, int count, Vector2 life,
            Vector2 speed, Vector2 size, float gravity, float delay = 0f, bool local = false)
        {
            var ps = CreateSystem(name, parent, _rRock);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.SetMeshes(_rockMeshes);
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.enableGPUInstancing = true;
            var main = ps.main;
            ConfigureBurstMain(ref main, life.x, life.y, speed.x, speed.y, size.x, size.y);
            main.gravityModifier = gravity;
            main.startDelay = delay;
            if (local) main.duration = 0.05f;
            main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(p.Core, p.Mid, 0.55f), Color.Lerp(p.Mid, p.Edge, 0.6f));
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
            spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            SetBurst(ps, count);
            SetSphereShape(ps, 0.15f);
            var shrink = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f));
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, shrink);
            return ps;
        }

        private static ParticleSystem DustBurst(Transform parent, string name, Palette p, int count, Vector2 life,
            Vector2 speed, Vector2 size, float delay = 0f, float alpha = 0.6f, bool local = false)
        {
            var ps = CreateSystem(name, parent, K.Smoke);
            var main = ps.main;
            ConfigureBurstMain(ref main, life.x, life.y, speed.x, speed.y, size.x, size.y);
            main.gravityModifier = -0.04f;
            main.startDelay = delay;
            if (local)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.duration = 0.05f;
            }
            SetBurst(ps, count);
            SetSphereShape(ps, 0.25f);
            var sand = Color.Lerp(p.Core, p.Mid, 0.5f);
            SetColorOverLifetime(ps, Gradient2(sand, p.Edge, alpha, 0f));
            SetSizeOverLifetime(ps, 0.5f, 1.3f);
            AddDrag(ps, 2.5f);
            return ps;
        }

        private static ParticleSystem Droplets(Transform parent, string name, Palette p, int count, Vector2 speed, Vector2 size,
            float cone, float gravity, float delay = 0f, float radius = 0.1f)
        {
            var ps = Burst(name, parent, _rGlow, count, new Vector2(0.45f, 0.8f), speed, size,
                Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f), 1f, 0.3f, gravity);
            var main = ps.main;
            main.startDelay = delay;
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = radius;
            Stretch(ps, 1.8f, 0.07f);
            return ps;
        }

        /// <summary>Rings that grow across the water from the centre, one per delay step.</summary>
        private static void Ripples(Transform parent, Palette p, float radius, int rings, float gap, float life)
        {
            for (int i = 0; i < rings; i++)
            {
                var ring = Ring(parent, _rRing, radius * 2f, life, p.Core, p.Mid, 0.15f, 1f);
                ring.name = "Ripple_" + i;
                var main = ring.main;
                main.startDelay = i * gap;
                SetColorOverLifetime(ring, Gradient2(p.Core, p.Mid, 0.9f - i * 0.15f, 0f));
            }
        }

        private static void Horizontal(ParticleSystem ps) =>
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

        /// <summary>Particles leave the rim of a flat circle outward in the ground plane.</summary>
        private static void RingShape(ParticleSystem ps, float radius, float thickness = 0f)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = thickness;
            shape.arc = 360f;
            shape.rotation = new Vector3(90f, 0f, 0f);
        }

        private static void Crack(Transform parent, Palette p, float radius, float delay, float life)
        {
            var cracks = CreateSystem("Cracks", parent, _rCrack);
            var main = cracks.main;
            ConfigureBurstMain(ref main, life, life, 0f, 0f, radius * 2.1f, radius * 2.1f);
            main.startDelay = delay;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            SetBurst(cracks, 1);
            DisableShape(cracks);
            Horizontal(cracks);
            cracks.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var colour = new Gradient();
            colour.SetKeys(
                new[] { new GradientColorKey(p.Core, 0f), new GradientColorKey(p.Edge, 0.2f), new GradientColorKey(p.Edge, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(0f, 1f) });
            SetColorOverLifetime(cracks, colour);
            SetSizeOverLifetime(cracks, 0.55f, 1f);
        }

        // ------------------------------------------------------------------ projectile styles

        private static void AddRockCore(GameObject root, Palette p, float size, Material glow)
        {
            var holder = new GameObject("Rock");
            holder.transform.SetParent(root.transform, false);
            var spinner = holder.AddComponent<Spinner>();
            SetField(spinner, "degreesPerSecond", prop => prop.floatValue = 420f);
            var body = new GameObject("Body");
            body.transform.SetParent(holder.transform, false);
            body.transform.localRotation = Quaternion.Euler(20f, 0f, 35f);
            body.transform.localScale = Vector3.one * size * 2.4f;
            body.AddComponent<MeshFilter>().sharedMesh = _rockMeshes[0];
            var renderer = body.AddComponent<MeshRenderer>();
            // Property blocks are not saved in prefabs, so the clay tint lives in its own material asset.
            var bodyMaterial = LoadOrCreateMaterial(RockBodyMaterialPath, ParticlesLitShader);
            SetupOpaque(bodyMaterial, _rRock.mainTexture as Texture2D, Color.Lerp(p.Mid, p.Core, 0.25f));
            renderer.sharedMaterial = bodyMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var dust = CreateSystem("DustTrail", root.transform, K.Smoke);
            var main = dust.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 1.6f, size * 2.6f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var emission = dust.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 7f;
            SetSphereShape(dust, size * 0.3f);
            SetColorOverLifetime(dust, Gradient2(Color.Lerp(p.Core, p.Mid, 0.5f), p.Edge, 0.55f, 0f));
            SetSizeOverLifetime(dust, 0.6f, 1.4f);

            var shed = CreateSystem("ShedChunks", root.transform, _rRock);
            var shedRenderer = shed.GetComponent<ParticleSystemRenderer>();
            shedRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            shedRenderer.SetMeshes(_rockMeshes);
            shedRenderer.alignment = ParticleSystemRenderSpace.World;
            main = shed.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.25f, size * 0.5f);
            main.gravityModifier = 2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(p.Mid, p.Edge);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.maxParticles = 40;
            emission = shed.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 5f;
            SetSphereShape(shed, size * 0.3f);
        }

        private static void AddDroplets(GameObject root, Palette p, Material glow, float size)
        {
            var drops = CreateSystem("Droplets", root.transform, glow);
            var main = drops.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.25f, size * 0.5f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            var emission = drops.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 11f;
            SetSphereShape(drops, size * 0.35f);
            SetColorOverLifetime(drops, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            SetSizeOverLifetime(drops, 1f, 0.3f);
        }

        // ------------------------------------------------------------------ cast signatures: water

        private static void BeadSpit(Transform t, Palette p)
        {
            var streak = Part(t, "Bead_Streak", _rGlow, 0f, 4, 0.16f, 0.24f, 18f, 24f, 0.16f, 0.22f, Hot(p), 1f, 0.4f);
            Cone(streak, 3f, 0.03f, Vector3.zero); StretchAlong(streak, 5f);
            var drops = Part(t, "Bead_Drops", _rGlow, 0f, 9, 0.3f, 0.45f, 3f, 6f, 0.08f, 0.13f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.5f);
            Cone(drops, 24f, 0.06f, Vector3.zero);
            var main = drops.main; main.gravityModifier = 1.6f;
            Part(t, "Bead_Core", _rCore, 0f, 1, 0.14f, 0.14f, 0f, 0f, 0.5f, 0.5f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
        }

        private static void DrawIn(Transform t, Palette p)
        {
            var streams = Part(t, "Draw_Streams", _rGlow, 0f, 22, 0.24f, 0.3f, -6f, -4.5f, 0.08f, 0.12f, Hot(p), 1f, 0.6f);
            DiscEdge(streams, 1.4f); StretchAlong(streams, 3f); Orbit(streams, 5f);
            var bubbles = Part(t, "Draw_Bubbles", _rCore, 0.05f, 10, 0.4f, 0.55f, 1f, 2f, 0.1f, 0.17f, Gradient2(p.Core, p.Mid, 0.9f, 0f), 1f, 0.6f);
            Cone(bubbles, 18f, 0.25f, new Vector3(-90f, 0f, 0f));
            var main = bubbles.main; main.gravityModifier = -0.15f;
            var eddy = Part(t, "Draw_Eddy", K.Twirl, 0f, 2, 0.32f, 0.32f, 0f, 0f, 1.5f, 1.5f, Gradient2(p.Mid, p.Edge, 0.8f, 0f), 1f, 0.4f);
            FaceLocal(eddy);
            var spin = eddy.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-7f, -5f);
        }

        private static void PuddleDrop(Transform t, Palette p)
        {
            var pour = Part(t, "Pour_Stream", _rGlow, 0f, 12, 0.36f, 0.5f, 4f, 6f, 0.1f, 0.15f, Hot(p), 1f, 0.7f);
            Cone(pour, 9f, 0.05f, new Vector3(-24f, 0f, 0f)); StretchAlong(pour, 2.5f, 0.1f);
            var m = pour.main; m.gravityModifier = 1.8f;
            for (int i = 0; i < 3; i++)
            {
                var ring = Part(t, "Ripple_" + i, _rRing, 0.18f + 0.16f * i, 1, 0.35f, 0.35f, 0f, 0f, 2.2f + 0.4f * i, 2.2f + 0.4f * i,
                    Gradient2(p.Core, p.Mid, 0.95f - i * 0.15f, 0f), 0.2f, 1f);
                Horizontal(ring);
                ring.transform.localPosition = new Vector3(0f, -1.2f, 1.5f);
            }
            var foam = Part(t, "Foam_Glint", K.Glint, 0.2f, 6, 0.3f, 0.45f, 0.5f, 1.2f, 0.2f, 0.3f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
            SetSphereShape(foam, 0.35f);
            foam.transform.localPosition = new Vector3(0f, -1.1f, 1.5f);
        }

        private static void FoamHalo(Transform t, Palette p)
        {
            var halo = Part(t, "Halo_Ring", _rRing, 0f, 1, 0.3f, 0.3f, 0f, 0f, 2.6f, 2.6f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.1f, 1f);
            Horizontal(halo);
            var beads = Part(t, "Halo_Beads", _rCore, 0f, 26, 0.3f, 0.4f, 3.5f, 5f, 0.12f, 0.2f, Hot(p), 1f, 0.4f);
            RingShape(beads, 0.25f);
            var foam = Part(t, "Halo_Foam", K.Smoke, 0.04f, 10, 0.35f, 0.45f, 2f, 3f, 0.5f, 0.8f, Gradient2(p.Core, p.Mid, 0.55f, 0f), 0.6f, 1.2f);
            RingShape(foam, 0.35f, 0.2f);
        }

        private static void TideSurge(Transform t, Palette p)
        {
            var up = new Vector3(-90f, 0f, 0f);
            var column = Part(t, "Surge_Column", _rGlow, 0f, 0, 0.45f, 0.6f, 9f, 13f, 0.24f, 0.36f, Hot(p), 1f, 0.5f);
            Cone(column, 13f, 0.3f, up); StretchAlong(column, 3.5f); Stream(column, 130f, 0.3f, 70);
            var foam = Part(t, "Surge_Foam", K.Smoke, 0f, 0, 0.5f, 0.7f, 2f, 3.5f, 1f, 1.5f, Gradient2(p.Core, p.Mid, 0.55f, 0f), 0.6f, 1.3f);
            Cone(foam, 38f, 0.5f, up); Stream(foam, 40f, 0.25f, 24);
            for (int i = 0; i < 2; i++)
            {
                var ring = Part(t, "Surge_Ring_" + i, _rRing, 0.12f * i, 1, 0.34f, 0.34f, 0f, 0f, 5f + i, 5f + i, Gradient2(p.Core, p.Mid, 0.95f, 0f), 0.2f, 1f);
                Horizontal(ring);
                ring.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            }
            var crest = Part(t, "Surge_Crest", _rCore, 0.05f, 34, 0.4f, 0.55f, 5f, 8f, 0.14f, 0.24f, Hot(p), 1f, 0.4f);
            RingShape(crest, 0.9f, 0.1f);
            var m = crest.main; m.gravityModifier = 1.2f;
            crest.transform.localPosition = new Vector3(0f, -1.1f, 0f);
        }

        // ------------------------------------------------------------------ cast signatures: earth

        private static void PebbleFlick(Transform t, Palette p)
        {
            var chunk = RockBurst(t, "Flick_Chunks", p, Boost(4), new Vector2(0.45f, 0.6f), new Vector2(8f, 12f), new Vector2(0.34f, 0.46f) * SizeBoost, 0.5f, 0f, true);
            Cone(chunk, 12f, 0.04f, Vector3.zero);
            var dust = DustBurst(t, "Flick_Dust", p, 5, new Vector2(0.4f, 0.55f), new Vector2(1.5f, 3f), new Vector2(0.7f, 1.0f) * SizeBoost, 0f, 0.6f, true);
            Cone(dust, 25f, 0.08f, Vector3.zero);
            Part(t, "Flick_Core", _rCore, 0f, 1, 0.12f, 0.12f, 0f, 0f, 0.4f, 0.4f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
        }

        private static void HammerSlam(Transform t, Palette p)
        {
            var up = new Vector3(-90f, 0f, 0f);
            var chunks = RockBurst(t, "Slam_Chunks", p, Boost(7), new Vector2(0.5f, 0.7f), new Vector2(4f, 7f), new Vector2(0.18f, 0.32f) * SizeBoost, 2.4f, 0f, true);
            Cone(chunks, 32f, 0.2f, up);
            var dust = DustBurst(t, "Slam_Dust", p, 8, new Vector2(0.4f, 0.55f), new Vector2(1f, 2.5f), new Vector2(0.6f, 0.9f) * SizeBoost, 0.08f, 0.6f, true);
            SetSphereShape(dust, 0.5f);
            var shock = Part(t, "Slam_Shock", _rRing, 0.14f, 1, 0.26f, 0.26f, 0f, 0f, 3f, 3f, Gradient2(p.Core, p.Mid, 0.9f, 0f), 0.2f, 1f);
            Horizontal(shock);
            shock.transform.localPosition = new Vector3(0f, -1.2f, 0.5f);
        }

        private static void FaultRip(Transform t, Palette p)
        {
            var crack = CreateSystem("Rip_Crack", t, _rCrack);
            var main = crack.main;
            ConfigureBurstMain(ref main, 0.7f, 0.7f, 0f, 0f, 3.2f, 3.2f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.duration = 0.05f;
            main.startDelay = 0.04f;
            SetBurst(crack, 1);
            DisableShape(crack);
            Horizontal(crack);
            crack.transform.localPosition = new Vector3(0f, -1.25f, 1.7f);
            SetColorOverLifetime(crack, Gradient2(p.Core, p.Edge, 1f, 0f));
            SetSizeOverLifetime(crack, 0.4f, 1f);
            var spikes = RockBurst(t, "Rip_Spikes", p, Boost(6), new Vector2(0.45f, 0.6f), new Vector2(5f, 8f), new Vector2(0.18f, 0.3f) * SizeBoost, 3f, 0.08f, true);
            Cone(spikes, 14f, 0.5f, new Vector3(-90f, 25f, 0f));
            spikes.transform.localPosition = new Vector3(0f, -1.2f, 1.2f);
            var dust = DustBurst(t, "Rip_Dust", p, 7, new Vector2(0.35f, 0.5f), new Vector2(1.5f, 3f), new Vector2(0.5f, 0.8f) * SizeBoost, 0.1f, 0.55f, true);
            DiscEdge(dust, 0.4f);
            dust.transform.localPosition = new Vector3(0f, -1.1f, 1.5f);
        }

        private static void RubbleFan(Transform t, Palette p)
        {
            for (int i = -1; i <= 1; i++)
            {
                var pellet = RockBurst(t, "Rubble_" + (i + 1), p, Boost(2), new Vector2(0.3f, 0.45f), new Vector2(13f, 18f), new Vector2(0.3f, 0.4f) * SizeBoost, 0.5f, 0f, true);
                Cone(pellet, 1.5f, 0.02f, new Vector3(0f, i * 10f, 0f)); // matches the 10° volley spread
            }
            var dust = DustBurst(t, "Rubble_Dust", p, 5, new Vector2(0.4f, 0.55f), new Vector2(1f, 2.5f), new Vector2(0.7f, 1.0f) * SizeBoost, 0f, 0.55f, true);
            SetSphereShape(dust, 0.2f);
        }

        private static void CaveIn(Transform t, Palette p)
        {
            var fall = RockBurst(t, "Cave_Chunks", p, Boost(9), new Vector2(0.4f, 0.55f), new Vector2(0f, 1.5f), new Vector2(0.16f, 0.3f) * SizeBoost, 3.2f, 0.06f, true);
            Cone(fall, 32f, 0.8f, new Vector3(90f, 0f, 0f));
            fall.transform.localPosition = new Vector3(0f, 1.4f, 0.6f);
            var dust = DustBurst(t, "Cave_Dust", p, 9, new Vector2(0.4f, 0.55f), new Vector2(1.5f, 2.5f), new Vector2(0.6f, 0.9f) * SizeBoost, 0.3f, 0.55f, true);
            RingShape(dust, 0.5f, 1f);
            dust.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            var ring = Part(t, "Cave_Ring", _rRing, 0.3f, 1, 0.24f, 0.24f, 0f, 0f, 2.6f, 2.6f, Gradient2(p.Core, p.Mid, 0.85f, 0f), 0.2f, 1f);
            Horizontal(ring);
            ring.transform.localPosition = new Vector3(0f, -1.2f, 0f);
        }

        private static void QuakeRupture(Transform t, Palette p)
        {
            var up = new Vector3(-90f, 0f, 0f);
            var crack = CreateSystem("Rupture_Cracks", t, _rCrack);
            var main = crack.main;
            ConfigureBurstMain(ref main, 0.8f, 0.8f, 0f, 0f, 7f, 7f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.duration = 0.05f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            SetBurst(crack, 1);
            DisableShape(crack);
            Horizontal(crack);
            crack.transform.localPosition = new Vector3(0f, -1.25f, 0f);
            SetColorOverLifetime(crack, Gradient2(p.Core, p.Edge, 1f, 0f));
            SetSizeOverLifetime(crack, 0.4f, 1f);
            for (int i = 0; i < 2; i++)
            {
                var shock = Part(t, "Rupture_Shock_" + i, _rRing, 0.1f * i, 1, 0.34f, 0.34f, 0f, 0f, 6f + i * 1.5f, 6f + i * 1.5f,
                    Gradient2(p.Core, p.Mid, 0.9f, 0f), 0.15f, 1f);
                Horizontal(shock);
                shock.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            }
            var chunks = RockBurst(t, "Rupture_Chunks", p, Boost(16), new Vector2(0.6f, 0.9f), new Vector2(5f, 9f), new Vector2(0.2f, 0.4f) * SizeBoost, 2.6f, 0.05f, true);
            Cone(chunks, 24f, 0.9f, up);
            chunks.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            var dust = DustBurst(t, "Rupture_Dust", p, 12, new Vector2(0.5f, 0.7f), new Vector2(2f, 4f), new Vector2(0.9f, 1.4f) * SizeBoost, 0.08f, 0.6f, true);
            RingShape(dust, 0.8f, 1f);
            dust.transform.localPosition = new Vector3(0f, -1.1f, 0f);
        }

        // ------------------------------------------------------------------ impacts, telegraphs, zone

        private static void ApplyWaterEarthVfx(ElementCatalog catalog)
        {
            if (_rRock == null) PrepareEarthAssets();
            var telegraphTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TelegraphTexturePath);
            var softDisc = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftDiscTexturePath);
            var waterTelegraph = LoadOrCreateMaterial(WaterTelegraphMaterialPath, UnlitShader);
            SetupTransparent(waterTelegraph, additiveBlend: false, telegraphTex, new Color(0.17f, 0.78f, 0.65f, 0.95f));
            var earthTelegraph = LoadOrCreateMaterial(EarthTelegraphMaterialPath, UnlitShader);
            SetupTransparent(earthTelegraph, additiveBlend: false, telegraphTex, new Color(0.75f, 0.56f, 0.33f, 0.95f));
            var shallowsDisc = LoadOrCreateMaterial(ShallowsDiscMaterialPath, UnlitShader);
            SetupTransparent(shallowsDisc, additiveBlend: false, softDisc, new Color(0.17f, 0.78f, 0.65f, 0.34f));

            var water = PaletteWater;
            var earth = PaletteEarth;
            var runeWater = SaveVfx(Fx("Decor_RuneWater", Playback.Loop, 0f,
                C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(0.95f).Tint(HueTeal)));
            var runeEarth = SaveVfx(Fx("Decor_RuneEarth", Playback.Loop, 0f,
                C("Magic Misc/CFXR3 Magic Aura A (Runic)").Fit(0.95f).Paint(EarthClay)));

            // ---- water
            var bead = LoadSpell(SpellsFolder + "/WaterBead.asset");
            SetSpell(bead, null, null, SaveVfx(WithBurst(WaterFx("WaterBead_Impact", 1f, 18, 1.1f,
                C("Liquids/CFXR Water Splash (Smaller)").Fit(1f).Tint(HueTeal)), water, 1.3f, 22, 0f)), null);

            var undertow = LoadSpell(SpellsFolder + "/Undertow.asset");
            float undertowR = Radius(undertow, 4f);
            var whirl = WaterFx("Undertow_Impact", undertowR, 10, 0.5f,
                C("Liquids/CFXR Water Ripples").Fit(undertowR).Tint(HueTeal));
            AddWhirl(whirl.Root.transform, water, undertowR);
            SetSpell(undertow, null, null, SaveVfx(WithBurst(whirl, water, undertowR * 0.45f, 20, 0f)), null);
            if (undertow != null) undertow.TelegraphVisual = SaveTelegraph("UndertowTelegraph", waterTelegraph);

            var shallows = LoadSpell(SpellsFolder + "/Shallows.asset");
            float shallowsR = Radius(shallows, 4f);
            SetSpell(shallows, null, null, SaveVfx(WithBurst(WaterFx("Shallows_Impact", shallowsR, 14, shallowsR * 0.5f,
                C("Liquids/CFXR Water Splash (Smaller)").Fit(shallowsR * 0.6f).Tint(HueTeal),
                C("Liquids/CFXR Water Ripples").Fit(shallowsR).Tint(HueTeal)), water, shallowsR * 0.4f, 20, 0f)), null);
            if (shallows != null) shallows.TelegraphVisual = SaveTelegraph("ShallowsTelegraph", waterTelegraph);

            var foam = LoadSpell(SpellsFolder + "/FoamRing.asset");
            float foamR = Radius(foam, 3.5f);
            var foamFx = WaterFx("FoamRing_Impact", foamR, 12, foamR * 0.5f,
                C("Liquids/CFXR Water Splash (Smaller)").Fit(foamR * 0.7f).Tint(HueTeal));
            AddFoamWave(foamFx.Root.transform, water, foamR, 1.8f, 44);
            SetSpell(foam, null, null, SaveVfx(WithBurst(foamFx, water, foamR * 0.4f, 18, 0f)), null);
            if (foam != null) foam.TelegraphVisual = SaveTelegraph("FoamRingTelegraph", waterTelegraph);

            var tide = LoadSpell(SpellsFolder + "/Tide.asset");
            float tideR = Radius(tide, 6f);
            var tideFx = WaterFx("Tide_Impact", tideR, 40, tideR * 0.7f,
                C("Liquids/CFXR Water Splash (Smaller)").Fit(tideR * 0.8f).Tint(HueTeal),
                C("Liquids/CFXR Water Ripples").Fit(tideR).Tint(HueTeal));
            AddFoamWave(tideFx.Root.transform, water, tideR, 2.4f, 90);
            AddFoamWave(tideFx.Root.transform, water, tideR * 0.7f, 2f, 50, 0.22f);
            SetSpell(tide, null, null, SaveVfx(WithBurst(tideFx, water, tideR * 0.6f, 40, 0.4f)), runeWater);
            if (tide != null) tide.TelegraphVisual = SaveTelegraph("TideTelegraph", waterTelegraph);

            // ---- earth
            var pebble = LoadSpell(SpellsFolder + "/Pebble.asset");
            SetSpell(pebble, null, null, SaveVfx(EarthFx("Pebble_Impact", earth, 0.9f, 9, 5f, 0.6f,
                H("Hits and explosions/Stones hit").Fit(0.8f))), null);

            var hammer = LoadSpell(SpellsFolder + "/RockHammer.asset");
            SetSpell(hammer, null, null, SaveVfx(EarthFx("RockHammer_Impact", earth, 1.7f, 18, 7f, 1.2f,
                H("Hits and explosions/Stones hit").Fit(1.6f))), null);

            var fault = LoadSpell(SpellsFolder + "/FaultStrike.asset");
            float faultR = Radius(fault, 3f);
            var faultFx = EarthFx("FaultStrike_Impact", earth, faultR, 22, 8f, faultR * 0.45f,
                H("Hits and explosions/Stones hit").Fit(faultR * 0.6f));
            AddSpikes(faultFx.Root.transform, earth, faultR, 14);
            Crack(faultFx.Root.transform, earth, faultR, 0f, 1.1f);
            SetSpell(fault, null, null, SaveVfx(faultFx), null);
            if (fault != null) fault.TelegraphVisual = SaveTelegraph("FaultStrikeTelegraph", earthTelegraph);

            var rubble = LoadSpell(SpellsFolder + "/RubbleVolley.asset");
            SetSpell(rubble, null, null, SaveVfx(EarthFx("RubbleVolley_Impact", earth, 0.8f, 7, 4.5f, 0.5f,
                H("Hits and explosions/Stones hit").Fit(0.7f))), null);

            var collapse = LoadSpell(SpellsFolder + "/Collapse.asset");
            float collapseR = Radius(collapse, 3f);
            var collapseFx = EarthFx("Collapse_Impact", earth, collapseR, 6, 2f, collapseR * 0.3f,
                H("Smoke effects/Dust puff").Fit(collapseR * 0.7f));
            AddFallingChunks(collapseFx.Root.transform, earth, collapseR, 22);
            SetSpell(collapse, null, null, SaveVfx(collapseFx), null);
            if (collapse != null) collapse.TelegraphVisual = SaveTelegraph("CollapseTelegraph", earthTelegraph);

            var quake = LoadSpell(SpellsFolder + "/Quake.asset");
            float quakeR = Radius(quake, 6f);
            var quakeFx = EarthFx("Quake_Impact", earth, quakeR, 40, 9f, quakeR * 0.7f,
                H("Hits and explosions/Stones hit").Fit(quakeR * 0.5f),
                H("Smoke effects/Dust ground").Fit(quakeR * 0.8f).Cap(60));
            AddSpikes(quakeFx.Root.transform, earth, quakeR, 30);
            Crack(quakeFx.Root.transform, earth, quakeR, 0f, 1.6f);
            AddFoamWave(quakeFx.Root.transform, earth, quakeR, 2.6f, 36, 0.1f, dust: true);
            SetSpell(quake, null, null, SaveVfx(quakeFx), runeEarth);
            if (quake != null) quake.TelegraphVisual = SaveTelegraph("QuakeTelegraph", earthTelegraph);

            // ---- zone: Shallows (kind 3), a calm wet floor with ripples; no flames, no rising motion
            if (catalog != null)
                PackZone(catalog, 3, SaveVfx(BuildShallowsZone(shallowsDisc), pooled: true));
        }

        private static GameObject SaveTelegraph(string name, Material material) =>
            SavePrefab(BuildGroundTelegraph(name, material), PrefabsFolder + "/" + name + ".prefab");

        /// <summary>Pack layers plus a crown of droplets and ripples: the shared liquid impact.</summary>
        private static BuiltFx WaterFx(string name, float radius, int drops, float spread, params Layer[] layers)
        {
            var fx = Fx(name, Playback.OneShot, 0f, layers);
            var p = PaletteWater;
            var crown = Droplets(fx.Root.transform, "Splash_Drops", p, drops, new Vector2(3f, 7f) * Mathf.Max(0.6f, spread * 0.5f), new Vector2(0.1f, 0.2f), 40f, 1.8f, 0f, Mathf.Max(0.1f, spread * 0.3f));
            var body = DustBurst(fx.Root.transform, "Splash_Body", p, Mathf.Max(6, drops / 2), new Vector2(0.4f, 0.6f),
                new Vector2(0.8f, 2f) * Mathf.Max(0.6f, spread * 0.4f), new Vector2(0.5f, 0.9f) * Mathf.Max(0.8f, spread * 0.4f), 0f, 0.5f);
            Ripples(fx.Root.transform, p, Mathf.Max(0.8f, radius * 0.9f), 2, 0.12f, 0.55f);
            return fx;
        }

        /// <summary>Inward-spiralling streaks and contracting rings: the pull of the Undertow.</summary>
        private static void AddWhirl(Transform t, Palette p, float radius)
        {
            var streaks = CreateSystem("Whirl_In", t, _rGlow);
            var main = streaks.main;
            ConfigureBurstMain(ref main, 0.5f, 0.6f, -radius * 1.6f, -radius * 1.2f, 0.12f, 0.2f);
            SetBurst(streaks, 70);
            RingShape(streaks, radius * 0.95f, 0.25f);
            Stretch(streaks, 3f, 0.05f);
            var orbit = streaks.velocityOverLifetime;
            orbit.enabled = true;
            orbit.space = ParticleSystemSimulationSpace.World;
            orbit.orbitalY = 7f;
            SetColorOverLifetime(streaks, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f));
            SetSizeOverLifetime(streaks, 1f, 0.5f);
            streaks.transform.localPosition = new Vector3(0f, 0.1f, 0f);

            for (int i = 0; i < 3; i++)
            {
                var ring = Ring(t, _rRing, radius * 2.1f, 0.5f, p.Core, p.Mid, 1f, 0.12f);
                ring.name = "Whirl_Ring_" + i;
                var rm = ring.main;
                rm.startDelay = i * 0.14f;
                SetColorOverLifetime(ring, Gradient2(p.Core, p.Mid, 0.1f, 0.9f - i * 0.2f));
            }
            var bubbles = Burst("Whirl_Bubbles", t, _rCore, 16, new Vector2(0.6f, 0.9f), new Vector2(1.5f, 3f), new Vector2(0.14f, 0.26f),
                Gradient2(p.Core, p.Mid, 0.9f, 0f), 1f, 0.5f, -0.2f);
            bubbles.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = bubbles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = Mathf.Max(0.3f, radius * 0.15f);
        }

        /// <summary>Random upward speed. Unity ignores the module unless x, y and z all use the same curve mode.</summary>
        private static void SetRise(ParticleSystem.VelocityOverLifetimeModule velocity, float min, float max)
        {
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(min, max);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        /// <summary>A ring of foam or dust racing outward from the centre along the ground.</summary>
        private static void AddFoamWave(Transform t, Palette p, float radius, float height, int count, float delay = 0f, bool dust = false)
        {
            var wave = Burst(dust ? "Wave_Dust" : "Wave_Foam", t, dust ? K.Smoke : _rCore, count, new Vector2(0.5f, 0.6f),
                new Vector2(radius * 1.5f, radius * 1.9f), dust ? new Vector2(0.8f, 1.4f) : new Vector2(0.14f, 0.26f) * Mathf.Max(1f, radius / 3f),
                dust ? Gradient2(Color.Lerp(p.Core, p.Mid, 0.5f), p.Edge, 0.55f, 0f) : Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f),
                dust ? 0.6f : 1f, dust ? 1.5f : 0.4f, dust ? 0f : 0.8f);
            var main = wave.main;
            main.startDelay = delay;
            RingShape(wave, 0.3f);
            var rise = wave.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            SetRise(rise, height * 0.6f, height);
            wave.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            if (!dust)
            {
                var crest = Burst("Wave_Crest", t, K.Smoke, Mathf.Max(8, count / 3), new Vector2(0.45f, 0.6f),
                    new Vector2(radius * 1.4f, radius * 1.8f), new Vector2(0.5f, 0.9f), Gradient2(p.Core, p.Mid, 0.55f, 0f), 0.7f, 1.4f);
                var cm = crest.main;
                cm.startDelay = delay;
                RingShape(crest, 0.3f);
                var cr = crest.velocityOverLifetime;
                cr.enabled = true;
                cr.space = ParticleSystemSimulationSpace.World;
                SetRise(cr, height * 0.4f, height * 0.9f);
                crest.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            }
        }

        private static BuiltFx EarthFx(string name, Palette p, float radius, int chunks, float speed, float spread, params Layer[] layers)
        {
            var fx = Fx(name, Playback.OneShot, 0f, layers);
            var t = fx.Root.transform;
            var rocks = RockBurst(t, "Debris", p, chunks, new Vector2(0.6f, 1.0f), new Vector2(speed * 0.6f, speed), new Vector2(0.14f, 0.32f) * Mathf.Max(0.8f, Mathf.Sqrt(radius)), 2.6f);
            rocks.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = rocks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 42f;
            shape.radius = Mathf.Max(0.1f, spread * 0.3f);
            DustBurst(t, "Dust", p, Mathf.Max(6, chunks / 2), new Vector2(0.6f, 0.95f), new Vector2(0.8f, 2f) * Mathf.Max(0.7f, spread * 0.4f),
                new Vector2(0.7f, 1.3f) * Mathf.Max(0.8f, Mathf.Sqrt(radius)), 0f, 0.6f);
            Ripples(t, p, Mathf.Max(0.8f, radius * 0.9f), 1, 0f, 0.5f);
            var flash = CreateSystem("Flash", t, _rGlow);
            var main = flash.main;
            ConfigureBurstMain(ref main, 0.14f, 0.14f, 0f, 0f, radius * 1.4f, radius * 1.4f);
            SetBurst(flash, 1);
            DisableShape(flash);
            SetColorOverLifetime(flash, Gradient2(p.Core, p.Mid, 0.8f, 0f));
            flash.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            return fx;
        }

        /// <summary>Stretched rock chunks shot straight up from the floor across the area: stone spikes.</summary>
        private static void AddSpikes(Transform t, Palette p, float radius, int count)
        {
            var spikes = RockBurst(t, "Spikes", p, count, new Vector2(0.5f, 0.75f), new Vector2(6f, 10f), new Vector2(0.3f, 0.5f), 3.2f, 0.05f);
            var main = spikes.main;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startRotation3D = false;
            spikes.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Velocity;
            spikes.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shape = spikes.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = radius * 0.8f;
            shape.radiusThickness = 1f;
            var spin = spikes.rotationOverLifetime;
            spin.enabled = false;
        }

        private static void AddFallingChunks(Transform t, Palette p, float radius, int count)
        {
            var fall = RockBurst(t, "Falling", p, count, new Vector2(0.5f, 0.7f), new Vector2(0f, 1f), new Vector2(0.18f, 0.36f), 4.5f);
            fall.transform.localPosition = new Vector3(0f, 3.4f, 0f);
            fall.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var shape = fall.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = radius * 0.8f;
            shape.radiusThickness = 1f;
        }

        // Radius 1 m authoring: the disc and the ripple holder are scaled by the zone radius at runtime.
        private static BuiltFx BuildShallowsZone(Material discMaterial)
        {
            var p = PaletteWater;
            var root = new GameObject("Zone_Shallows");
            var built = new BuiltFx { Root = root, Mode = Playback.Loop };

            var disc = CreateGroundDisc(root.transform, discMaterial, out var discRenderer);
            built.RadialTransforms.Add(disc);
            built.Meshes.Add(discRenderer);

            var holder = new GameObject("Ripples").transform;
            holder.SetParent(root.transform, false);
            built.RadialTransforms.Add(holder);
            var ripples = AuraSystem(holder, "Ripple", _rRing, 1.3f, 1.8f, 1.9f, 1.9f, 0f, 5);
            ripples.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            Horizontal(ripples);
            main_Local(ripples);
            DisableShape(ripples);
            SetColorOverLifetime(ripples, Gradient2(p.Core, p.Core, 0.95f, 0f));
            SetSizeOverLifetime(ripples, 0.2f, 1f);

            var glints = AuraSystem(root.transform, "Glints", K.Glint, 9f, 1.3f, 0.26f, 0.42f, 0.05f, 60);
            FlatCone(glints, 0.9f, 4f);
            glints.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(p.Core, 0f), new GradientColorKey(p.Mid, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0f, 1f) });
            SetColorOverLifetime(glints, fade);
            built.Radial.Add(glints);

            var plips = AuraSystem(root.transform, "Plips", _rGlow, 5f, 0.5f, 0.07f, 0.12f, 1.4f, 40);
            FlatCone(plips, 0.85f, 10f);
            plips.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var plipMain = plips.main;
            plipMain.gravityModifier = 2f;
            SetColorOverLifetime(plips, Gradient2(p.Core, p.Mid, 0.9f, 0f));
            built.Radial.Add(plips);
            return built;
        }
    }
}
