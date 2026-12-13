using System;
using System.Collections;
using System.Collections.Generic;
using BuyucuArena.Elements;
using BuyucuArena.Networking;
using BuyucuArena.Spells;
using BuyucuArena.Training;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;

namespace BuyucuArena.Match
{
    /// <summary>Scene-owned networking adapter for the pure lobby, flow and ranking rules.</summary>
    [RequireComponent(typeof(NetworkObject), typeof(PlayerSpawner), typeof(DummySpawner))]
    public sealed class MatchDirector : NetworkBehaviour
    {
        public static MatchDirector Instance { get; private set; }
        public readonly SyncVar<MatchPhase> Phase = new();
        public readonly SyncVar<byte> Stocks = new(3);
        public readonly SyncVar<ushort> DurationSeconds = new(480);
        public readonly SyncVar<int> HostClientId = new(-1);
        public readonly SyncVar<MatchEndReason> EndReason = new();
        public readonly SyncList<LobbyEntry> LobbyEntries = new();
        public readonly SyncList<ResultRow> Results = new();
        public readonly SyncList<ScoreEntry> Scores = new();
        private readonly SyncVar<double> _phaseEndsAt = new();
        private readonly SyncVar<int> _playersWithStocks = new();
        private readonly SyncList<int> _eliminated = new();
        public static event Action<KillFeedEntry> KillFeed;
        /// <summary>Client/host notification in LateUpdate: synchronized state is consistent now.</summary>
        public static event Action PhaseChanged;
        /// <summary>Client/host notification in LateUpdate: the complete roster and synchronized state are consistent now.</summary>
        public static event Action EntriesChanged;

        private LobbyRoster _lobby;
        private MatchFlow _flow;
        private PlayerSpawner _players;
        private DummySpawner _dummies;
        private readonly Dictionary<int, LobbyEntry> _participants = new();
        private readonly List<LobbyMember> _countdownParticipants = new(8);
        private readonly HashSet<int> _nameRequested = new();
        private readonly HashSet<int> _named = new();
        private readonly HashSet<int> _rejected = new();
        private readonly List<PlayerTally> _tallies = new(8);
        private readonly List<PlayerTally> _ranked = new(8);
        private readonly List<int> _winners = new(8);
        private bool _serverReady;
        private bool _phaseDirty;
        private bool _entriesDirty;

        public int PlayersWithStocks => _playersWithStocks.Value;
        public int LocalClientId => IsClientStarted ? ClientManager.Connection.ClientId : -1;
        public bool IsLocalHost => IsClientStarted && HostClientId.Value >= 0 &&
            ClientManager.Connection.ClientId == HostClientId.Value;
        /// <summary>True for everyone in Lobby/Countdown. Consumers combine this with Phase == Playing.</summary>
        public bool LocalIsSpectator => Phase.Value == MatchPhase.Lobby || Phase.Value == MatchPhase.Countdown ||
            !IsClientStarted ||
            !TryGetEntry(ClientManager.Connection.ClientId, out var entry) || !entry.InMatch ||
            _eliminated.Contains(entry.ClientId);
        // A deadline on FishNet's synchronized server clock avoids one-way latency and
        // frame-rate drift from receiving and locally decrementing a remaining-time value.
        public float SecondsRemaining => Phase.Value == MatchPhase.Lobby || TimeManager == null ? 0f :
            Mathf.Max(0f, (float)(_phaseEndsAt.Value - TimeManager.TicksToTime(TimeManager.Tick)));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            KillFeed = null;
            PhaseChanged = null;
            EntriesChanged = null;
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            Instance = this;
            _players = GetComponent<PlayerSpawner>();
            _dummies = GetComponent<DummySpawner>();
            Phase.OnChange += OnPhaseChanged;
            LobbyEntries.OnChange += OnEntriesChanged;
        }

        public override void OnStopNetwork()
        {
            Phase.OnChange -= OnPhaseChanged;
            LobbyEntries.OnChange -= OnEntriesChanged;
            _phaseDirty = false;
            _entriesDirty = false;
            if (Instance == this) Instance = null;
            base.OnStopNetwork();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _lobby = new LobbyRoster();
            _flow = new MatchFlow();
            _flow.PhaseChanged += EnterPhase;
            _players.ServerDeath += OnServerDeath;
            ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            NetworkManager.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
            ConnectionService.BeforeHostStops += OnBeforeHostStops;
            TimeManager.OnTick += OnServerTick;
            _serverReady = true;
        }

