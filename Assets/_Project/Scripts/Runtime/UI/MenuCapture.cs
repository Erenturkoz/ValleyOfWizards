#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using BuyucuArena.Match;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Dev-only screenshot tool for the conductor. When a development player is started with
    /// <c>-capture-menu &lt;folder&gt;</c> it waits for the main menu to settle and saves:
    /// menu_main.png (as the player sees it), menu_local.png (local-mode column, sample Turkish name,
    /// focused address field), menu_settings.png (settings panel open), then hud_sample.png,
    /// countdown_sample.png and results_sample.png: the in-match UXML screens rendered over the
    /// vignette with sample values (no network session, no Steam lobby), then quits.
    /// It never writes the player's settings: values are set without notification, the name field is
    /// never focused (its blur handler saves), and the settings panel is closed by hiding it directly.
    /// Example: BuyucuArena.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -capture-menu C:\shots
    /// </summary>
    public sealed class MenuCapture : MonoBehaviour
    {
        private const string Argument = "-capture-menu";
        private const float SettleSeconds = 3f;
        private const float StepSeconds = 0.8f;
        private const string SampleName = "Çağrı Işıkgöz";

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
            var document = screen != null ? screen.GetComponent<UIDocument>() : null;
            var root = document != null ? document.rootVisualElement : null;
            if (root == null)
            {
                Debug.LogWarning("[MenuCapture] No MainMenuScreen found; only menu_main.png was taken.");
                Application.Quit();
                yield break;
            }

            root.Q("menu-steam")?.AddToClassList("hidden");
            root.Q("menu-hint")?.AddToClassList("hidden");
            root.Q("menu-local")?.RemoveFromClassList("hidden");
            root.Q<TextField>("menu-name")?.SetValueWithoutNotify(SampleName);
            var address = root.Q<TextField>("menu-address");
            address?.SetValueWithoutNotify("192.168.1.24");
            address?.Focus();
            yield return new WaitForSecondsRealtime(StepSeconds);
            yield return Shot("menu_local.png");

            var settings = root.Q("settings-panel");
            (settings?.userData as SettingsPanel)?.Show();
            yield return new WaitForSecondsRealtime(StepSeconds);
            yield return Shot("menu_settings.png");
            // SettingsPanel.Hide() would save settings; hide the element directly instead.
            if (settings != null) settings.style.display = DisplayStyle.None;

            var samples = FindFirstObjectByType<MenuCaptureSamples>();
            if (samples != null)
            {
                root.style.display = DisplayStyle.None;
                yield return CaptureSamples(samples, document.panelSettings);
            }
            Application.Quit();
        }

        private IEnumerator CaptureSamples(MenuCaptureSamples samples, PanelSettings panelSettings)
        {
            var hud = AddDocument(samples.hud, panelSettings, 10);
            if (hud != null)
            {
                FillHud(hud);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("hud_sample.png");
            }

            var lobby = AddDocument(samples.lobby, panelSettings, 20);
            if (lobby != null)
            {
                lobby.Q("countdown-root")?.RemoveFromClassList("hidden");
                var number = lobby.Q<Label>("countdown-number");
                if (number != null) number.text = "3";
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("countdown_sample.png");
                lobby.Q("countdown-root")?.AddToClassList("hidden");
            }

            var results = AddDocument(samples.results, panelSettings, 30);
            if (results != null)
            {
                FillResults(results);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("results_sample.png");
            }
        }

        private static VisualElement AddDocument(VisualTreeAsset tree, PanelSettings panelSettings, int order)
        {
            if (tree == null) return null;
            var go = new GameObject("Sample_" + tree.name);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.sortingOrder = order;
            document.visualTreeAsset = tree;
            return document.rootVisualElement;
        }

        private static void SetText(VisualElement root, string name, string text)
        {
            var label = root.Q<Label>(name);
            if (label == null) return;
            label.text = text;
            label.RemoveFromClassList("hidden");
        }

        private static void FillHud(VisualElement root)
        {
            root.Q("hud-root")?.RemoveFromClassList("hidden");
            SetText(root, "hud-timer", "4:07");
            SetText(root, "hud-remaining", "Kalan: 5 oyuncu");
            SetText(root, "hud-level", "Lv 3");
            SetText(root, "hud-class", "Ateş");
            SetText(root, "hud-health-text", "85 / 100");
            SetText(root, "hud-xp-text", "40/100");
            var health = root.Q("hud-health-fill");
            if (health != null) health.style.width = Length.Percent(85f);
            var xp = root.Q("hud-xp-fill");
            if (xp != null) xp.style.width = Length.Percent(40f);
            var hearts = root.Q("hud-hearts");
            if (hearts != null)
            {
                hearts.Clear();
                for (int i = 0; i < 3; i++)
                {
                    var heart = new VisualElement();
                    heart.AddToClassList("hud-heart");
                    if (i >= 2) heart.AddToClassList("hud-heart--empty");
                    hearts.Add(heart);
                }
            }
            string[] spells = { "Ateş Topu", "Alev Duvarı", "Kıvılcım", "Meteor" };
            string[] times = { "", "1.5", "0.8", "12.0" };
            for (int i = 0; i < spells.Length; i++)
            {
                SetText(root, $"hud-slot-{i}-name", spells[i]);
                SetText(root, $"hud-slot-{i}-time", times[i]);
            }
        }

        private static void FillResults(VisualElement root)
        {
            root.Q("results-root")?.RemoveFromClassList("hidden");
            SetText(root, "results-title", "Berabere: Çağrı Işıkgöz, Şule Öztürk, Kemal Yıldırımoğlu");
            SetText(root, "results-footer", "Lobiye dönülüyor: 10");
            var rows = root.Q("results-rows");
            if (rows == null) return;
            rows.Clear();
            rows.Add(ResultsScreen.BuildRow(new ResultRow { Rank = 1, Name = SampleName, Kit = 0, Kills = 12, Assists = 4, Deaths = 3, DamageDealt = 2480, Level = 6, Winner = true }, true));
            rows.Add(ResultsScreen.BuildRow(new ResultRow { Rank = 1, Name = "Şule Öztürk", Kit = 1, Kills = 10, Assists = 7, Deaths = 3, DamageDealt = 2105, Level = 6, Winner = true }, false));
            rows.Add(ResultsScreen.BuildRow(new ResultRow { Rank = 1, Name = "Kemal Yıldırımoğlu", Kit = 2, Kills = 9, Assists = 2, Deaths = 3, DamageDealt = 1990, Level = 5, Winner = true }, false));
            rows.Add(ResultsScreen.BuildRow(new ResultRow { Rank = 4, Name = "İpek", Kit = 2, Kills = 0, Assists = 1, Deaths = 5, DamageDealt = 310, Level = 1, Left = true }, false));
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
