using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Networking
{
    /// <summary>
    /// Server side: spawns a player for every client once it has loaded the scene,
    /// at the spawn point used least so far. FishNet despawns it when the client leaves.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private Transform[] spawnPoints;

        private NetworkManager _networkManager;
        private int[] _uses;

        private void Awake()
        {
            _networkManager = InstanceFinder.NetworkManager;
            _uses = new int[spawnPoints.Length];
        }

        private void OnEnable() => _networkManager.SceneManager.OnClientLoadedStartScenes += SpawnPlayer;

        private void OnDisable()
        {
            if (_networkManager != null)
                _networkManager.SceneManager.OnClientLoadedStartScenes -= SpawnPlayer;
        }

        private void SpawnPlayer(NetworkConnection connection, bool asServer)
        {
            if (!asServer)
                return;

            Transform point = NextSpawnPoint();
            NetworkObject player = Instantiate(playerPrefab, point.position, point.rotation);
            _networkManager.ServerManager.Spawn(player, connection);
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
