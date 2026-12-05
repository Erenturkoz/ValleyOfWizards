using System.Collections.Generic;
using BuyucuArena.Networking;
using FishNet;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace BuyucuArena.Training
{
    /// <summary>Only Arena_Dev installs this component; dummies never join the player roster.</summary>
    public sealed class DummySpawner : MonoBehaviour
    {
        [SerializeField] private NetworkObject dummyPrefab;
        [SerializeField] private Transform[] anchors;
        [SerializeField] private bool grantsXp = true;
        public bool GrantsXp => grantsXp;
        private NetworkManager _manager;
        private PlayerSpawner _players;
        private readonly List<NetworkObject> _spawned = new(6);

        private void Awake()
        {
            _manager = InstanceFinder.NetworkManager;
            _players = GetComponent<PlayerSpawner>();
        }

        private void OnEnable()
        {
            if (_manager == null) return;
            _manager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            if (_manager.ServerManager.Started) SpawnDummies();
        }

        private void OnDisable()
        {
            if (_manager == null) return;
            _manager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            ClearDummies();
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started) SpawnDummies();
            if (args.ConnectionState == LocalConnectionState.Stopped && !_manager.ServerManager.Started)
                ClearDummies();
        }

        private void SpawnDummies()
        {
            if (_spawned.Count != 0 || dummyPrefab == null || anchors == null) return;
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] == null) continue;
                var dummy = Instantiate(dummyPrefab, anchors[i].position, anchors[i].rotation);
                // OnEnable may run before FishNet makes the newly loaded arena active.
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(dummy.gameObject, gameObject.scene);
                dummy.GetComponent<TrainingDummy>().PrepareServerSpawn(this, _players, anchors[i], i >= 4);
                _manager.ServerManager.Spawn(dummy); // No owner connection, ClientId = -1.
                _spawned.Add(dummy);
            }
        }

        private void ClearDummies()
        {
            foreach (var dummy in _spawned)
            {
                if (dummy == null) continue;
                if (_manager.ServerManager.Started && dummy.IsSpawned)
                    _manager.ServerManager.Despawn(dummy);
                else if (!dummy.IsSpawned)
                    Destroy(dummy.gameObject);
                // FishNet owns teardown of still-spawned objects during server shutdown.
            }
            _spawned.Clear();
        }
    }
}
