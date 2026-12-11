using System;
using System.IO;
using BuyucuArena.UI;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the Mage's class-tinted textures and URP Lit materials from KayKit's
    /// mage_texture.png. The texture is an 8 × 4 atlas of vertical gradients; UV inspection of
    /// Mage.fbx shows the hat, robe and sleeves sample the purple cell and the cape the magenta
    /// cell. Only those two cells are recoloured to the class colour, keeping each cell's
    /// light-to-dark gradient; skin, hair, belt, boots and the staff cells stay untouched.
    /// </summary>
    public static class ClassTextureBuilder
    {
        public const string CharactersFolder = "Assets/_Project/Characters";
        public const string TexturesFolder = CharactersFolder + "/Textures";
        public const string MaterialsFolder = CharactersFolder + "/Materials";
        public const string BaseMaterialPath = MaterialsFolder + "/MageBase.mat";

        private const string LitShader = "Universal Render Pipeline/Lit";

        private readonly struct Region
        {
            public readonly string Name;
            public readonly RectInt Cell;
            public readonly float MinHue, MaxHue;
            public readonly float DarkScale, BrightScale;

            public Region(string name, RectInt cell, float minHue, float maxHue, float darkScale, float brightScale)
            {
                Name = name;
                Cell = cell;
                MinHue = minHue;
                MaxHue = maxHue;
                DarkScale = darkScale;
                BrightScale = brightScale;
            }
        }

        // Cells in a 1024² atlas, pixel rows counted from the bottom (Unity texture space).
        // Purple robe/hat: u 0–0.25, v 0.5–0.75. Magenta cape: u 0.25–0.375, v 0.5–0.75.
        private static readonly Region[] Regions =
        {
            new Region("robe/hat (purple)", new RectInt(0, 512, 256, 256), 225f, 285f, 0.2f, 1f),
            new Region("cape (magenta)", new RectInt(256, 512, 128, 256), 300f, 350f, 0.15f, 0.7f),
        };

        private const int AtlasSize = 1024;

        public static string ClassTexturePath(int kit) => $"{TexturesFolder}/MageClass{kit}.png";
        public static string ClassMaterialPath(int kit) => $"{MaterialsFolder}/MageClass{kit}.mat";

        [MenuItem("Buyucu Arena/Build Mage Class Materials")]
        public static void BuildFromMenu() => BuildClassMaterials();

        /// <summary>Creates or updates MageClass{0,1,2,3,4}.png/.mat (kit order as in <see cref="ClassPalette"/>).</summary>
        public static Material[] BuildClassMaterials()
        {
            EnsureFolders();
            Color32[] source = LoadSourcePixels(out int width, out int height);
            foreach (var region in Regions)
                CheckRegionHue(source, width, region);

            var materials = new Material[ClassPalette.KitCount];
            for (byte kit = 0; kit < materials.Length; kit++)
            {
                var pixels = (Color32[])source.Clone();
                Color classColor = ClassPalette.ColorOf(kit);
                foreach (var region in Regions)
                    Recolour(pixels, width, region, classColor);

                string texturePath = ClassTexturePath(kit);
                WriteTexture(texturePath, pixels, width, height);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)
                    ?? throw new InvalidOperationException($"[ClassTextureBuilder] Failed to import {texturePath}.");
                materials[kit] = LoadOrCreateLit(ClassMaterialPath(kit), texture);
            }
            AssetDatabase.SaveAssets();
            return materials;
        }

        /// <summary>Untinted Mage material (original atlas), used by the staff.</summary>
        public static Material LoadOrCreateBaseMaterial()
        {
            EnsureFolders();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(KayKitPaths.MageTexture)
                ?? throw new InvalidOperationException($"[ClassTextureBuilder] Missing {KayKitPaths.MageTexture}. Run KayKitImporter.Import first.");
            var material = LoadOrCreateLit(BaseMaterialPath, texture);
            AssetDatabase.SaveAssets();
            return material;
        }

        private static Color32[] LoadSourcePixels(out int width, out int height)
        {
            string full = FullPath(KayKitPaths.MageTexture);
            if (!File.Exists(full))
                throw new InvalidOperationException($"[ClassTextureBuilder] Missing {KayKitPaths.MageTexture}. Run KayKitImporter.Import first.");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(full)))
                    throw new InvalidOperationException($"[ClassTextureBuilder] Could not decode {KayKitPaths.MageTexture}.");
                width = texture.width;
                height = texture.height;
                if (width != AtlasSize || height != AtlasSize)
                    throw new InvalidOperationException(
                        $"[ClassTextureBuilder] {KayKitPaths.MageTexture} is {width}×{height}; the atlas cells assume {AtlasSize}×{AtlasSize}.");
                return texture.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        private static void CheckRegionHue(Color32[] pixels, int width, Region region)
        {
            Color sum = Color.black;
            int count = 0;
            ForEachPixel(region.Cell, width, i =>
            {
                sum += (Color)pixels[i];
                count++;
            });
            Color.RGBToHSV(sum / Mathf.Max(1, count), out float h, out _, out _);
            float hue = h * 360f;
            if (hue < region.MinHue || hue > region.MaxHue)
                throw new InvalidOperationException(
                    $"[ClassTextureBuilder] Atlas cell for {region.Name} has hue {hue:F0}°, expected {region.MinHue:F0}–{region.MaxHue:F0}°. " +
                    "mage_texture.png layout changed; update ClassTextureBuilder.Regions.");
        }

        private static void Recolour(Color32[] pixels, int width, Region region, Color classColor)
        {
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            ForEachPixel(region.Cell, width, i =>
            {
                float l = Luminance(pixels[i]);
                min = Mathf.Min(min, l);
                max = Mathf.Max(max, l);
            });
            float range = Mathf.Max(1e-4f, max - min);
            ForEachPixel(region.Cell, width, i =>
            {
                float t = Mathf.Clamp01((Luminance(pixels[i]) - min) / range);
                Color c = classColor * Mathf.Lerp(region.DarkScale, region.BrightScale, t);
                c.a = pixels[i].a / 255f;
                pixels[i] = c;
            });
        }

        private static float Luminance(Color32 c) => (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

        private static void ForEachPixel(RectInt cell, int width, Action<int> visit)
        {
            for (int y = cell.yMin; y < cell.yMax; y++)
                for (int x = cell.xMin; x < cell.xMax; x++)
                    visit(y * width + x);
        }

        private static void WriteTexture(string assetPath, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                png = texture.EncodeToPNG();
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }

            string full = FullPath(assetPath);
            bool changed = !File.Exists(full) || !File.ReadAllBytes(full).AsSpan().SequenceEqual(png);
            if (changed)
            {
                File.WriteAllBytes(full, png);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter
                ?? throw new InvalidOperationException($"[ClassTextureBuilder] No texture importer for {assetPath}.");
            bool dirty = importer.textureType != TextureImporterType.Default || !importer.sRGBTexture ||
                         importer.wrapMode != TextureWrapMode.Clamp || importer.filterMode != FilterMode.Bilinear ||
                         importer.maxTextureSize != AtlasSize || importer.mipmapEnabled;
            if (!dirty) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = AtlasSize;
            // Gradient atlas: lower mips would blend neighbouring cells (e.g. purple robe into skin).
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static Material LoadOrCreateLit(string path, Texture2D texture)
        {
            var shader = Shader.Find(LitShader)
                ?? throw new InvalidOperationException($"[ClassTextureBuilder] Shader not found: {LitShader}");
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
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Project", "Characters");
            EnsureFolder(CharactersFolder, "Textures");
            EnsureFolder(CharactersFolder, "Materials");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static string FullPath(string assetPath) =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
    }
}
