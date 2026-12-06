using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Visual-only dungeon skin for the arena. Existing colliders are never touched; the old primitive
    /// renderers are turned off and KayKit pieces are fitted to the collider boxes by measuring mesh bounds.
    /// </summary>
    public static class DungeonDressing
    {
        public const string RootName = "DungeonDressing";
        public const string MaterialPath = "Assets/_Project/Arena/Materials/DungeonLit.mat";
        private const string TexturePath = KayKitPaths.DungeonFolder + "/dungeon_texture.png";
        private const float ArenaHalfSize = 35f;
        private const int MaxTorches = 6;

        private static Material _material;

        private readonly struct Side
        {
            public readonly Vector3 Outward;
            public readonly float Yaw;
            public Side(Vector3 outward, float yaw) { Outward = outward; Yaw = yaw; }
            public Vector3 Tangent => new Vector3(Outward.z, 0f, Outward.x);
        }

        private static readonly Side[] Sides =
        {
            new Side(new Vector3(0f, 0f, 1f), 180f),
            new Side(new Vector3(0f, 0f, -1f), 0f),
            new Side(new Vector3(1f, 0f, 0f), -90f),
            new Side(new Vector3(-1f, 0f, 0f), 90f),
        };

        public static void Dress(Transform ground, Transform walls, Transform obstacles)
        {
            _material = LoadOrCreateMaterial();
            var root = new GameObject(RootName).transform;

            DressFloor(ground, root);
            DressWalls(walls, root);
            DressObstacles(obstacles, root);
            DressCorners(root);
            DressWallDetails(root);

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private static Material LoadOrCreateMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (existing != null)
            {
                existing.SetTexture("_BaseMap", texture);
                return existing;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new System.InvalidOperationException("URP Lit shader not found.");
            var material = new Material(shader) { name = "DungeonLit" };
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Metallic", 0f);
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        private static void DisableRenderers(Transform parent)
        {
            if (parent == null) return;
            foreach (var renderer in parent.GetComponentsInChildren<MeshRenderer>(true))
                renderer.enabled = false;
        }

        private static void DressFloor(Transform ground, Transform root)
        {
            if (ground != null)
            {
                var renderer = ground.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.enabled = false;
            }

            var parent = NewGroup("Floor", root);
            var tile = Measure("floor_tile_large");
            float span = ArenaHalfSize * 2f;
            int count = Mathf.Max(1, Mathf.RoundToInt(span / tile.size.x));
            float cell = span / count;
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    string key = (i * 7 + j * 13) % 11 == 0 ? "floor_tile_large_rocks" : "floor_tile_large";
                    var center = new Vector3(-ArenaHalfSize + (i + 0.5f) * cell, -tile.size.y * 0.5f,
                        -ArenaHalfSize + (j + 0.5f) * cell);
                    Fit(key, parent, center, 0f, new Vector3(cell, tile.size.y, cell), false, false);
                }
            }
        }

        private static void DressWalls(Transform walls, Transform root)
        {
            if (walls == null) return;
            DisableRenderers(walls);
            var parent = NewGroup("Walls", root);

            foreach (Transform wall in walls)
            {
                var box = wall.GetComponent<BoxCollider>();
                if (box == null) continue;
                GetWorldBox(box, out var center, out var size);
                var side = SideOf(center);
                bool alongX = Mathf.Abs(side.Outward.z) > 0.5f;
                float length = alongX ? size.x : size.z;
                // East/west walls stop at the north/south wall faces so the overlapping corners don't z-fight.
                if (!alongX) length = Mathf.Min(length, ArenaHalfSize * 2f);
                float thickness = alongX ? size.z : size.x;
                var piece = Measure("wall", true);
                int count = Mathf.Max(1, Mathf.RoundToInt(length / piece.size.x));
                float segment = length / count;
                for (int i = 0; i < count; i++)
                {
                    float along = -length * 0.5f + (i + 0.5f) * segment;
                    var position = center + (alongX ? Vector3.right : Vector3.forward) * along;
                    string key = i % 4 == 2 ? "wall_pillar" : (i % 7 == 3 ? "wall_cracked" : "wall");
                    Fit(key, parent, position, side.Yaw, new Vector3(segment, size.y, thickness), false, true);
                }
            }
        }

        private static void DressObstacles(Transform obstacles, Transform root)
        {
            if (obstacles == null) return;
            DisableRenderers(obstacles);
            var parent = NewGroup("Obstacles", root);
            int tall = 0, low = 0;

            foreach (Transform obstacle in obstacles)
            {
                var box = obstacle.GetComponent<BoxCollider>();
                if (box == null) continue;
                GetWorldBox(box, out var center, out var size);

                if (size.y > 2f)
                {
                    string key = tall++ % 2 == 0 ? "pillar" : "pillar_decorated";
                    Fit(key, parent, center, 0f, size, true, false);
                    continue;
                }

                bool longX = size.x >= size.z;
                float longLength = longX ? size.x : size.z;
                float shortLength = longX ? size.z : size.x;
                float yaw = longX ? 0f : 90f;
                if (low++ % 2 == 0)
                {
                    Fit("wall_half", parent, center, yaw, new Vector3(longLength, size.y, shortLength), false, true);
                    continue;
                }

                string[] keys = { "crates_stacked", "box_stacked" };
                var axis = longX ? Vector3.right : Vector3.back;
                for (int i = 0; i < 2; i++)
                {
                    var offset = axis * ((i - 0.5f) * longLength * 0.5f);
                    Fit(keys[i], parent, center + offset, yaw,
                        new Vector3(longLength * 0.5f, size.y, shortLength), false, false);
                }
            }
        }

        private static void DressCorners(Transform root)
        {
            var parent = NewGroup("Corners", root);
            const float offset = ArenaHalfSize + 0.5f;
            const float height = 4.4f;
            foreach (float x in new[] { -offset, offset })
            foreach (float z in new[] { -offset, offset })
                Fit("column", parent, new Vector3(x, height * 0.5f, z), 0f, new Vector3(1.6f, height, 1.6f), true, false);
        }

        private static void DressWallDetails(Transform root)
        {
            var parent = NewGroup("Details", root);
            var torchLights = 0;

            // Torches: north/south at +-18, east/west at 0 (6 in total).
            (int side, float along)[] torches = { (0, -18f), (0, 18f), (1, -18f), (1, 18f), (2, 0f), (3, 0f) };
            foreach (var (sideIndex, along) in torches)
            {
                if (torchLights >= MaxTorches) break;
                var side = Sides[sideIndex];
                var piece = Fit("torch_mounted", parent, Vector3.zero, side.Yaw, ScaledSize("torch_mounted", 0.9f), false, true);
                var size = ScaledSize("torch_mounted", 0.9f);
                var inner = side.Outward * ArenaHalfSize + side.Tangent * along;
                piece.transform.position = new Vector3(inner.x, 2.4f, inner.z) - side.Outward * (size.z * 0.5f);

                var lightObject = new GameObject("TorchLight");
                lightObject.transform.SetParent(piece.transform, true);
                lightObject.transform.position = new Vector3(inner.x, 2.7f, inner.z) - side.Outward * 0.5f;
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.28f);
                light.intensity = 3f;
                light.range = 11f;
                light.shadows = LightShadows.None;
                torchLights++;
            }

            string[] banners =
            {
                "banner_red", "banner_blue", "banner_yellow",
                "banner_patternA_red", "banner_patternA_blue", "banner_patternA_yellow",
                "banner_thin_red", "banner_thin_blue",
            };
            (int side, float along)[] bannerSlots =
            {
                (0, -8f), (0, 8f), (1, -8f), (1, 8f), (2, -9f), (2, 9f), (3, -9f), (3, 9f),
            };
            for (int i = 0; i < bannerSlots.Length; i++)
            {
                var side = Sides[bannerSlots[i].side];
                var size = ScaledSize(banners[i], 2.4f);
                var piece = Fit(banners[i], parent, Vector3.zero, side.Yaw, size, false, true);
                var inner = side.Outward * ArenaHalfSize + side.Tangent * bannerSlots[i].along;
                piece.transform.position = new Vector3(inner.x, 2.3f, inner.z) - side.Outward * (size.z * 0.5f + 0.01f);
            }

            // Barrels hug the wall bases and never extend more than ~1 m into the arena.
            foreach (var side in Sides)
            {
                foreach (float along in new[] { -31f, 31f })
                {
                    PlaceBarrel("barrel_large_decorated", parent, side, along, 1.1f);
                    PlaceBarrel("barrel_small_stack", parent, side, along * 0.94f, 0.9f);
                }
            }
        }

        private static void PlaceBarrel(string key, Transform parent, Side side, float along, float height)
        {
            var size = ScaledSize(key, height);
            var piece = Fit(key, parent, Vector3.zero, side.Yaw, size, false, false);
            var inner = side.Outward * ArenaHalfSize + side.Tangent * along;
            float depth = Mathf.Max(size.x, size.z);
            piece.transform.position = new Vector3(inner.x, size.y * 0.5f, inner.z) - side.Outward * (depth * 0.5f + 0.05f);
        }

        private static Side SideOf(Vector3 position)
        {
            if (Mathf.Abs(position.z) >= Mathf.Abs(position.x))
                return position.z >= 0f ? Sides[0] : Sides[1];
            return position.x >= 0f ? Sides[2] : Sides[3];
        }

        private static void GetWorldBox(BoxCollider box, out Vector3 center, out Vector3 size)
        {
            var t = box.transform;
            center = t.TransformPoint(box.center);
            var scale = t.lossyScale;
            size = new Vector3(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.y * scale.y), Mathf.Abs(box.size.z * scale.z));
        }

        private static Transform NewGroup(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static GameObject LoadPrefab(string key)
        {
            string path = $"{KayKitPaths.DungeonFolder}/{key}.fbx";
            return AssetDatabase.LoadAssetAtPath<GameObject>(path)
                ?? throw new System.InvalidOperationException($"Missing dungeon piece: {path}");
        }

        /// <summary>Size of the piece after scaling so its height equals <paramref name="height"/> (aligned thin axis on Z).</summary>
        private static Vector3 ScaledSize(string key, float height)
        {
            var bounds = Measure(key, true);
            float scale = height / bounds.size.y;
            return bounds.size * scale;
        }

        private static Bounds Measure(string key, bool alignThinAxisZ = false)
        {
            var instance = Object.Instantiate(LoadPrefab(key));
            try
            {
                var bounds = WorldBounds(instance);
                if (alignThinAxisZ && bounds.size.x < bounds.size.z)
                    bounds = new Bounds(bounds.center, new Vector3(bounds.size.z, bounds.size.y, bounds.size.x));
                return bounds;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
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

        /// <summary>
        /// Instantiates a piece, stretches it to exactly <paramref name="size"/> (in the wrapper's local axes)
        /// and centres its bounds on the wrapper. Returns the wrapper placed at <paramref name="center"/>.
        /// </summary>
        private static GameObject Fit(string key, Transform parent, Vector3 center, float yaw, Vector3 size,
            bool uniformXZ, bool alignThinAxisZ)
        {
            var wrapper = new GameObject(key);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = center;
            wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var instance = Object.Instantiate(LoadPrefab(key));
            instance.name = "Mesh";
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);

            var bounds = WorldBounds(instance);
            if (alignThinAxisZ && bounds.size.x < bounds.size.z)
            {
                instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                bounds = WorldBounds(instance);
            }

            var fit = new GameObject("Fit").transform;
            fit.SetParent(wrapper.transform, false);
            float sx = size.x / bounds.size.x;
            float sy = size.y / bounds.size.y;
            float sz = size.z / bounds.size.z;
            if (uniformXZ) sx = sz = Mathf.Min(sx, sz);
            fit.localScale = new Vector3(sx, sy, sz);

            var rotation = instance.transform.rotation;
            instance.transform.SetParent(fit, false);
            instance.transform.localRotation = rotation;
            instance.transform.localPosition = -bounds.center;

            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = _material;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
            return wrapper;
        }
    }
}
