using System.Collections;
using System.Collections.Generic;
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
            _networkManager.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
            _networkManager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _networkManager.TimeManager.OnTick += OnServerTick;
        }

        private void OnDisable()
        {
            if (_networkManager != null)
            {
                _networkManager.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
                _networkManager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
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
            if (ServerRunning) _progression.AddPassive((float)_networkManager.TimeManager.TickDelta);
        }

        private void OnProgressionChanged()
        {
            // Concrete dictionary enumerators and cached component references: no per-tick allocations.
            foreach (var pair in _players)
                if (pair.Value != null) pair.Value.RefreshProgression();
        }

        public float ServerDamageMultiplierOf(int clientId) =>
            !ServerRunning || clientId < 0 ? 1f
            : _progression.Contains(clientId)
                ? _progressionRules.StatsFor(_progression.PowerLevelOf(clientId)).DamageMultiplier
                // A departed player's lingering projectile or zone keeps the weakest multiplier.
                : _progressionRules.StatsFor(1).DamageMultiplier;

        public void ServerAwardDamageXp(int attacker, int damageDealt)
        {
            if (ServerRunning && attacker >= 0 && damageDealt > 0)
                _progression.AddXp(attacker, damageDealt * _progressionRules.Xp.PerDamage);
        }

        public void ServerAwardReactionXp(int attacker)
        {
            if (ServerRunning && attacker >= 0)
                _progression.AddXp(attacker, _progressionRules.Xp.Reaction);
        }

        // Dummy kills pass the attacker's current real level to suppress bounty.
        public int ServerLevelOf(int clientId) =>
            ServerRunning && clientId >= 0 && _progression.Contains(clientId)
                ? _progression.LevelOf(clientId) : 1;

        public void ServerAwardKillXp(int attacker, int victimLevel)
        {
            if (ServerRunning && attacker >= 0 && _progression.Contains(attacker))
                _progression.AddXp(attacker, _progressionRules.KillXp(_progression.LevelOf(attacker), victimLevel));
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped)
                return;
            if (_respawns.TryGetValue(connection, out var pending))
            {
                StopCoroutine(pending);
                _respawns.Remove(connection);
            }
            _players.Remove(connection);
            _kits.Remove(connection);
            _assists.ClearVictim(connection.ClientId);
            _roster.Leave(connection.ClientId);
            _progression.Leave(connection.ClientId);
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (!asServer || !connection.IsActive)
                return;
            _roster.Join(connection.ClientId);
            _progression.Join(connection.ClientId);
            if (_roster.IsEliminated(connection.ClientId))
            {
                _progression.SetEliminated(connection.ClientId);
                _kits.Remove(connection);
                matchEvents.RpcLocalDied(connection, 0f, true, 0);
                return;
            }
            SpawnPlayer(connection);
        }

        private void SpawnPlayer(NetworkConnection connection)
        {
            if (!_networkManager.ServerManager.Started || !connection.IsActive ||
                _players.ContainsKey(connection) || _respawns.ContainsKey(connection) ||
                _roster.StocksOf(connection.ClientId) <= 0)
                return;

            Transform point = NextSpawnPoint();
            NetworkObject player = Instantiate(playerPrefab, point.position, point.rotation);
            // The persistent manager and temporary FishNet load scenes are not gameplay scenes.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(player.gameObject, gameObject.scene);
            var combat = player.GetComponent<PlayerCombat>();
            var progression = player.GetComponent<PlayerProgression>();
            progression.PrepareServerSpawn(_progression, _progressionRules, connection.ClientId);
            combat.PrepareServerSpawn(this, _roster.StocksOf(connection.ClientId), progression.Stats.MaxHealth);
            _players.Add(connection, combat);
            var caster = player.GetComponent<PlayerCaster>();
            caster.ServerSetInitialKit(_kits.TryGetValue(connection, out byte kit) ? kit : (byte)0);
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
            if (_networkManager == null || !_networkManager.ServerManager.Started || victim == null)
                return;
            NetworkConnection connection = victim.Owner;
            if (connection == null || !_players.TryGetValue(connection, out var current) || current != victim)
                return;

            // Claim this exact life before callbacks or despawn can reenter this method.
            // Other connections retain their own live entries, including simultaneous deaths.
            _players.Remove(connection);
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
            else
                _kits[connection] = victim.GetComponent<PlayerCaster>().Kit.Value;
            int remainingStocks = _roster.StocksOf(connection.ClientId);
            victim.Stocks.Value = remainingStocks;
            float delay = Mathf.Max(0f, combatSettings.RespawnSeconds);
            _networkManager.ServerManager.Despawn(victim.NetworkObject);
            if (!connection.IsActive)
            {
                _kits.Remove(connection);
                return;
            }
            // Schedule the next life before notification code can fail.
            if (!eliminated)
                _respawns.Add(connection, StartCoroutine(RespawnAfter(connection, delay)));
            // The despawned player's final SyncVar writes may never reach the owner.
            if (matchEvents != null && matchEvents.IsServerStarted)
                matchEvents.RpcLocalDied(connection, eliminated ? 0f : delay, eliminated, remainingStocks);
        }

        private IEnumerator RespawnAfter(NetworkConnection connection, float delay)
        {
            // Always yield, even with a zero delay, before removing the pending entry.
            yield return new WaitForSecondsRealtime(delay);
            _respawns.Remove(connection);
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
