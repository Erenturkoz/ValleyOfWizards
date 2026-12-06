using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the UI Toolkit foundation: BuyucuTheme.tss (default runtime theme + Common.uss) and the
    /// shared PanelSettings.asset every UIDocument uses. Menu: Buyucu Arena → Build UI Assets.
    /// Common.uss and the UXML files are hand-written text assets; this builder only wires them up.
    /// It also creates the dynamic TextCore font assets Common.uss points at (UI/Fonts/*.asset):
    /// Alegreya Sans Regular/Bold for all UI text, Cinzel Decorative Bold for titles and Inter SemiBold
    /// for numeric readouts (lining figures). Dynamic
    /// atlases fill in glyphs (ç ğ ı İ ö ş ü, player names) at runtime from the bundled .ttf files.
    /// </summary>
    public static class UiAssetBuilder
    {
        public const string UiFolder = "Assets/_Project/UI";
        public const string ThemePath = UiFolder + "/BuyucuTheme.tss";
        public const string CommonStylePath = UiFolder + "/Common.uss";
        public const string SettingsPanelUxmlPath = UiFolder + "/SettingsPanel.uxml";
        public const string PanelSettingsPath = UiFolder + "/PanelSettings.asset";
        public const string FontFolder = UiFolder + "/Fonts";
        public const string BodyFontPath = FontFolder + "/AlegreyaSans-Regular.asset";
        public const string BoldFontPath = FontFolder + "/AlegreyaSans-Bold.asset";
        public const string TitleFontPath = FontFolder + "/CinzelDecorative-Bold.asset";
        public const string NumericFontPath = FontFolder + "/Inter-SemiBold.asset";
        public const string ScrimTexturePath = UiFolder + "/Textures/MenuScrim.png";
        private const string SourceFontFolder = "Assets/ThirdParty/Fonts";

        /// <summary>Index of the 700 (bold) entry in a font asset's weight table.</summary>
        private const int BoldWeightIndex = 7;

        private const string ThemeContents =
            "@import url(\"unity-theme://default\");\n" +
            "@import url(\"Common.uss\");\n";

        [MenuItem("Buyucu Arena/Build UI Assets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(UiFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "UI");

            bool createdFonts = BuildFonts();
            if (BuildScrimTexture())
                AssetDatabase.ImportAsset(UiFolder + "/MainMenu.uss", ImportAssetOptions.ForceSynchronousImport);

            // Common.uss resolves its font url()s at import time; re-import it once the fonts exist.
            if (createdFonts || AssetDatabase.LoadAssetAtPath<StyleSheet>(CommonStylePath) == null)
            {
                AssetDatabase.ImportAsset(CommonStylePath, ImportAssetOptions.ForceSynchronousImport);
                if (AssetDatabase.LoadAssetAtPath<StyleSheet>(CommonStylePath) == null)
                    throw new System.InvalidOperationException($"Missing shared stylesheet: {CommonStylePath}");
            }

            var theme = WriteTheme();
            var panelSettings = LoadOrCreatePanelSettings();
            ConfigurePanelSettings(panelSettings, theme);
            EditorUtility.SetDirty(panelSettings);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Creates (once) and configures the three UI font assets. Returns true if any was created.</summary>
        public static bool BuildFonts()
        {
            if (!AssetDatabase.IsValidFolder(FontFolder))
                AssetDatabase.CreateFolder(UiFolder, "Fonts");

            bool created = false;
            var body = LoadOrCreateFont(BodyFontPath, SourceFontFolder + "/AlegreyaSans-Regular.ttf", ref created);
            var bold = LoadOrCreateFont(BoldFontPath, SourceFontFolder + "/AlegreyaSans-Bold.ttf", ref created);
            var title = LoadOrCreateFont(TitleFontPath, SourceFontFolder + "/CinzelDecorative-Bold.ttf", ref created);
            // Alegreya Sans only has old-style figures (0 looks like o); numbers use Inter's lining digits.
            var numeric = LoadOrCreateFont(NumericFontPath, SourceFontFolder + "/Inter-SemiBold.ttf", ref created);

            // -unity-font-style: bold picks the weight-table face instead of faking bold.
            ConfigureFont(body, bold, null);
            ConfigureFont(bold, bold, null);
            // Titles can show player names (winner line); anything Cinzel lacks falls back to Alegreya Bold.
            ConfigureFont(title, title, bold);
            ConfigureFont(numeric, numeric, bold);
            AssetDatabase.SaveAssets();
            return created;
        }

        /// <summary>
        /// Writes the main menu's left scrim: a horizontal near-black gradient, opaque on the left and
        /// fading out smoothly to the right (UI Toolkit USS has no gradients). Pixels are a pure function,
        /// so rewriting only when missing keeps git clean.
        /// </summary>
        public static bool BuildScrimTexture()
        {
            string fullPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), ScrimTexturePath);
            bool created = !File.Exists(fullPath);
            if (created)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                const int width = 512, height = 4;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color32[width * height];
                for (int x = 0; x < width; x++)
                {
                    float t = (x + 0.5f) / width;
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 1f, t));
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Lerp(0.86f, 0f, fade) * 255f);
                    for (int y = 0; y < height; y++) pixels[y * width + x] = new Color32(7, 5, 14, alpha);
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(ScrimTexturePath, ImportAssetOptions.ForceSynchronousImport);
            }

            if (AssetImporter.GetAtPath(ScrimTexturePath) is TextureImporter importer &&
                (importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp ||
                 importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency))
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return created;
        }

        private static FontAsset LoadOrCreateFont(string assetPath, string sourcePath, ref bool created)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath)
                ?? throw new System.InvalidOperationException($"Missing source font: {sourcePath}");
            var asset = FontAsset.CreateFontAsset(font)
                ?? throw new System.InvalidOperationException($"Could not create a font asset from {sourcePath}");
            string name = Path.GetFileNameWithoutExtension(assetPath);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, assetPath);
            // The atlas texture(s) and material must live inside the asset or they vanish on reload.
            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    var texture = asset.atlasTextures[i];
                    if (texture == null || AssetDatabase.Contains(texture)) continue;
                    texture.name = $"{name} Atlas{(i == 0 ? "" : " " + i)}";
                    AssetDatabase.AddObjectToAsset(texture, asset);
                }
            }
            if (asset.material != null && !AssetDatabase.Contains(asset.material))
            {
                asset.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            created = true;
            return asset;
        }

        private static void ConfigureFont(FontAsset asset, FontAsset boldFace, FontAsset fallback)
        {
            var so = new SerializedObject(asset);
            var weights = so.FindProperty("m_FontWeightTable");
            if (weights != null && weights.isArray)
            {
                if (weights.arraySize <= BoldWeightIndex) weights.arraySize = 10;
                var bold = weights.GetArrayElementAtIndex(BoldWeightIndex).FindPropertyRelative("regularTypeface");
                if (bold != null) bold.objectReferenceValue = boldFace;
            }
            // Ship the asset empty; glyphs are rasterised on demand from the bundled font file.
            var clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null) clear.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var fallbacks = asset.fallbackFontAssetTable ?? new System.Collections.Generic.List<FontAsset>();
            fallbacks.Clear();
            if (fallback != null) fallbacks.Add(fallback);
            asset.fallbackFontAssetTable = fallbacks;
            EditorUtility.SetDirty(asset);
        }

        private static ThemeStyleSheet WriteTheme()
        {
            string fullPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), ThemePath);
            // Only rewrite when the contents differ, so repeated builder runs leave git clean.
            if (!File.Exists(fullPath) || File.ReadAllText(fullPath) != ThemeContents)
                File.WriteAllText(fullPath, ThemeContents);

            AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceSynchronousImport);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null)
                throw new System.InvalidOperationException($"Theme did not import as a ThemeStyleSheet: {ThemePath}");
            return theme;
        }

        private static PanelSettings LoadOrCreatePanelSettings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(asset, PanelSettingsPath);
            return asset;
        }

        private static void ConfigurePanelSettings(PanelSettings settings, ThemeStyleSheet theme)
        {
            settings.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = 0;
            settings.clearColor = false;
            settings.clearDepthStencil = true;
        }
    }
}
