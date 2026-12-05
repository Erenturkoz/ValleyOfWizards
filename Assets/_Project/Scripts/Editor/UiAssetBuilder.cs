using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Builds the UI Toolkit foundation: BuyucuTheme.tss (default runtime theme + Common.uss) and the
    /// shared PanelSettings.asset every UIDocument uses. Menu: Buyucu Arena → Build UI Assets.
    /// Common.uss and the UXML files are hand-written text assets; this builder only wires them up.
    /// </summary>
    public static class UiAssetBuilder
    {
        public const string UiFolder = "Assets/_Project/UI";
        public const string ThemePath = UiFolder + "/BuyucuTheme.tss";
        public const string CommonStylePath = UiFolder + "/Common.uss";
        public const string SettingsPanelUxmlPath = UiFolder + "/SettingsPanel.uxml";
        public const string PanelSettingsPath = UiFolder + "/PanelSettings.asset";

        private const string ThemeContents =
            "@import url(\"unity-theme://default\");\n" +
            "@import url(\"Common.uss\");\n";

        [MenuItem("Buyucu Arena/Build UI Assets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(UiFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "UI");

            if (AssetDatabase.LoadAssetAtPath<StyleSheet>(CommonStylePath) == null)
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
