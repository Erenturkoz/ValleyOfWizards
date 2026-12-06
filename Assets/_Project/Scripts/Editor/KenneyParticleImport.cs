using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Import settings for the Kenney Particle Pack (CC0): white masks on transparent, used as particle
    /// sprites. Idempotent; only reimports a texture when a setting actually differs.
    /// </summary>
    public static class KenneyParticleImport
    {
        public const string Folder = "Assets/ThirdParty/Kenney/ParticlePack";
        public const int MaxSize = 256;

        public static string Path(string name) => Folder + "/" + name + ".png";

        public static void EnsureImported()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) return;
            foreach (var file in Directory.GetFiles(Folder, "*.png"))
                Configure(file.Replace("\\", "/"));
        }

        public static Texture2D Load(string name)
        {
            Configure(Path(name));
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Path(name));
        }

        private static void Configure(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer) return;
            bool matches = importer.textureType == TextureImporterType.Default
                && importer.alphaSource == TextureImporterAlphaSource.FromInput
                && importer.alphaIsTransparency
                && importer.wrapMode == TextureWrapMode.Clamp
                && importer.mipmapEnabled
                && importer.maxTextureSize == MaxSize
                && importer.textureCompression == TextureImporterCompression.Compressed;
            if (matches) return;

            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = MaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
    }
}
