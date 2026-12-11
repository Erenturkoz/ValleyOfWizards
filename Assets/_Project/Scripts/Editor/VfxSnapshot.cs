using System.Collections.Generic;
using System.IO;
using System.Text;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Conductor tool: renders every spell/status/zone/reaction/level effect at a few simulated times
    /// to Logs/vfx-snapshots (single shots + contact sheets + sheets.txt) so effects can be judged
    /// without opening the editor. Run in batch mode WITHOUT -nographics. The arena has no bloom volume
    /// (the default profile has bloom intensity 0), so sheets are plain by default; create the file
    /// Logs/vfx-bloom.txt to render them with a bloom volume as a "what if" preview.
    /// </summary>
    public static class VfxSnapshot
    {
        const string OutFolder = "Logs/vfx-snapshots";
        const int Width = 960, Height = 540, CellW = 480, CellH = 270;
        static readonly float[] Times = { 0.1f, 0.35f, 0.8f };
        static readonly float[] CloseTimes = { 0.04f, 0.12f, 0.25f };
        const string CastFolder = OutFolder + "/casts";

        enum Place { Cast, CastClose, CastGame, CastGround, Projectile, Link, Fall, Impact, Decor, Telegraph, Origin, Zone }

        struct Item
        {
            public string Label;
            public GameObject Prefab;
            public Place Where;
            public float Radius;
            public float Speed;
        }

        static readonly StringBuilder Order = new();

        public static void Capture()
        {
            Directory.CreateDirectory(OutFolder);
            Order.Clear();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var stage = BuildStage();

            foreach (var guid in AssetDatabase.FindAssets("t:SpellDefinition"))
            {
                var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (spell == null) continue;
                string n = spell.name;
                float r = spell.Radius > 0f ? spell.Radius : 1f;
                var items = new List<Item>();
                Add(items, n, "Cast", spell.CastVisual, Place.Cast, r);
                Add(items, n, "CastGround", spell.CastGroundVisual, Place.CastGround, 1f);
                Add(items, n, "Link", spell.LinkVisual, Place.Link, r);
                Add(items, n, "Fall", spell.FallVisual, Place.Fall, 1f);
                Add(items, n, "Projectile", spell.ProjectileVisual, Place.Projectile, r, spell.Speed);
                Add(items, n, "Impact", spell.ImpactVisual, Place.Impact, r, spell.Speed);
                Add(items, n, "Decor", spell.AreaDecorVisual, Place.Decor, r);
                Add(items, n, "Telegraph", spell.TelegraphVisual, Place.Telegraph, r);
                Sheet("sheet_" + n, items);
            }

            CastCloseups();

            Group("reactions", "Reaction_", Place.Origin);
            Group("statuses", "Status_", Place.Origin);
            Group("zones", "Zone_", Place.Zone);
            Group("levels", "Level", Place.Origin);
            RobeSwatch();

            File.WriteAllText(Path.Combine(OutFolder, "sheets.txt"),
                "Each sheet: rows top to bottom, columns = t 0.1 / 0.35 / 0.8 s.\n" + Order);
            Object.DestroyImmediate(stage);
            Debug.Log("[VfxSnapshot] done -> " + Path.GetFullPath(OutFolder));
        }


        static readonly string[][] CastFamilies =
        {
            new[] { "FireBolt", "Spark", "Blast", "LavaPool", "Meteor" },
            new[] { "IceLance", "IceShards", "Shatter", "Blizzard", "GlacialAge" },
            new[] { "Lightning", "StaticRain", "WindBlast", "Tornado", "Cyclone", "RainCloud" },
            new[] { "WaterBead", "Undertow", "Shallows", "FoamRing", "Tide" },
            new[] { "Pebble", "RockHammer", "FaultStrike", "RubbleVolley", "Collapse", "Quake" },
        };
        static readonly string[] CastFamilyNames = { "fire", "frost", "storm", "water", "earth" };

        /// <summary>One sheet per class: every cast seen from 2.5 m at 0.04 / 0.12 / 0.25 s, so casts can be compared side by side.</summary>
        static void CastCloseups()
        {
            Directory.CreateDirectory(CastFolder);
            for (int f = 0; f < CastFamilies.Length; f++)
            {
                var items = new List<Item>();
                foreach (var name in CastFamilies[f])
                {
                    var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/_Project/Spells/" + name + ".asset");
                    if (spell != null) Add(items, name, "CastClose", spell.CastVisual, Place.CastClose, 1f);
                }
                Sheet("cast_" + CastFamilyNames[f], items, CloseTimes, CastFolder);
                var game = items.ConvertAll(i => { i.Where = Place.CastGame; i.Label = i.Label.Replace("CastClose", "CastGame"); return i; });
                Sheet("casts_gameplay_" + CastFamilyNames[f], game, CloseTimes, CastFolder);
            }
        }

        /// <summary>One stripe per class: the robe tile colour of MageClass0..4 (class-coloured atlas tile), also logged with the material's texture.</summary>
        static void RobeSwatch()
        {
            const int stripe = 160, height = 160;
            var sheet = new Texture2D(stripe * 5, height, TextureFormat.RGB24, false);
            for (int kit = 0; kit < 5; kit++)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Characters/Materials/MageClass{kit}.mat");
                string texturePath = $"Assets/_Project/Characters/Textures/MageClass{kit}.png";
                var source = new Texture2D(2, 2);
                Color average = Color.magenta;
                if (File.Exists(texturePath) && source.LoadImage(File.ReadAllBytes(texturePath)))
                {
                    // The robe ramp is the class-coloured tile in the second atlas row (see ClassTextureBuilder).
                    average = source.GetPixelBilinear(0.06f, 0.62f);
                }
                Object.DestroyImmediate(source);
                var fill = new Color[stripe * height];
                for (int i = 0; i < fill.Length; i++) fill[i] = average;
                sheet.SetPixels(kit * stripe, 0, stripe, height, fill);
                Debug.Log($"[VfxSnapshot] robe class {kit}: material={(material != null ? material.name : "MISSING")} texture={(material != null && material.mainTexture != null ? material.mainTexture.name : "none")} robe=#{ColorUtility.ToHtmlStringRGB(average)}");
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(OutFolder, "robes.png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        /// <summary>
        /// Diagnostic: reads prefab names (under Assets/_Project/VFX/Prefabs) from Logs/vfx-layers.txt and
        /// renders every particle renderer alone at 0.35 s, logging its material, texture and keywords.
        /// </summary>
        public static void CaptureLayers()
        {
            string listPath = "Logs/vfx-layers.txt";
            if (!File.Exists(listPath)) { Debug.LogError("[VfxSnapshot] Missing " + listPath); return; }
            string folder = OutFolder + "/layers";
            Directory.CreateDirectory(folder);
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var stage = BuildStage();
            foreach (var line in File.ReadAllLines(listPath))
            {
                string name = line.Trim();
                if (name.Length == 0) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FeedbackAssetBuilder.VfxPrefabsFolder + "/" + name + ".prefab");
                if (prefab == null) { Debug.LogWarning("[VfxSnapshot] no prefab " + name); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var item = new Item { Label = name, Prefab = prefab, Where = Place.Impact, Radius = 1f };
                var renderers = go.GetComponentsInChildren<ParticleSystemRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    foreach (var other in renderers) other.enabled = other == renderers[i];
                    Simulate(go, 0.35f);
                    var ps = renderers[i].GetComponent<ParticleSystem>();
                    var m = renderers[i].sharedMaterial;
                    string tex = "-";
                    if (m != null && m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) tex = m.GetTexture("_MainTex").name;
                    else if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) tex = m.GetTexture("_BaseMap").name;
                    Debug.Log($"[VfxLayer] {name} #{i} '{renderers[i].name}' mat={(m != null ? m.name : "null")} shader={(m != null ? m.shader.name : "-")} tex={tex} " +
                        $"mode={renderers[i].renderMode} count={ps.particleCount} tsa={ps.textureSheetAnimation.enabled} " +
                        $"delay={ps.main.startDelay.constantMax} dur={ps.main.duration} loop={ps.main.loop} rate={ps.emission.rateOverTime.constantMax} dist={ps.emission.rateOverDistance.constantMax} bursts={ps.emission.burstCount} life={ps.main.startLifetime.constantMax} max={ps.main.maxParticles} speed={ps.main.simulationSpeed} sub={ps.subEmitters.enabled} " +
                        $"src={(m != null && m.HasProperty("_SrcBlend") ? m.GetFloat("_SrcBlend") : -1)} dst={(m != null && m.HasProperty("_DstBlend") ? m.GetFloat("_DstBlend") : -1)} " +
                        $"kw={(m != null ? string.Join(",", m.shaderKeywords) : "-")}");
                    var img = Render(item);
                    File.WriteAllBytes(Path.Combine(folder, $"{name}_{i}_{renderers[i].name}.png"), img.EncodeToPNG());
                    Object.DestroyImmediate(img);
                }
                Object.DestroyImmediate(go);
            }
            Object.DestroyImmediate(stage);
        }


        static void Add(List<Item> list, string spell, string kind, GameObject prefab, Place where, float radius, float Speed = 0f)
        {
            if (prefab != null) list.Add(new Item { Label = spell + "_" + kind, Prefab = prefab, Where = where, Radius = radius, Speed = Speed });
        }

        static void Group(string sheetName, string prefix, Place where)
        {
            var items = new List<Item>();
            string folder = FeedbackAssetBuilder.VfxPrefabsFolder;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (!name.StartsWith(prefix)) continue;
                items.Add(new Item { Label = name, Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path), Where = where, Radius = 3f });
            }
            items.Sort((a, b) => string.CompareOrdinal(a.Label, b.Label));
            Sheet("sheet_" + sheetName, items);
        }

        static GameObject BuildStage()
        {
            var root = new GameObject("VfxStage");
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.SetParent(root.transform);
            ground.transform.localScale = new Vector3(2f, 1f, 2f);
            ground.GetComponent<Renderer>().sharedMaterial = new Material(lit) { color = new Color(0.18f, 0.18f, 0.2f) };
            var mage = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mage.transform.SetParent(root.transform);
            mage.transform.position = new Vector3(0f, 0.9f, 0f);
            mage.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            mage.GetComponent<Renderer>().sharedMaterial = new Material(lit) { color = new Color(0.35f, 0.4f, 0.7f) };
            Object.DestroyImmediate(mage.GetComponent<Collider>());
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.SetParent(root.transform);
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.intensity = 0.8f;
            return root;
        }

        static void Sheet(string sheetName, List<Item> items) => Sheet(sheetName, items, Times, OutFolder);

        static void Sheet(string sheetName, List<Item> items, float[] times, string folder)
        {
            if (items.Count == 0) return;
            var sheet = new Texture2D(CellW * times.Length, CellH * items.Count, TextureFormat.RGB24, false);
            Order.AppendLine(sheetName + ": " + string.Join(", ", items.ConvertAll(i => i.Label)));
            for (int row = 0; row < items.Count; row++)
            {
                var item = items[row];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(item.Prefab);
                Position(go, item);
                bool warned = false, anyAlive = false;
                for (int col = 0; col < times.Length; col++)
                {
                    int ms = Mathf.RoundToInt(times[col] * 1000f);
                    Simulate(go, times[col]);
                    if (col == 1) warned = Validate(go, item.Label);
                    foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) if (ps.particleCount > 0) anyAlive = true;
                    var tex = Render(item);
                    File.WriteAllBytes(Path.Combine(folder, $"{item.Label}_{ms}.png"), tex.EncodeToPNG());
                    var cell = Half(tex);
                    sheet.SetPixels(col * CellW, (items.Count - 1 - row) * CellH, CellW, CellH, cell.GetPixels());
                    Object.DestroyImmediate(tex);
                    Object.DestroyImmediate(cell);
                }
                if (!anyAlive && !warned && item.Where != Place.Telegraph) Debug.LogWarning($"[VfxSnapshot] WARN {item.Label}: no live particles at any sampled time");
                Object.DestroyImmediate(go);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, sheetName + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        static void Position(GameObject go, Item item)
        {
            Vector3 pos = Vector3.zero;
            Vector3 scale = go.transform.localScale;
            switch (item.Where)
            {
                case Place.Cast:
                case Place.CastClose:
                case Place.CastGame:
                    pos.y = 1.3f; break;
                case Place.Projectile:
                case Place.Link:
                    pos = new Vector3(0.9f, 1.3f, 0.9f); break;
                case Place.CastGround:
                    pos.y = 0.03f; break;
                case Place.Impact:
                    if (item.Speed > 0f) pos.y = 1.1f;
                    break;
                case Place.Fall:
                    pos.y = 2.4f; break;
                case Place.Decor:
                    scale = Vector3.one * item.Radius; break;
                case Place.Telegraph:
                    scale = new Vector3(item.Radius, scale.y, item.Radius); break;
                case Place.Zone:
                    scale = new Vector3(item.Radius, scale.y, item.Radius); break;
            }
            var rotation = Quaternion.identity;
            if (item.Where == Place.Fall) rotation = Quaternion.LookRotation(new Vector3(0.45f, -1f, 0.6f));
            else if (item.Where == Place.Projectile || item.Where == Place.Link) rotation = Quaternion.LookRotation(new Vector3(0.7f, 0f, 0.7f));
            go.transform.SetPositionAndRotation(pos, rotation);
            go.transform.localScale = scale;
            FeedTrails(go, item);
        }

        /// <summary>Edit mode never moves anything, so lay each trail out behind its head as if it had been flying.</summary>
        static void FeedTrails(GameObject go, Item item)
        {
            float speed = item.Where == Place.Fall ? 14f : item.Where == Place.Link ? 20f : Mathf.Max(item.Speed, 12f);
            foreach (var trail in go.GetComponentsInChildren<TrailRenderer>(true))
            {
                trail.Clear();
                float length = Mathf.Min(speed * trail.time, 9f);
                var points = new Vector3[16];
                for (int i = 0; i < points.Length; i++)
                    points[i] = trail.transform.position - trail.transform.forward * length * (1f - i / (points.Length - 1f));
                trail.AddPositions(points);
            }
        }

        static void Simulate(GameObject go, float time)
        {
            var systems = go.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var ps in systems)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.useAutoRandomSeed = false;
                ps.randomSeed = 12345;
            }
            foreach (var ps in systems) ps.Simulate(time, false, true, true);
            foreach (var ps in systems) ps.Pause(false);
        }

        static bool Validate(GameObject go, string label)
        {
            bool warned = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                bool particle = r is ParticleSystemRenderer;
                var mats = r.sharedMaterials;
                for (int slot = 0; slot < mats.Length; slot++)
                {
                    var m = mats[slot];
                    var psr = r as ParticleSystemRenderer;
                    if (m == null && psr != null && slot == 1 && !psr.GetComponent<ParticleSystem>().trails.enabled) continue;
                    if (m == null && psr != null && slot == 0 && psr.renderMode == ParticleSystemRenderMode.None) continue;
                    if (m == null || m.shader == null || m.shader.name.Contains("InternalErrorShader"))
                    {
                        Debug.LogWarning($"[VfxSnapshot] WARN {label}: renderer '{r.name}' has a null/pink material");
                        warned = true;
                    }
                }
                if (!particle && r.bounds.size == Vector3.zero)
                {
                    Debug.LogWarning($"[VfxSnapshot] WARN {label}: renderer '{r.name}' has empty bounds");
                    warned = true;
                }
            }
            return warned;
        }

        static Texture2D Render(Item item)
        {
            var camGo = new GameObject("VfxCam");
            var cam = camGo.AddComponent<Camera>();
            Vector3 target = new Vector3(0f, item.Where == Place.Cast || item.Where == Place.Projectile ? 1.2f : 0.9f, 0f);
            // Big area effects need a wider view; a 7 m radius at 4 m would fill the frame.
            bool area = item.Where == Place.Impact || item.Where == Place.Decor || item.Where == Place.Telegraph || item.Where == Place.Zone;
            float zoom = area ? Mathf.Clamp(item.Radius / 2.2f, 1f, 3.2f) : 1f;
            cam.transform.position = target + new Vector3(2.6f, 2.4f, -2.9f) * zoom;
            if (item.Where == Place.CastClose)
            {
                target = new Vector3(0f, 1.3f, 0.5f);
                cam.transform.position = target + new Vector3(1.5f, 0.5f, -2.0f);
            }
            if (item.Where == Place.CastGame)
            {
                target = new Vector3(0f, 1.3f, 3f);
                cam.transform.position = new Vector3(0.6f, 2.5f, -4.0f);
            }
            cam.transform.LookAt(target);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            GameObject bloomVolume = null;
            if (File.Exists("Logs/vfx-bloom.txt"))
            {
                cam.allowHDR = true;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                bloomVolume = new GameObject("BloomVolume");
                var volume = bloomVolume.AddComponent<Volume>();
                volume.isGlobal = true;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = profile.Add<Bloom>();
                bloom.threshold.Override(0.9f);
                bloom.intensity.Override(0.8f);
                bloom.scatter.Override(0.6f);
                volume.sharedProfile = profile;
            }
            var rt = new RenderTexture(Width, Height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            if (bloomVolume != null) Object.DestroyImmediate(bloomVolume);
            Object.DestroyImmediate(camGo);
            return tex;
        }

        static Texture2D Half(Texture2D src)
        {
            var dst = new Texture2D(CellW, CellH, TextureFormat.RGB24, false);
            var px = new Color[CellW * CellH];
            for (int y = 0; y < CellH; y++)
                for (int x = 0; x < CellW; x++)
                    px[y * CellW + x] = (src.GetPixel(2 * x, 2 * y) + src.GetPixel(2 * x + 1, 2 * y) +
                                         src.GetPixel(2 * x, 2 * y + 1) + src.GetPixel(2 * x + 1, 2 * y + 1)) * 0.25f;
            dst.SetPixels(px);
            return dst;
        }
    }
}
