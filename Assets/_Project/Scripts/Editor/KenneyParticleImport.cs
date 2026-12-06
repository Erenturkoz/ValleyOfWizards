using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Import settings for the Kenney Particle Pack (CC0) sprites the spell materials use: white masks on
    /// transparent. Idempotent; only reimports a texture when a setting differs. Sprites the main menu
    /// also uses keep a larger cap; unused pack sprites are left alone.
    /// </summary>
    public static class KenneyParticleImport
    {
        public const string Folder = "Assets/ThirdParty/Kenney/ParticlePack";
        public const int ParticleMaxSize = 256;
        public const int SharedMaxSize = 512;

        public static string Path(string name) => Folder + "/" + name + ".png";

        public static Texture2D Load(string name, int maxSize = ParticleMaxSize)
        {
            Configure(Path(name), maxSize);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Path(name));
        }

        private static void Configure(string assetPath, int maxSize)
        {
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer) return;
            bool matches = importer.textureType == TextureImporterType.Default
                && importer.alphaSource == TextureImporterAlphaSource.FromInput
                && importer.alphaIsTransparency
                && importer.wrapMode == TextureWrapMode.Clamp
                && importer.mipmapEnabled
                && importer.maxTextureSize == maxSize
                && importer.textureCompression == TextureImporterCompression.Compressed;
            if (matches) return;

            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
    }
}
