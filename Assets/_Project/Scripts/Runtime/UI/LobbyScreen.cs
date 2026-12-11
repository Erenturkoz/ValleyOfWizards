using System;
using System.Collections.Generic;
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
    /// Lobby screen (Lobby.uxml). Shown only while the match phase is Lobby. Pure view: every
    /// action is a request to <see cref="MatchDirector"/>; state is re-read from its synced data
    /// and painted by <see cref="LobbyView"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LobbyScreen : MonoBehaviour
    {
        [SerializeField] private SpellCatalog catalog;
        [SerializeField] private ProgressionSettings progression;
        [SerializeField] private SpellKit[] kits = new SpellKit[ClassPalette.KitCount];

        private LobbyView _view;
        private bool _shown;
        private int _stamp;
        private bool _hasStamp;
        private LobbySpellModel[][] _kitSpells;
        private Sprite[] _kitEmblems;
        private readonly List<LobbyEntry> _entries = new(LobbyRoster.MaxPlayers);
        private readonly List<int> _order = new(LobbyRoster.MaxPlayers);

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[LobbyScreen] UIDocument has no root visual element.", this);
                return;
            }

            _view = LobbyView.TryCreate(root, new LobbyView.Actions
            {
                PickKit = kit => MatchDirector.Instance?.RequestKit(kit),
                Invite = OnInvite,
                ToggleReady = OnReady,
                Start = () => MatchDirector.Instance?.RequestStart(),
                Leave = () => ConnectionService.Instance?.Leave(),
                Config = RequestConfig
            });
            if (_view == null)
            {
                enabled = false;
                return;
            }

            LobbyKitInfo.Build(catalog, kits, out _kitSpells, out _kitEmblems);
            _shown = false;
            _hasStamp = false;
        }

        private void OnDisable()
        {
            if (_shown) PlayerInputReader.SetBlocked(this, false);
            _shown = false;
            _view = null;
        }

        private void Update()
        {
            if (_view == null) return;
            var director = MatchDirector.Instance;
            bool show = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Lobby;
            if (show != _shown)
            {
                _shown = show;
                _view.SetHidden(!show);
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
            _view.Apply(BuildModel(director));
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

        private LobbyViewModel BuildModel(MatchDirector director)
        {
            int localId = director.ClientManager.Connection.ClientId;
            int hostId = director.HostClientId.Value;
            director.TryGetEntry(localId, out var local);
            director.TryGetEntry(hostId, out var host);

            _entries.Clear();
            for (int i = 0; i < director.LobbyEntries.Count; i++) _entries.Add(director.LobbyEntries[i]);
            LobbyViewRules.CardOrder(_entries, hostId, _order);
            var cards = new LobbyCardModel[_order.Count];
            for (int i = 0; i < cards.Length; i++)
            {
                var entry = _entries[_order[i]];
                cards[i] = new LobbyCardModel
                {
                    Name = entry.Name,
                    Kit = entry.Kit,
                    Ready = entry.Ready,
                    Host = entry.ClientId == hostId,
                    Local = entry.ClientId == localId,
                    Emblem = entry.Kit < _kitEmblems.Length ? _kitEmblems[entry.Kit] : null
                };
            }

            int players = _entries.Count;
            int ready = LobbyViewRules.ReadyCount(_entries, hostId);
            return new LobbyViewModel
            {
                Header = $"{host.Name}'nin odası ({players}/{LobbyRoster.MaxPlayers})",
                Cards = cards,
                Steam = ConnectionService.Instance != null && ConnectionService.Instance.IsSteam,
                LocalKit = local.Kit,
                LocalReady = local.Ready,
                IsHost = director.IsLocalHost,
                Stocks = director.Stocks.Value,
                DurationSeconds = director.DurationSeconds.Value,
                ReadyLabel = LobbyViewRules.ReadyLabel(ready, players),
                StartReason = LobbyViewRules.StartReason(ready, players),
                CanStart = LobbyViewRules.CanStart(ready, players),
                KitEmblems = _kitEmblems,
                KitSpells = _kitSpells
            };
        }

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
    }
}
