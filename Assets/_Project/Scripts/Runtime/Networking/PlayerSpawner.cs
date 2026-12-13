using System;
using System.Collections;
using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.Combat;
using BuyucuArena.Common;
using BuyucuArena.Elements;
using BuyucuArena.Player;
using BuyucuArena.Progression;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace BuyucuArena.Networking
{
    public readonly struct DeathReport
    {
        public readonly int KillerClientId;
        public readonly int VictimClientId;
        public readonly bool Eliminated;
        public readonly byte SpellId;
        public DeathReport(int killerClientId, int victimClientId, bool eliminated, byte spellId = 0)
        {
            SpellId = spellId;
            KillerClientId = killerClientId;
            VictimClientId = victimClientId;
            Eliminated = eliminated;
        }
    }

    /// <summary>Server-owned roster and player lifetimes, including delayed respawns.</summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private CombatSettings combatSettings;
        [SerializeField] private ProgressionSettings progressionSettings;
        [SerializeField] private MatchEvents matchEvents;
        [SerializeField] private ReactionEvents reactionEvents;

        private NetworkManager _networkManager;
        private MatchRoster _roster;
        private ProgressionRules _progressionRules;
        private ProgressionLedger _progression;
        private AssistTracker _assists = new(0);
        private readonly List<int> _assistSnapshot = new(32);
        private int[] _uses;
        private readonly Dictionary<NetworkConnection, PlayerCombat> _players = new();
        private readonly Dictionary<NetworkConnection, PlayerCombat> _deadPlayers = new();
        private readonly Dictionary<NetworkConnection, Coroutine> _respawns = new();
        private readonly Dictionary<NetworkConnection, byte> _kits = new();

        private void Awake()
        {
            _networkManager = InstanceFinder.NetworkManager;
            ResetMatch();
        }

        private void OnEnable()
        {
            if (_networkManager == null) return;
            _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _networkManager.TimeManager.OnTick += OnServerTick;
        }

        private void OnDisable()
        {
            if (_networkManager != null)
            {
                _networkManager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
                _networkManager.TimeManager.OnTick -= OnServerTick;
            }
            ResetMatch();
        }

        private void ResetMatch()
        {
            StopAllCoroutines();
            _respawns.Clear();
            _players.Clear();
            _deadPlayers.Clear();
            _kits.Clear();
            _roster = new MatchRoster(combatSettings.Stocks);
            if (_progression != null) _progression.Changed -= OnProgressionChanged;
            _progressionRules = progressionSettings.BuildRules();
            _progression = new ProgressionLedger(_progressionRules);
            _progression.Changed += OnProgressionChanged;
            _assists = new AssistTracker(0);
            if (_networkManager != null && _networkManager.ServerManager.Started)
                InitializeAssists();
            _assistSnapshot.Clear();
            _uses = new int[spawnPoints.Length];
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
                InitializeAssists();
            if (args.ConnectionState == LocalConnectionState.Stopped && !_networkManager.ServerManager.Started)
                ResetMatch();
        }

        private void InitializeAssists()
        {
            _assists = new AssistTracker((uint)TickMath.SecondsToTicks(10f,
                (float)_networkManager.TimeManager.TickDelta));
        }

        private bool ServerRunning => _networkManager != null && _networkManager.ServerManager.Started;

        private void OnServerTick()
        {
            if (ServerMatchLive) _progression.AddPassive((float)_networkManager.TimeManager.TickDelta);
        }

        private void OnProgressionChanged()
        {
            // Concrete dictionary enumerators and cached component references: no per-tick allocations.
            foreach (var pair in _players)
                if (pair.Value != null) pair.Value.RefreshProgression();
            foreach (var pair in _deadPlayers)
                if (pair.Value != null) pair.Value.RefreshProgression();
        }

        public void ServerResetProgression() => _progression.Reset();

        public TreeBonuses ServerTreeBonusesOf(int clientId)
        {
            if (!ServerRunning || clientId < 0) return TreeBonuses.None;
            foreach (var pair in _players)
                if (pair.Key.ClientId == clientId && pair.Value != null)
                    return pair.Value.GetComponent<PlayerProgression>().Bonuses;
            foreach (var pair in _deadPlayers)
                if (pair.Key.ClientId == clientId && pair.Value != null)
                    return pair.Value.GetComponent<PlayerProgression>().Bonuses;
            return TreeBonuses.None;
        }

        public float ServerDamageMultiplierOf(int clientId) =>
            !ServerRunning || clientId < 0 ? 1f
            : _progression.Contains(clientId)
                ? _progressionRules.StatsFor(_progression.PowerLevelOf(clientId)).DamageMultiplier
                // A departed player's lingering projectile or zone keeps the weakest multiplier.
                : _progressionRules.StatsFor(1).DamageMultiplier;

        public void ServerAwardDamageXp(int attacker, int damageDealt)
        {
            if (ServerMatchLive && attacker >= 0 && damageDealt > 0)
                _progression.AddXp(attacker, damageDealt * _progressionRules.Xp.PerDamage);
        }

        public void ServerAwardCrateXp(int clientId)
        {
            if (ServerMatchLive && clientId >= 0)
                _progression.AddFlatXp(clientId, BuyucuArena.Pickups.PickupRules.CrateXp);
        }

        // Only current, connected lives are eligible: no dummies, dead endpoints or spectators.
        public int ServerCopyLivingPlayers(PlayerCombat[] into)
        {
            int count = 0;
            if (!ServerMatchLive) return count;
            foreach (var pair in _players)
                if (pair.Key.IsActive && pair.Value != null && pair.Value.IsServerStarted &&
                    pair.Value.Health.Value > 0 && count < into.Length)
                    into[count++] = pair.Value;
            return count;
        }

        public void ServerAwardReactionXp(int attacker)
        {
            if (ServerMatchLive && attacker >= 0)
                _progression.AddXp(attacker, _progressionRules.Xp.Reaction);
        }

        // Dummy kills pass the attacker's current real level to suppress bounty.
        public int ServerLevelOf(int clientId) =>
            ServerRunning && clientId >= 0 && _progression.Contains(clientId)
                ? _progression.LevelOf(clientId) : 1;

        public void ServerAwardKillXp(int attacker, int victimLevel)
        {
            if (ServerMatchLive && attacker >= 0 && _progression.Contains(attacker))
                _progression.AddXp(attacker, _progressionRules.KillXp(_progression.LevelOf(attacker), victimLevel));
        }

        public bool ServerMatchLive => ServerRunning && MatchDirector.Instance != null &&
            MatchDirector.Instance.Phase.Value == MatchPhase.Playing;
        public int ServerPlayersWithStocks => _roster.PlayersWithStocks;
        public int ServerParticipantCount => _roster.ParticipantCount;
        public event Action<DeathReport> ServerDeath;

        public void ServerStartMatch(IReadOnlyList<LobbyMember> members, MatchConfig config)
        {
            if (!ServerMatchLive) return;
            ServerResetToLobby();
            _roster = new MatchRoster(config.Stocks);
            foreach (var member in members)
            {
                if (!_networkManager.ServerManager.Clients.TryGetValue(member.ClientId, out var connection) ||
                    !connection.IsActive) continue;
                _roster.Join(member.ClientId);
                _progression.Join(member.ClientId);
                _kits[connection] = member.Kit;
                SpawnPlayer(connection);
            }
        }

        public void ServerResetToLobby()
        {
            if (!ServerRunning) return;
            ServerCancelRespawns();
            var players = new List<PlayerCombat>(_players.Values);
            players.AddRange(_deadPlayers.Values);
            _deadPlayers.Clear();
            _players.Clear();
            foreach (var player in players)
                if (player != null && player.IsSpawned)
                    _networkManager.ServerManager.Despawn(player.NetworkObject);
            ResetMatch();
        }

        public void ServerCancelRespawns()
        {
            StopAllCoroutines();
            _respawns.Clear();
        }

        public void ServerForfeit(NetworkConnection connection)
        {
            if (!ServerRunning) return;
            if (_respawns.TryGetValue(connection, out var pending))
            {
                StopCoroutine(pending);
                _respawns.Remove(connection);
            }
            if (_players.TryGetValue(connection, out var player))
            {
                _players.Remove(connection);
                if (player != null && player.IsSpawned)
                    _networkManager.ServerManager.Despawn(player.NetworkObject);
            }
            if (_deadPlayers.TryGetValue(connection, out var dead))
            {
                _deadPlayers.Remove(connection);
                if (dead != null && dead.IsSpawned) _networkManager.ServerManager.Despawn(dead.NetworkObject);
            }
            _kits.Remove(connection);
            _assists.ClearVictim(connection.ClientId);
            _roster.Forfeit(connection.ClientId);
            // Retain final level for results; eliminated entries receive no more XP.
            _progression.SetEliminated(connection.ClientId);
        }

        public void ServerSnapshot(List<PlayerTally> into) => _roster.Snapshot(into);

        public void ServerRecordDamageDealt(int attackerClientId, int amount)
        {
            if (ServerMatchLive) _roster.RecordDamage(attackerClientId, amount);
        }

        private void SpawnPlayer(NetworkConnection connection)
        {
            if (!ServerMatchLive || !connection.IsActive ||
                _players.ContainsKey(connection) || _respawns.ContainsKey(connection) ||
                _roster.StocksOf(connection.ClientId) <= 0)
                return;

            Transform point = NextSpawnPoint();
            NetworkObject player = Instantiate(playerPrefab, point.position, point.rotation);
            // The persistent manager and temporary FishNet load scenes are not gameplay scenes.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(player.gameObject, gameObject.scene);
            var combat = player.GetComponent<PlayerCombat>();
            var progression = player.GetComponent<PlayerProgression>();
            var caster = player.GetComponent<PlayerCaster>();
            caster.ServerSetInitialKit(_kits.TryGetValue(connection, out byte kit) ? kit : (byte)0);
            progression.PrepareServerSpawn(_progression, _progressionRules, connection.ClientId);
            combat.PrepareServerSpawn(this, _roster.StocksOf(connection.ClientId), progression.MaxHealth);
            _players.Add(connection, combat);
            _networkManager.ServerManager.Spawn(player, connection);
        }

        public void ServerRecordDamage(int victim, int attacker)
        {
            if (_networkManager == null || !_networkManager.ServerManager.Started ||
                attacker < 0 || attacker == victim) return;
            _assists.RecordDamage(victim, attacker, _networkManager.TimeManager.LocalTick);
        }

        public void ServerRecordConsumedStatus(int victim, int applier)
        {
            if (_networkManager == null || !_networkManager.ServerManager.Started) return;
            _assists.RecordConsumedStatus(victim, applier, _networkManager.TimeManager.LocalTick);
        }

        public void ServerNotifyReaction(byte reactionId, Vector3 point, int triggerer, int target)
        {
            if (_networkManager == null || !_networkManager.ServerManager.Started ||
                reactionEvents == null || !reactionEvents.IsServerStarted) return;
            reactionEvents.RpcReaction(reactionId, point, triggerer, target);
        }

        public void ServerHandleDeath(PlayerCombat victim, HitInfo hit)
        {
            if (!ServerMatchLive || victim == null)
                return;
            NetworkConnection connection = victim.Owner;
            if (connection == null || !_players.TryGetValue(connection, out var current) || current != victim)
                return;

            // Claim this exact life before callbacks or despawn can reenter this method.
            // Other connections retain their own live entries, including simultaneous deaths.
            _players.Remove(connection);
            _deadPlayers[connection] = victim; // Retain the owned tree RPC endpoint while dead.
            // AssistsFor owns a shared scratch list: copy before recording or invoking callbacks.
            var assists = _assists.AssistsFor(connection.ClientId, hit.AttackerClientId,
                _networkManager.TimeManager.LocalTick);
            _assistSnapshot.Clear();
            for (int i = 0; i < assists.Count; i++) _assistSnapshot.Add(assists[i]);
            for (int i = 0; i < _assistSnapshot.Count; i++)
            {
                _roster.RecordAssist(_assistSnapshot[i], connection.ClientId);
                _progression.AddXp(_assistSnapshot[i], _progressionRules.Xp.Assist);
            }
            _assists.ClearVictim(connection.ClientId);
            _roster.RecordKill(hit.AttackerClientId, connection.ClientId);
            if (hit.AttackerClientId != connection.ClientId)
                ServerAwardKillXp(hit.AttackerClientId, _progression.LevelOf(connection.ClientId));
            bool eliminated = _roster.LoseStock(connection.ClientId);
            if (eliminated)
            {
                _progression.SetEliminated(connection.ClientId);
                _kits.Remove(connection);
            }
            // The selected lobby kit is retained across every life of this match.
            int remainingStocks = _roster.StocksOf(connection.ClientId);
            victim.Stocks.Value = remainingStocks;
            float delay = Mathf.Max(0f, combatSettings.RespawnSeconds);
            // Schedule the next life before notification code can fail.
            if (!eliminated && connection.IsActive)
                _respawns.Add(connection, StartCoroutine(RespawnAfter(connection, delay)));
            // Send the death countdown immediately, independent of SyncVar send timing.
            if (connection.IsActive && matchEvents != null && matchEvents.IsServerStarted)
                matchEvents.RpcLocalDied(connection, eliminated ? 0f : delay, eliminated, remainingStocks);
            ServerDeath?.Invoke(new DeathReport(
                hit.AttackerClientId < 0 || hit.AttackerClientId == connection.ClientId ? -1 : hit.AttackerClientId,
                connection.ClientId, eliminated, hit.IsPeriodic ? (byte)0 : hit.SpellId));
        }

        private IEnumerator RespawnAfter(NetworkConnection connection, float delay)
        {
            // Always yield, even with a zero delay, before removing the pending entry.
            yield return new WaitForSecondsRealtime(delay);
            _respawns.Remove(connection);
            if (_deadPlayers.TryGetValue(connection, out var dead))
            {
                _deadPlayers.Remove(connection);
                if (dead != null && dead.IsSpawned) _networkManager.ServerManager.Despawn(dead.NetworkObject);
            }
            SpawnPlayer(connection);
        }

        private Transform NextSpawnPoint()
        {
            int best = 0;
            for (int i = 1; i < _uses.Length; i++)
            {
                if (_uses[i] < _uses[best])
                    best = i;
            }
            _uses[best]++;
            return spawnPoints[best];
        }
    }
}
