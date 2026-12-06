using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Imports UI/Icons/Spells/*.png as single UI sprites (no mipmaps, alpha as transparency,
    /// uncompressed at 256 px so the rune frames stay crisp) and loads them for SpellAssetBuilder,
    /// which stores each one in <c>SpellDefinition.Icon</c> (icon file name = spell asset name).
    /// </summary>
    public sealed class SpellIconImporter : AssetPostprocessor
    {
        public const string IconFolder = "Assets/_Project/UI/Icons/Spells";

        private static bool IsSpellIcon(string path) =>
            path.StartsWith(IconFolder + "/", System.StringComparison.Ordinal) &&
            path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessTexture()
        {
            if (!IsSpellIcon(assetPath)) return;
            Apply((TextureImporter)assetImporter);
        }

        private static bool Apply(TextureImporter importer)
        {
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled ||
                !importer.alphaIsTransparency || importer.maxTextureSize != 256 ||
                importer.textureCompression != TextureImporterCompression.Uncompressed;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 256;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            return changed;
        }

        /// <summary>The icon sprite for a spell asset name, reimported as a sprite if needed; null if missing.</summary>
        public static Sprite LoadIcon(string spellAssetName)
        {
            string path = IconFolder + "/" + spellAssetName + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return null;
            if (Apply(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