        public override void OnStopServer()
        {
            _serverReady = false;
            StopAllCoroutines();
            TimeManager.OnTick -= OnServerTick;
            ConnectionService.BeforeHostStops -= OnBeforeHostStops;
            NetworkManager.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
            ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            _players.ServerDeath -= OnServerDeath;
            _players.ServerCancelRespawns();
            _flow.PhaseChanged -= EnterPhase;
            _nameRequested.Clear();
            _named.Clear();
            _rejected.Clear();
            _participants.Clear();
            _countdownParticipants.Clear();
            base.OnStopServer();
        }

        private void Update()
        {
            if (!_serverReady || !IsServerStarted) return;
            // Arena_Dev loads AFTER the server and often after LoadedStartScenes has fired.
            // Update runs after scene NetworkObjects initialize. Repeating the idempotent
            // path also waits for observation before sending scene-object TargetRpcs.
            foreach (var connection in ServerManager.Clients.Values)
                if (!_named.Contains(connection.ClientId) && connection.IsActive && connection.LoadedStartScenes(true))
                    ServerJoin(connection);
        }

        private void LateUpdate()
        {
            if (!IsClientStarted) return;
            // Sync callbacks run while the packet is being read (including each Clear/Add).
            // Defer consumers until all synchronized fields and list operations are applied.
            bool phaseDirty = _phaseDirty;
            bool entriesDirty = _entriesDirty;
            _phaseDirty = false;
            _entriesDirty = false;
            if (phaseDirty) PhaseChanged?.Invoke();
            if (entriesDirty) EntriesChanged?.Invoke();
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer && _serverReady) ServerJoin(connection);
        }

        private void ServerJoin(NetworkConnection connection)
        {
            if (!connection.IsActive || _rejected.Contains(connection.ClientId)) return;
            int id = connection.ClientId;
            if (!_lobby.TryGet(id, out _))
            {
                // Wait until the RPC receiver exists before rejecting a full lobby.
                if (_lobby.Members.Count >= LobbyRoster.MaxPlayers && !NetworkObject.Observers.Contains(connection))
                    return;
                if (!_lobby.TryJoin(id))
                {
                    _rejected.Add(id);
                    RpcLobbyFull(connection);
                    StartCoroutine(DisconnectRejected(connection));
                    return;
                }
                PublishEntries();
            }
            if (connection.IsLocalClient) HostClientId.Value = id;
            if (NetworkObject.Observers.Contains(connection) && _nameRequested.Add(id))
                RpcRequestName(connection);
        }

        private IEnumerator DisconnectRejected(NetworkConnection connection)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            if (connection.IsActive) connection.Disconnect(false);
        }

        [TargetRpc]
        private void RpcLobbyFull(NetworkConnection connection)
        {
            var service = ConnectionService.Instance;
            if (service != null) service.SetPendingMessage("Lobi dolu");
        }

        [TargetRpc]
        private void RpcRequestName(NetworkConnection connection) => SubmitName(PlayerIdentity.LocalName);

        [ServerRpc(RequireOwnership = false)]
        private void SubmitName(string name, NetworkConnection sender = null)
        {
            if (sender == null || !_nameRequested.Contains(sender.ClientId) ||
                !_lobby.TryGet(sender.ClientId, out _) || !_named.Add(sender.ClientId)) return;
            _lobby.SetName(sender.ClientId, name);
            PublishEntries();
        }

        public bool TryGetEntry(int clientId, out LobbyEntry entry)
        {
            foreach (var candidate in LobbyEntries)
                if (candidate.ClientId == clientId) { entry = candidate; return true; }
            entry = default;
            return false;
        }

        public void RequestKit(byte kit) => RpcRequestKit(kit);

        [ServerRpc(RequireOwnership = false)]
        private void RpcRequestKit(byte kit, NetworkConnection sender = null)
        {
            if (sender != null && _flow.Phase == MatchPhase.Lobby && _lobby.SetKit(sender.ClientId, kit))
                PublishEntries();
        }

        public void RequestReady(bool ready) => RpcRequestReady(ready);

        [ServerRpc(RequireOwnership = false)]
        private void RpcRequestReady(bool ready, NetworkConnection sender = null)
        {
            if (sender != null && _flow.Phase == MatchPhase.Lobby && _lobby.SetReady(sender.ClientId, ready))
                PublishEntries();
        }

        private bool IsHostRequest(NetworkConnection sender) => sender != null && sender.IsActive &&
            sender.IsLocalClient && sender.ClientId == HostClientId.Value && _lobby.TryGet(sender.ClientId, out _);

        public void RequestConfig(byte stocks, ushort durationSeconds) => RpcRequestConfig(stocks, durationSeconds);

        [ServerRpc(RequireOwnership = false)]
        private void RpcRequestConfig(byte stocks, ushort durationSeconds, NetworkConnection sender = null)
        {
            if (!IsHostRequest(sender) || _flow.Phase != MatchPhase.Lobby ||
                !MatchOptions.IsValid(new MatchConfig(stocks, durationSeconds))) return;
            Stocks.Value = stocks;
            DurationSeconds.Value = durationSeconds;
        }

        public void RequestStart() => RpcRequestStart();

        [ServerRpc(RequireOwnership = false)]
        private void RpcRequestStart(NetworkConnection sender = null)
        {
            if (!IsHostRequest(sender) || !_lobby.CanStart(HostClientId.Value)) return;
            _flow.TryStartCountdown(DurationSeconds.Value);
        }

        public void RequestEndMatch() => RpcRequestEndMatch();

        [ServerRpc(RequireOwnership = false)]
        private void RpcRequestEndMatch(NetworkConnection sender = null)
        {
            if (IsHostRequest(sender)) _flow.TryEnd(MatchEndReason.HostEnded);
        }

        private void OnServerTick()
        {
            if (!_serverReady) return;
            if (_flow.Phase == MatchPhase.Playing &&
                MatchRules.ShouldEndEarly(_players.ServerParticipantCount, _players.ServerPlayersWithStocks))
            {
                _flow.TryEnd(MatchEndReason.LastStanding);
                return;
            }
            _flow.Tick((float)TimeManager.TickDelta);
        }

        private void EnterPhase(MatchPhase phase)
        {
            EndReason.Value = _flow.EndReason;
            _phaseEndsAt.Value = TimeManager.TicksToTime(TimeManager.Tick) + _flow.SecondsRemaining;
            Phase.Value = phase;
            switch (phase)
            {
                case MatchPhase.Countdown:
                    _lobby.Locked = true;
                    _lobby.MarkAllInMatch();
                    _countdownParticipants.Clear();
                    foreach (var member in _lobby.Members)
                        _countdownParticipants.Add(new LobbyMember
                        {
                            ClientId = member.ClientId, Name = member.Name, Kit = member.Kit,
                            Ready = member.Ready, InMatch = true
                        });
                    Results.Clear();
                    Scores.Clear();
                    PublishEntries();
                    break;
                case MatchPhase.Playing:
                    _participants.Clear();
                    _eliminated.Clear();
                    // A same-ID rejoin has InMatch=false and cannot inherit a countdown seat.
                    _countdownParticipants.RemoveAll(member =>
                        !_lobby.TryGet(member.ClientId, out var current) || !current.InMatch ||
                        !ServerManager.Clients.TryGetValue(member.ClientId, out var connection) || !connection.IsActive);
                    foreach (var member in _countdownParticipants)
                        _participants.Add(member.ClientId, EntryOf(member));
                    _players.ServerStartMatch(_countdownParticipants, new MatchConfig(Stocks.Value, DurationSeconds.Value));
                    _playersWithStocks.Value = _players.ServerPlayersWithStocks;
                    if (_players.ServerParticipantCount == 1) _dummies.ServerSpawnDummies();
                    PublishEntries();
                    PublishScores();
                    break;
                case MatchPhase.Results:
                    _players.ServerCancelRespawns();
                    BuildResults();
                    break;
                case MatchPhase.Lobby:
                    ServerResetToLobby();
                    break;
            }
        }

        private void BuildResults()
        {
            _players.ServerSnapshot(_tallies);
            MatchRules.DecideWinners(_tallies, _winners);
            MatchRules.Rank(_tallies, _winners, _ranked);
            Results.Clear();
            for (int i = 0; i < _ranked.Count; i++)
            {
                var tally = _ranked[i];
                var entry = _participants[tally.ClientId];
                bool winner = _winners.Contains(tally.ClientId);
                Results.Add(new ResultRow
                {
                    Rank = winner ? 1 : i + 1, ClientId = tally.ClientId, Name = entry.Name, Kit = entry.Kit,
                    Kills = tally.Kills, Assists = tally.Assists, Deaths = tally.Deaths,
                    DamageDealt = tally.DamageDealt, Level = _players.ServerLevelOf(tally.ClientId),
                    Winner = winner, Left = tally.Left
                });
            }
        }

        private void ServerResetToLobby()
        {
            _players.ServerResetToLobby();
            SpellWorld.Instance?.ServerClearAll();
            ZoneWorld.Instance?.ServerClearAll();
            BuyucuArena.Pickups.PickupWorld.Instance?.ServerResetAll();
            _dummies.ServerClearDummies();
            _participants.Clear();
            _countdownParticipants.Clear();
            _eliminated.Clear();
            _playersWithStocks.Value = 0;
            _lobby.ClearInMatch();
            _lobby.ClearReady();
            _lobby.Locked = false;
            Results.Clear();
            Scores.Clear();
            PublishEntries();
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped) return;
            int id = connection.ClientId;
            if (_flow.Phase == MatchPhase.Playing && _lobby.TryGet(id, out var member) && member.InMatch &&
                _participants.TryGetValue(id, out var entry))
            {
                _players.ServerForfeit(connection);
                _playersWithStocks.Value = _players.ServerPlayersWithStocks;
                if (!_eliminated.Contains(id)) _eliminated.Add(id);
                PublishScores();
                RpcKillFeed(new KillFeedEntry { Kind = KillFeedKind.Left, ActorName = entry.Name,
                    ActorKit = entry.Kit, TargetName = entry.Name, TargetKit = entry.Kit, Eliminated = true });
            }
            bool removed = _lobby.Leave(id);
            _nameRequested.Remove(id);
            _named.Remove(id);
            _rejected.Remove(id);
            if (removed) PublishEntries();
        }

        private void OnServerDeath(DeathReport report)
        {
            if (_flow.Phase != MatchPhase.Playing || !_participants.TryGetValue(report.VictimClientId, out var victim)) return;
            bool kill = report.KillerClientId >= 0 && _participants.TryGetValue(report.KillerClientId, out _);
            var actor = kill ? _participants[report.KillerClientId] : victim;
            _playersWithStocks.Value = _players.ServerPlayersWithStocks;
            if (report.Eliminated && !_eliminated.Contains(report.VictimClientId))
                _eliminated.Add(report.VictimClientId);
            RpcKillFeed(new KillFeedEntry { Kind = kill ? KillFeedKind.Kill : KillFeedKind.Died,
                ActorName = actor.Name, ActorKit = actor.Kit, TargetName = victim.Name,
                TargetKit = victim.Kit, Eliminated = report.Eliminated, SpellId = kill ? report.SpellId : (byte)0 });
            PublishScores();
            // Evaluate early end on the next tick so all deaths in this tick are tallied.
        }

        [ObserversRpc]
        private void RpcKillFeed(KillFeedEntry entry) => KillFeed?.Invoke(entry);

        private void OnBeforeHostStops()
        {
            if (IsServerStarted) RpcHostLeft();
        }

        [ObserversRpc]
        private void RpcHostLeft()
        {
            var service = ConnectionService.Instance;
            if (!IsServerStarted && service != null) service.SetPendingMessage("Ev sahibi ayrıldı");
        }

        private void PublishEntries()
        {
            LobbyEntries.Clear();
            foreach (var member in _lobby.Members) LobbyEntries.Add(EntryOf(member));
        }

        private void PublishScores()
        {
            _players.ServerSnapshot(_tallies);
            Scores.Clear();
            foreach (var tally in _tallies)
            {
                if (!_participants.TryGetValue(tally.ClientId, out var entry)) continue;
                Scores.Add(new ScoreEntry
                {
                    ClientId = tally.ClientId, Name = entry.Name, Kit = entry.Kit,
                    Level = (byte)Mathf.Clamp(_players.ServerLevelOf(tally.ClientId), 1, 255),
                    Kills = (ushort)Mathf.Clamp(tally.Kills, 0, ushort.MaxValue),
                    Deaths = (ushort)Mathf.Clamp(tally.Deaths, 0, ushort.MaxValue),
                    Stocks = (byte)Mathf.Clamp(tally.Stocks, 0, 255), Left = tally.Left
                });
            }
        }

        private static LobbyEntry EntryOf(LobbyMember member) => new()
        {
            ClientId = member.ClientId, Name = member.Name, Kit = member.Kit,
            Ready = member.Ready, InMatch = member.InMatch
        };

        private void OnPhaseChanged(MatchPhase previous, MatchPhase next, bool asServer)
        {
            _phaseDirty = true;
        }

        private void OnEntriesChanged(SyncListOperation operation, int index, LobbyEntry previous, LobbyEntry next, bool asServer)
        {
            _entriesDirty = true;
        }
    }
}
