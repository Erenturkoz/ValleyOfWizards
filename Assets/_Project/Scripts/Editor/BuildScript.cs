using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Menu: Buyucu Arena → Build Windows. Batch: -executeMethod BuyucuArena.Editor.BuildScript.BuildWindows
    /// Output: Builds/Windows/BuyucuArena.exe
    /// </summary>
    public static class BuildScript
    {
        private const string OutputPath = "Builds/Windows/BuyucuArena.exe";

        [MenuItem("Buyucu Arena/Build Windows")]
        public static void BuildWindows()
        {
            // The Steam overlay (Shift+Tab, invite dialog) often fails to hook D3D12 when the
            // game is started outside Steam; Direct3D 11 is the reliable choice for friend tests.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BuildScript] {report.summary.result}: {report.summary.outputPath} " +
                      $"({report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB)");

            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
