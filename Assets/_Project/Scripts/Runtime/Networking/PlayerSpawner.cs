using System.Collections;
using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Player;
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
        [SerializeField] private MatchEvents matchEvents;

        private NetworkManager _networkManager;
        private MatchRoster _roster;
        private int[] _uses;
        private readonly Dictionary<NetworkConnection, PlayerCombat> _players = new();
        private readonly Dictionary<NetworkConnection, Coroutine> _respawns = new();

        private void Awake()
        {
            _networkManager = InstanceFinder.NetworkManager;
            ResetMatch();
        }

        private void OnEnable()
        {
            _networkManager.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
            _networkManager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
        }

        private void OnDisable()
        {
            if (_networkManager != null)
            {
                _networkManager.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
                _networkManager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
                _networkManager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            }
            ResetMatch();
        }

        private void ResetMatch()
        {
            StopAllCoroutines();
            _respawns.Clear();
            _players.Clear();
            _roster = new MatchRoster(combatSettings.Stocks);
            _uses = new int[spawnPoints.Length];
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Stopped && !_networkManager.ServerManager.Started)
                ResetMatch();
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
            _roster.Leave(connection.ClientId);
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (!asServer || !connection.IsActive)
                return;
            _roster.Join(connection.ClientId);
            if (_roster.IsEliminated(connection.ClientId))
            {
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
            var combat = player.GetComponent<PlayerCombat>();
            combat.PrepareServerSpawn(this, _roster.StocksOf(connection.ClientId));
            _players.Add(connection, combat);
            _networkManager.ServerManager.Spawn(player, connection);
        }

        public void ServerHandleDeath(PlayerCombat victim, HitInfo hit)
        {
            if (!_networkManager.ServerManager.Started || victim == null)
                return;
            NetworkConnection connection = victim.Owner;
            if (!_players.TryGetValue(connection, out var current) || current != victim)
                return;

            // Claim this exact life before callbacks or despawn can reenter this method.
            // Other connections retain their own live entries, including simultaneous deaths.
            _players.Remove(connection);
            _roster.RecordKill(hit.AttackerClientId, connection.ClientId);
            bool eliminated = _roster.LoseStock(connection.ClientId);
            int remainingStocks = _roster.StocksOf(connection.ClientId);
            victim.Stocks.Value = remainingStocks;
            float delay = Mathf.Max(0f, combatSettings.RespawnSeconds);
            _networkManager.ServerManager.Despawn(victim.NetworkObject);
            if (!connection.IsActive)
                return;
            // Schedule the next life before notification code can fail.
            if (!eliminated)
                _respawns.Add(connection, StartCoroutine(RespawnAfter(connection, delay)));
            // The despawned player's final SyncVar writes may never reach the owner.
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
