using System;
using BuyucuArena.Match;
using BuyucuArena.Networking;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Lobby panel (Lobby.uxml). Shown only while the match phase is Lobby. Pure view: every
    /// action is a request to <see cref="MatchDirector"/>; state is re-read from its synced data.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LobbyScreen : MonoBehaviour
    {
        [SerializeField] private SpellCatalog catalog;
        [SerializeField] private ProgressionSettings progression;
        [SerializeField] private SpellKit[] kits = new SpellKit[3];

        private VisualElement _root;
        private Label _header;
        private VisualElement _players;
        private Button _invite;
        private VisualElement _slots;
        private VisualElement _stocksButtons;
        private VisualElement _durationButtons;
        private Label _stocksValue;
        private Label _durationValue;
        private Button _ready;
        private Button _start;
        private Button _leave;
        private readonly Button[] _classButtons = new Button[ClassPalette.KitCount];
        private readonly Button[] _stockOptions = new Button[5];
        private readonly Button[] _durationOptions = new Button[4];

        private bool _shown;
        private bool _built;
        private int _stamp;
        private bool _hasStamp;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[LobbyScreen] UIDocument has no root visual element.", this);
                return;
            }

            _root = root.Q<VisualElement>("lobby-root");
            _header = root.Q<Label>("lobby-header");
            _players = root.Q<VisualElement>("lobby-players");
            _invite = root.Q<Button>("lobby-invite");
            _slots = root.Q<VisualElement>("lobby-slots");
            _stocksButtons = root.Q<VisualElement>("lobby-stocks");
            _durationButtons = root.Q<VisualElement>("lobby-durations");
            _stocksValue = root.Q<Label>("lobby-stocks-value");
            _durationValue = root.Q<Label>("lobby-duration-value");
            _ready = root.Q<Button>("lobby-ready");
            _start = root.Q<Button>("lobby-start");
            _leave = root.Q<Button>("lobby-leave");
            var classes = root.Q<VisualElement>("lobby-classes");
            if (_root == null || _header == null || _players == null || _invite == null || _slots == null ||
                _stocksButtons == null || _durationButtons == null || _stocksValue == null || _durationValue == null ||
                _ready == null || _start == null || _leave == null || classes == null)
            {
                Debug.LogError("[LobbyScreen] Lobby.uxml is missing required elements.", this);
                enabled = false;
                return;
            }

            _header.enableRichText = false;
            classes.Clear();
            _stocksButtons.Clear();
            _durationButtons.Clear();
            for (byte kit = 0; kit < ClassPalette.KitCount; kit++)
            {
                byte captured = kit;
                var button = new Button(() => MatchDirector.Instance?.RequestKit(captured))
                {
                    text = ClassPalette.NameOf(kit)
                };
                button.AddToClassList("button");
                button.AddToClassList(ClassPalette.UssClassOf(kit));
                classes.Add(button);
                _classButtons[kit] = button;
            }

            var stocks = MatchOptions.Stocks;
            for (int i = 0; i < _stockOptions.Length && i < stocks.Length; i++)
            {
                int value = stocks[i];
                _stockOptions[i] = AddOption(_stocksButtons, value.ToString(), () => RequestConfig(value, null));
            }

            var durations = MatchOptions.DurationsSeconds;
            for (int i = 0; i < _durationOptions.Length && i < durations.Length; i++)
            {
                int value = durations[i];
                _durationOptions[i] = AddOption(_durationButtons, MinutesText(value), () => RequestConfig(null, value));
            }

            _invite.clicked += OnInvite;
            _ready.clicked += OnReady;
            _start.clicked += OnStart;
            _leave.clicked += OnLeave;

            _built = true;
            _shown = false;
            _hasStamp = false;
        }

        private void OnDisable()
        {
            if (_built)
            {
                _invite.clicked -= OnInvite;
                _ready.clicked -= OnReady;
                _start.clicked -= OnStart;
                _leave.clicked -= OnLeave;
            }
            if (_shown) PlayerInputReader.SetBlocked(this, false);
            _shown = false;
            _built = false;
        }

        private void Update()
        {
            if (!_built) return;
            var director = MatchDirector.Instance;
            bool show = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Lobby;
            if (show != _shown)
            {
                _shown = show;
                _root.EnableInClassList("hidden", !show);
                PlayerInputReader.SetBlocked(this, show);
                _hasStamp = false;
            }
            if (!show) return;

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            int stamp = ComputeStamp(director);
            if (_hasStamp && stamp == _stamp) return;
            _stamp = stamp;
            _hasStamp = true;
            Rebuild(director);
        }

        private static int ComputeStamp(MatchDirector director)
        {
            var hash = new HashCode();
            hash.Add(director.HostClientId.Value);
            hash.Add(director.Stocks.Value);
            hash.Add(director.DurationSeconds.Value);
            hash.Add(director.ClientManager.Connection.ClientId);
            hash.Add(ConnectionService.Instance != null && ConnectionService.Instance.IsSteam);
            for (int i = 0; i < director.LobbyEntries.Count; i++)
            {
                var entry = director.LobbyEntries[i];
                hash.Add(entry.ClientId);
                hash.Add(entry.Name);
                hash.Add(entry.Kit);
                hash.Add(entry.Ready);
                hash.Add(entry.InMatch);
            }
            return hash.ToHashCode();
        }

        private void Rebuild(MatchDirector director)
        {
            int localId = director.ClientManager.Connection.ClientId;
            bool isHost = director.IsLocalHost;
            director.TryGetEntry(localId, out var local);
            byte localKit = local.Kit;
            bool localReady = local.Ready;

            director.TryGetEntry(director.HostClientId.Value, out var host);
            _header.text = $"LOBİ — {host.Name}'nin odası ({director.LobbyEntries.Count}/{LobbyRoster.MaxPlayers})";

            _players.Clear();
            bool everyoneReady = true;
            for (int i = 0; i < director.LobbyEntries.Count; i++)
            {
                var entry = director.LobbyEntries[i];
                bool entryIsHost = entry.ClientId == director.HostClientId.Value;
                if (!entryIsHost && !entry.Ready) everyoneReady = false;
                _players.Add(BuildPlayerRow(entry, entryIsHost, entry.ClientId == localId));
            }

            for (int i = 0; i < _classButtons.Length; i++)
                _classButtons[i].EnableInClassList("button--selected", i == localKit);
            BuildSlots(localKit);

            bool steam = ConnectionService.Instance != null && ConnectionService.Instance.IsSteam;
            _invite?.EnableInClassList("hidden", !steam);

            int stocks = director.Stocks.Value;
            int duration = director.DurationSeconds.Value;
            var stockValues = MatchOptions.Stocks;
            var durationValues = MatchOptions.DurationsSeconds;
            for (int i = 0; i < _stockOptions.Length && i < stockValues.Length; i++)
                _stockOptions[i]?.EnableInClassList("button--selected", stockValues[i] == stocks);
            for (int i = 0; i < _durationOptions.Length && i < durationValues.Length; i++)
                _durationOptions[i]?.EnableInClassList("button--selected", durationValues[i] == duration);
            _stocksButtons.EnableInClassList("hidden", !isHost);
            _durationButtons.EnableInClassList("hidden", !isHost);
            _stocksValue.text = stocks.ToString();
            _durationValue.text = MinutesText(duration);
            _stocksValue.EnableInClassList("hidden", isHost);
            _durationValue.EnableInClassList("hidden", isHost);

            _ready.EnableInClassList("button--selected", localReady);
            _start.EnableInClassList("hidden", !isHost);
            _start.SetEnabled(isHost && everyoneReady);
        }

        private VisualElement BuildPlayerRow(LobbyEntry entry, bool isHost, bool isLocal)
        {
            var row = new VisualElement();
            row.AddToClassList("list-row");
            if (isLocal) row.AddToClassList("list-row--highlight");

            var name = NewLabel(entry.Name, "label", "lobby__row-name");
            row.Add(name);
            var kit = NewLabel(ClassPalette.NameOf(entry.Kit), "label", "lobby__row-class", ClassPalette.UssClassOf(entry.Kit));
            row.Add(kit);
            row.Add(NewLabel(entry.Ready ? "Hazır" : "Bekliyor", "label", "lobby__row-status",
                entry.Ready ? "text-good" : "label-muted"));
            row.Add(NewLabel(isHost ? "(host)" : string.Empty, "label-muted", "lobby__row-tag"));
            return row;
        }

        private void BuildSlots(byte kitNumber)
        {
            _slots.Clear();
            if (catalog == null || kits == null || kitNumber >= kits.Length || kits[kitNumber] == null) return;
            var kit = kits[kitNumber];
            var ids = new byte[] { kit.Tree != null ? kit.Tree.SpellFor(0, default) : (byte)0,
                kit.Tree != null ? kit.Tree.SpellFor(1, default) : (byte)0 };
            string[] keys = { "Sol tık", "Sağ tık", "Q" };
            for (int slot = 0; slot < keys.Length; slot++)
            {
                string name = SpellName(ids, slot);
                if (name == null)
                {
                    int unlock = ProgressionRules.SlotUnlockLevels[slot];
                    name = $"Lv {unlock}";
                }
                _slots.Add(NewLabel($"{keys[slot]}: {name}", "label"));
            }

            string ultimate = catalog.TryGet(kit.UltimateSpellId, out var spell) ? spell.DisplayName : "?";
            int level = progression != null ? progression.UltimateLevel : ProgressionRules.MaxLevel;
            _slots.Add(NewLabel($"R: {ultimate} (Lv {level})", "label-muted"));
        }

        private string SpellName(byte[] ids, int slot)
        {
            if (ids == null || slot >= ids.Length) return null;
            return catalog.TryGet(ids[slot], out var spell) ? spell.DisplayName : "?";
        }

        private static Button AddOption(VisualElement parent, string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("button");
            button.AddToClassList("numeric");
            parent.Add(button);
            return button;
        }

        private static Label NewLabel(string text, params string[] classes)
        {
            var label = new Label(text) { enableRichText = false };
            foreach (var c in classes) label.AddToClassList(c);
            return label;
        }

        private static string MinutesText(int seconds) => $"{seconds / 60} dk";

        private static void RequestConfig(int? stocks, int? duration)
        {
            var director = MatchDirector.Instance;
            if (director == null || !director.IsLocalHost) return;
            director.RequestConfig(
                (byte)(stocks ?? director.Stocks.Value),
                (ushort)(duration ?? director.DurationSeconds.Value));
        }

        private void OnInvite() => ConnectionService.Instance?.OpenInviteOverlay();

        private void OnReady()
        {
            var director = MatchDirector.Instance;
            if (director == null) return;
            director.TryGetEntry(director.ClientManager.Connection.ClientId, out var local);
            director.RequestReady(!local.Ready);
        }

        private void OnStart() => MatchDirector.Instance?.RequestStart();

        private void OnLeave() => ConnectionService.Instance?.Leave();
    }
}
