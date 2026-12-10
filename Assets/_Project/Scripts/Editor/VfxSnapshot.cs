using System.Collections.Generic;
using System.IO;
using System.Text;
using BuyucuArena.Spells;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Conductor tool: renders every spell/status/zone/reaction/level effect at a few simulated times
    /// to Logs/vfx-snapshots (single shots + contact sheets + sheets.txt) so effects can be judged
    /// without opening the editor. Run in batch mode WITHOUT -nographics. Plain camera: no post-processing
    /// (the Editor assembly does not reference URP), so bloom is not shown.
    /// </summary>
    public static class VfxSnapshot
    {
        const string OutFolder = "Logs/vfx-snapshots";
        const int Width = 960, Height = 540, CellW = 480, CellH = 270;
        static readonly float[] Times = { 0.1f, 0.35f, 0.8f };

        enum Place { Cast, Projectile, Impact, Decor, Telegraph, Origin, Zone }

        struct Item
        {
            public string Label;
            public GameObject Prefab;
            public Place Where;
            public float Radius;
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
                Add(items, n, "Projectile", spell.ProjectileVisual, Place.Projectile, r);
                Add(items, n, "Impact", spell.ImpactVisual, Place.Impact, r);
                Add(items, n, "Decor", spell.AreaDecorVisual, Place.Decor, r);
                Add(items, n, "Telegraph", spell.TelegraphVisual, Place.Telegraph, r);
                Sheet("sheet_" + n, items);
            }

            Group("reactions", "Reaction_", Place.Origin);
            Group("statuses", "Status_", Place.Origin);
            Group("zones", "Zone_", Place.Zone);
            Group("levels", "Level", Place.Origin);

            File.WriteAllText(Path.Combine(OutFolder, "sheets.txt"),
                "Each sheet: rows top to bottom, columns = t 0.1 / 0.35 / 0.8 s.\n" + Order);
            Object.DestroyImmediate(stage);
            Debug.Log("[VfxSnapshot] done -> " + Path.GetFullPath(OutFolder));
        }

        static void Add(List<Item> list, string spell, string kind, GameObject prefab, Place where, float radius)
        {
            if (prefab != null) list.Add(new Item { Label = spell + "_" + kind, Prefab = prefab, Where = where, Radius = radius });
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

        static void Sheet(string sheetName, List<Item> items)
        {
            if (items.Count == 0) return;
            var sheet = new Texture2D(CellW * Times.Length, CellH * items.Count, TextureFormat.RGB24, false);
            Order.AppendLine(sheetName + ": " + string.Join(", ", items.ConvertAll(i => i.Label)));
            for (int row = 0; row < items.Count; row++)
            {
                var item = items[row];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(item.Prefab);
                Position(go, item);
                bool warned = false, anyAlive = false;
                for (int col = 0; col < Times.Length; col++)
                {
                    int ms = Mathf.RoundToInt(Times[col] * 1000f);
                    Simulate(go, Times[col]);
                    if (col == 1) warned = Validate(go, item.Label);
                    foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) if (ps.particleCount > 0) anyAlive = true;
                    var tex = Render(item);
                    File.WriteAllBytes(Path.Combine(OutFolder, $"{item.Label}_{ms}.png"), tex.EncodeToPNG());
                    var cell = Half(tex);
                    sheet.SetPixels(col * CellW, (items.Count - 1 - row) * CellH, CellW, CellH, cell.GetPixels());
                    Object.DestroyImmediate(tex);
                    Object.DestroyImmediate(cell);
                }
                if (!anyAlive && !warned) Debug.LogWarning($"[VfxSnapshot] WARN {item.Label}: no live particles at any sampled time");
                Object.DestroyImmediate(go);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(OutFolder, sheetName + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        static void Position(GameObject go, Item item)
        {
            Vector3 pos = Vector3.zero;
            Vector3 scale = go.transform.localScale;
            switch (item.Where)
            {
                case Place.Cast:
                case Place.Projectile:
                    pos.y = 1.3f; break;
                case Place.Decor:
                    scale = Vector3.one * item.Radius; break;
                case Place.Telegraph:
                    scale = new Vector3(item.Radius, scale.y, item.Radius); break;
                case Place.Zone:
                    scale = new Vector3(item.Radius, scale.y, item.Radius); break;
            }
            go.transform.SetPositionAndRotation(pos, Quaternion.identity);
            go.transform.localScale = scale;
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
            cam.transform.position = target + new Vector3(2.6f, 2.4f, -2.9f);
            cam.transform.LookAt(target);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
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
