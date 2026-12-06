#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Dev-only screenshot tool for the conductor. When a development player is started with
    /// <c>-capture-menu &lt;folder&gt;</c> it waits for the main menu to settle, saves
    /// menu_main.png (as the player sees it), menu_local.png (local-mode column with sample Turkish
    /// text in the inputs, to prove contrast and glyphs) and menu_settings.png (settings panel open),
    /// then quits. Nothing is saved to the player's settings. Without the argument it does nothing.
    /// Example: BuyucuArena.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -capture-menu C:\shots
    /// </summary>
    public sealed class MenuCapture : MonoBehaviour
    {
        private const string Argument = "-capture-menu";
        private const float SettleSeconds = 3f;
        private const float StepSeconds = 0.8f;

        private string _folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor) return;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], Argument, StringComparison.OrdinalIgnoreCase)) continue;
                var go = new GameObject(nameof(MenuCapture));
                DontDestroyOnLoad(go);
                go.AddComponent<MenuCapture>()._folder = args[i + 1];
                return;
            }
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_folder);
            yield return new WaitForSecondsRealtime(SettleSeconds);
            yield return Shot("menu_main.png");

            var screen = FindFirstObjectByType<MainMenuScreen>();
            var root = screen != null ? screen.GetComponent<UIDocument>().rootVisualElement : null;
            if (root != null)
            {
                root.Q("menu-steam")?.AddToClassList("hidden");
                root.Q("menu-hint")?.AddToClassList("hidden");
                root.Q("menu-local")?.RemoveFromClassList("hidden");
                var name = root.Q<TextField>("menu-name");
                name?.SetValueWithoutNotify("Çağrı Işıkgöz");
                root.Q<TextField>("menu-address")?.SetValueWithoutNotify("192.168.1.24");
                name?.Focus();
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("menu_local.png");

                // Opening settings blurs the name field, which restores the saved name; put the sample back.
                (root.Q("settings-panel")?.userData as SettingsPanel)?.Show();
                name?.SetValueWithoutNotify("Çağrı Işıkgöz");
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("menu_settings.png");
            }
            else
            {
                Debug.LogWarning("[MenuCapture] No MainMenuScreen found; only menu_main.png was taken.");
            }

            Application.Quit();
        }

        private IEnumerator Shot(string file)
        {
            string path = Path.Combine(_folder, file);
            ScreenCapture.CaptureScreenshot(path);
            // The capture is written at the end of the frame; give it a few frames before changing the UI.
            for (int i = 0; i < 5; i++) yield return null;
            Debug.Log("[MenuCapture] saved " + path);
        }
    }
}
#endif
