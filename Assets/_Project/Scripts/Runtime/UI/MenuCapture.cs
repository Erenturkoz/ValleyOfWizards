#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using BuyucuArena.Match;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Dev-only screenshot tool for the conductor. When a development player is started with
    /// <c>-capture-menu &lt;folder&gt;</c> it waits for the main menu to settle and saves:
    /// menu_main.png (as the player sees it), menu_local.png (local-mode column, sample Turkish name,
    /// focused address field), menu_settings.png (settings panel open), then hud_level1/8/16.png, hud_scale60/100/120.png,
    /// tree_empty/partial/full/hud120.png, countdown_sample.png and results_sample.png: the in-match UXML
    /// screens rendered over the vignette with sample view-model data (no network session, no Steam
    /// lobby), then quits.
    /// It never writes the player's settings: values are set without notification, the name field is
    /// never focused (its blur handler saves), and the settings panel is closed by hiding it directly.
    /// Example: BuyucuArena.exe -capture-size 1280x720 -capture-menu C:\shots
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
            // Optional "-capture-size 1280x720": the player otherwise keeps its saved window size.
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], "-capture-size", StringComparison.OrdinalIgnoreCase)) continue;
                string[] size = args[i + 1].Split('x');
                if (size.Length == 2 && int.TryParse(size[0], out int w) && int.TryParse(size[1], out int h))
                    Screen.SetResolution(w, h, FullScreenMode.Windowed);
            }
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
                var slots = HudSlotView.CreateRow(hud.Q("hud-slots"));
                var dashHost = hud.Q("hud-dash");
                var dash = dashHost != null ? new DashIndicatorView(dashHost) : null;
                var dashSamples = samples.dashSamples ?? System.Array.Empty<MenuCaptureSamples.DashSample>();
                ApplyDash(dash, dashSamples, 0);
                FillHud(hud, slots, samples, 1, 150, 150, 3, 3, 0.3f, "12/40", 0,
                    new float[6], new float[6], 100f);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("hud_level1.png");

                // Level 8: Q chosen, E not chosen yet, Patlama on cooldown, Q in its 5 s tree-change lock.
                ApplyDash(dash, dashSamples, 1);
                FillHud(hud, slots, samples, 8, 112, 165, 2, 3, 0.55f, "520/700", 2,
                    new[] { 0f, 2.1f, 4.2f, 0f, 0f, 0f }, new[] { 0f, 3f, 5f, 0f, 0f, 0f }, 64f);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("hud_level8.png");

                // Level 16: every slot open, Meteor cooling, low health.
                ApplyDash(dash, dashSamples, 0);
                FillHud(hud, slots, samples, 16, 38, 190, 1, 3, 0.2f, "2150/2400", 1,
                    new[] { 0f, 0f, 0f, 0.6f, 0f, 14.3f }, new[] { 0f, 0f, 0f, 1f, 0f, 25f }, 12f);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("hud_level16.png");

                // The other classes' dash boxes (Su at 1 of 2 charges, Su ready, Buz empty), one picture each.
                for (int i = 2; i < dashSamples.Length; i++)
                {
                    ApplyDash(dash, dashSamples, i);
                    var classLabel = hud.Q<Label>("hud-class");
                    if (classLabel != null)
                    {
                        classLabel.text = ClassPalette.NameOf(dashSamples[i].kit);
                        classLabel.style.color = ClassPalette.ColorOf(dashSamples[i].kit);
                    }
                    yield return new WaitForSecondsRealtime(StepSeconds);
                    yield return Shot("hud_dash_" + i + ".png");
                }
                ApplyDash(dash, dashSamples, 0);
                var fireLabel = hud.Q<Label>("hud-class");
                if (fireLabel != null)
                {
                    fireLabel.text = ClassPalette.NameOf(0);
                    fireLabel.style.color = ClassPalette.ColorOf(0);
                }

                FillKillFeed(hud, samples);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("hud_killfeed.png");

                // HUD size setting: the same picture at the smallest, default and largest size.
                foreach (int percent in new[] { 60, 100, 120 })
                {
                    HudScreen.ApplyScale(hud, percent / 100f);
                    yield return new WaitForSecondsRealtime(StepSeconds);
                    yield return Shot("hud_scale" + percent + ".png");
                }
                HudScreen.ApplyScale(hud, 1f);

                FillScoreboard(hud);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("scoreboard_sample.png");
                hud.Q("scoreboard-root")?.AddToClassList("hidden");
            }

            var treeRoot = AddDocument(samples.skillTree, panelSettings, 15);
            var tree = samples.sampleKit != null ? samples.sampleKit.Tree : null;
            if (treeRoot != null && tree != null)
            {
                var view = new SkillTreeView(treeRoot);
                view.SetBottomReserve(HudScaleRules.BottomReserve(1f));
                view.Visible = true;
                hud?.Q("hud-points")?.AddToClassList("hidden");
                hud?.Q("hud-root")?.AddToClassList("hud--tree-open");
                byte ultimate = samples.sampleKit.UltimateSpellId;
                var content = new SkillTreeAssetContent(tree);
                System.Func<byte, SpellDefinition> lookup = id => samples.spells != null && samples.spells.TryGet(id, out var spell) ? spell : null;

                // Empty tree at level 1: one point, every branch closed but the three centre nodes.
                ShowTree(view, new SkillTreeViewModel(content, lookup, default, 1, ultimate), -1);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("tree_empty.png");

                // Level 12, a middle build in the first branch; hovering a far node of another branch lights the way to it.
                int level = 12;
                var partial = default(SkillTreeState);
                BuildTo(ref partial, 4, level);
                BuildTo(ref partial, 8, level);
                BuildTo(ref partial, 14, level);
                byte far = 16 + 10;
                ShowTree(view, new SkillTreeViewModel(content, lookup, partial, level, ultimate), far);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("tree_partial.png");

                // Level 20 with two keystones, dead: editing still works.
                level = 20;
                var full = default(SkillTreeState);
                BuildTo(ref full, 6, level);
                BuildTo(ref full, 16 + 6, level);
                BuildTo(ref full, 4, level);
                BuildTo(ref full, 16 + 4, level);
                ShowTree(view, new SkillTreeViewModel(content, lookup, full, level, ultimate, dead: true), 6);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("tree_full.png");

                // The largest HUD size: the tree must stay clear of the spell bar.
                HudScreen.ApplyScale(hud, 1.2f);
                view.SetBottomReserve(HudScaleRules.BottomReserve(1.2f));
                ShowTree(view, new SkillTreeViewModel(content, lookup, partial, 12, ultimate), far);
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("tree_hud120.png");

                // Fırtına at level 20, HUD 120 percent: the right card with the longest spell-move notes must still show "Kapat (K)".
                var stormKit = samples.kits != null && samples.kits.Length > 2 ? samples.kits[2] : null;
                if (stormKit != null && stormKit.Tree != null)
                {
                    var stormContent = new SkillTreeAssetContent(stormKit.Tree);
                    SkillTreeViewModel stormModel = null;
                    int stormNotes = -1;
                    for (ulong bits = 0; bits < 8; bits++)
                    {
                        var candidate = new SkillTreeViewModel(stormContent, lookup, new SkillTreeState { OptionBits = bits }, 20, stormKit.UltimateSpellId);
                        int notes = CountMoveNotes(candidate);
                        if (notes <= stormNotes) continue;
                        stormNotes = notes;
                        stormModel = candidate;
                    }
                    view.Apply(stormModel, ClassPalette.NameOf(2), ClassPalette.ColorOf(2));
                    view.SetHover(-1, null);
                    yield return new WaitForSecondsRealtime(StepSeconds);
                    yield return Shot("tree_storm_hud120.png");
                }
                HudScreen.ApplyScale(hud, 1f);
                view.Visible = false;
                hud?.Q("hud-root")?.RemoveFromClassList("hud--tree-open");
            }

            if (hud != null) hud.style.display = DisplayStyle.None;
            var lobby = AddDocument(samples.lobby, panelSettings, 20);
            if (lobby != null)
            {
                var lobbyView = LobbyView.TryCreate(lobby, new LobbyView.Actions());
                if (lobbyView != null)
                {
                    lobbyView.Apply(SampleLobby(samples));
                    lobbyView.SetHidden(false);
                    yield return new WaitForSecondsRealtime(StepSeconds);
                    yield return Shot("lobby_sample.png");
                    lobbyView.SetHidden(true);
                }
                lobby.Q("countdown-root")?.RemoveFromClassList("hidden");
                var number = lobby.Q<Label>("countdown-number");
                if (number != null) number.text = "3";
                yield return new WaitForSecondsRealtime(StepSeconds);
                yield return Shot("countdown_sample.png");
                yield return Shot("lobby_countdown.png");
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

        private static LobbyViewModel SampleLobby(MenuCaptureSamples samples)
        {
            LobbyKitInfo.Build(samples.spells, samples.kits, out var spells, out var emblems);
            LobbyCardModel Card(string name, byte kit, bool ready, bool host = false, bool local = false) =>
                new LobbyCardModel { Name = name, Kit = kit, Ready = ready, Host = host, Local = local, Emblem = emblems[kit] };
            return new LobbyViewModel
            {
                Header = "Çağrı'nın odası (6/8)",
                Cards = new[]
                {
                    Card("Çağrı Işıkgöz", 1, false, host: true, local: true), Card("Defne", 0, true),
                    Card("Kuzgun", 2, true), Card("Şule Öztürk", 1, false),
                    Card("Tolga_Alev", 0, true), Card("İpek", 2, true)
                },
                Steam = true,
                LocalKit = 1,
                IsHost = true,
                Stocks = 3,
                DurationSeconds = 480,
                ReadyLabel = LobbyViewRules.ReadyLabel(5, 6),
                StartReason = LobbyViewRules.StartReason(5, 6),
                CanStart = false,
                KitEmblems = emblems,
                KitSpells = spells
            };
        }

        /// <summary>Takes the nodes on the shortest way to <paramref name="target"/> one by one, as far as the points reach.</summary>
        private static void BuildTo(ref SkillTreeState state, byte target, int level)
        {
            for (int guard = 0; guard < SkillTreeTopology.NodeCount; guard++)
            {
                ulong path = SkillTreeRules.PathTo(state.Taken, target);
                if (path == 0) return;
                bool took = false;
                for (byte node = 0; node < SkillTreeTopology.NodeCount && !took; node++)
                    if ((path & (1UL << node)) != 0) took = SkillTreeRules.TryTake(ref state, node, level);
                if (!took) return;
            }
        }

        private static int CountMoveNotes(SkillTreeViewModel model)
        {
            int count = 0;
            foreach (var choice in model.Choices)
                foreach (var candidate in choice.Candidates)
                    for (int at = candidate.Note.IndexOf("slotunda", System.StringComparison.Ordinal); at >= 0;
                        at = candidate.Note.IndexOf("slotunda", at + 1, System.StringComparison.Ordinal)) count++;
            return count;
        }

        private static void ShowTree(SkillTreeView view, SkillTreeViewModel model, int hovered)
        {
            view.Apply(model, ClassPalette.NameOf(0), ClassPalette.ColorOf(0));
            view.SetHover(hovered, hovered >= 0 ? model.Hover((byte)hovered) : null);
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

        private static void ApplyDash(DashIndicatorView view, MenuCaptureSamples.DashSample[] samples, int index)
        {
            if (view == null || index < 0 || index >= samples.Length) return;
            var sample = samples[index];
            var model = DashIndicatorModel.Create(sample.charges, sample.maxCharges, sample.recharge, sample.seconds);
            view.Apply(model, sample.kit);
        }

        // Fire kit sample loadout per slot: Ateş Topu, Patlama, Kıvılcım, Rüzgâr Darbesi, Lav Gölü, Meteor.
        private static readonly byte[] SampleSpells = { 1, 2, 11, 7, 12, 8 };

        private static void FillHud(VisualElement root, HudSlotView[] slots, MenuCaptureSamples samples, int level,
            int health, int maxHealth, int stocks, int totalStocks, float xpFill, string xpText, int points,
            float[] remaining, float[] total, float energy)
        {
            root.Q("hud-root")?.RemoveFromClassList("hidden");
            SetText(root, "hud-timer", "4:07");
            SetText(root, "hud-remaining", "Kalan: 5 oyuncu");
            SetText(root, "hud-rank", "2/8");
            SetText(root, "hud-kills", "9");
            SetText(root, "hud-level", level.ToString());
            SetText(root, "hud-class", "Ateş");
            var cls = root.Q<Label>("hud-class");
            if (cls != null) cls.style.color = ClassPalette.ColorOf(0);
            SetText(root, "hud-health-text", health + " / " + maxHealth);
            SetText(root, "hud-xp-text", xpText);
            SetText(root, "hud-energy-text", EnergyBarModel.Label(energy, 100f));
            var energyFill = root.Q("hud-energy-fill");
            if (energyFill != null) energyFill.style.width = Length.Percent(EnergyBarModel.Fraction(energy, 100f) * 100f);
            var fill = root.Q("hud-health-fill");
            if (fill != null)
            {
                float f = health / (float)maxHealth;
                fill.style.width = Length.Percent(f * 100f);
                var lag = root.Q("hud-health-lag");
                if (lag != null) lag.style.width = Length.Percent(f * 100f);
                fill.EnableInClassList("bar__fill--low", f < 0.3f);
                fill.EnableInClassList("bar__fill--health", f >= 0.3f);
            }
            var xp = root.Q("hud-xp-fill");
            if (xp != null) xp.style.width = Length.Percent(xpFill * 100f);
            var hearts = root.Q("hud-hearts");
            if (hearts != null)
            {
                hearts.Clear();
                for (int i = 0; i < totalStocks; i++)
                {
                    var heart = new VisualElement();
                    heart.AddToClassList("hud-heart");
                    if (i >= stocks) heart.AddToClassList("hud-heart--empty");
                    hearts.Add(heart);
                }
            }
            int shown = -1;
            HudScreen.ShowPoints(root.Q("hud-points"), root.Q<Label>("hud-points-text"), points, ref shown);
            for (int i = 0; i < slots.Length; i++)
            {
                SpellDefinition spell = null;
                // Level 8 sample: E open but not chosen yet.
                bool chosen = !(level < 12 && i == 3);
                if (chosen && samples.spells != null) samples.spells.TryGet(SampleSpells[i], out spell);
                slots[i].Apply(HudSlotViewModel.Create(i, level, spell, remaining[i], total[i],
                    spell == null || spell.EnergyCost <= energy));
            }
        }

        private static void FillKillFeed(VisualElement root, MenuCaptureSamples samples)
        {
            var feed = root.Q("hud-killfeed");
            if (feed == null) return;
            feed.Clear();
            // Fire kit sample spells: 1 Ateş Topu, 2 Patlama, 8 Meteor, 12 Lav Gölü.
            feed.Add(KillFeedView.BuildRow(new KillFeedEntry { Kind = KillFeedKind.Kill, ActorName = "Defne", ActorKit = 1,
                TargetName = "Çınar", TargetKit = 0, SpellId = 2 }, samples.spells, SampleName));
            feed.Add(KillFeedView.BuildRow(new KillFeedEntry { Kind = KillFeedKind.Kill, ActorName = SampleName, ActorKit = 0,
                TargetName = "Bora", TargetKit = 2, SpellId = 8 }, samples.spells, SampleName));
            feed.Add(KillFeedView.BuildRow(new KillFeedEntry { Kind = KillFeedKind.Kill, ActorName = "Tolga_Alev", ActorKit = 0,
                TargetName = "Yiğit", TargetKit = 1, SpellId = 12, Eliminated = true }, samples.spells, SampleName));
            feed.Add(KillFeedView.BuildRow(new KillFeedEntry { Kind = KillFeedKind.Died, TargetName = "Selin",
                TargetKit = 1 }, samples.spells, SampleName));
        }

        private static void FillScoreboard(VisualElement root)
        {
            root.Q("scoreboard-root")?.RemoveFromClassList("hidden");
            SetText(root, "scoreboard-time", "6:42");
            SetText(root, "scoreboard-alive", "5 / 8");
            var rows = new System.Collections.Generic.List<ScoreEntry>
            {
                Sample(1, "Defne", 1, 8, 12, 2, 3), Sample(2, SampleName, 0, 7, 9, 3, 2),
                Sample(3, "Kuzgun", 2, 7, 8, 4, 2), Sample(4, "Tolga_Alev", 0, 6, 7, 4, 1),
                Sample(5, "Şule Öztürk", 1, 5, 4, 5, 0), Sample(6, "İpek", 2, 4, 3, 5, 1),
                Sample(7, "Yiğit", 1, 3, 1, 6, 0), Sample(8, "Bora", 2, 3, 0, 5, 0, left: true)
            };
            ScoreboardRules.Order(rows);
            ScoreboardView.Populate(root.Q("scoreboard-rows"), rows, 2, 3);
        }

        private static ScoreEntry Sample(int id, string name, byte kit, int level, int kills, int deaths, int stocks,
            bool left = false) => new ScoreEntry
        {
            ClientId = id, Name = name, Kit = kit, Level = (byte)level, Kills = (ushort)kills,
            Deaths = (ushort)deaths, Stocks = (byte)stocks, Left = left
        };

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
