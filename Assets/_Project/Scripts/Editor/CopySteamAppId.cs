using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Copies steam_appid.txt next to the built executable so Steam knows which app is running
    /// when the game is launched outside Steam (development only, App ID 480).
    /// </summary>
    public sealed class CopySteamAppId : IPostprocessBuildWithReport
    {
        private const string FileName = "steam_appid.txt";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platformGroup != BuildTargetGroup.Standalone)
                return;

            string source = Path.Combine(Directory.GetCurrentDirectory(), FileName);
            if (!File.Exists(source))
            {
                Debug.LogWarning($"[CopySteamAppId] {FileName} not found in the project root.");
                return;
            }

            string buildFolder = Path.GetDirectoryName(report.summary.outputPath);
            File.Copy(source, Path.Combine(buildFolder, FileName), overwrite: true);
        }
    }
}
