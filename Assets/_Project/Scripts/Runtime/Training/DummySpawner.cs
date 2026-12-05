using System.Collections.Generic;
using BuyucuArena.Networking;
using FishNet;
using FishNet.Managing;
using FishNet.Object;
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

        private void OnDisable() => ServerClearDummies();

        public void ServerSpawnDummies()
        {
            if (_manager == null || !_manager.ServerManager.Started || _spawned.Count != 0 || dummyPrefab == null || anchors == null) return;
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] == null) continue;
                var dummy = Instantiate(dummyPrefab, anchors[i].position, anchors[i].rotation);
                // Keep runtime objects in the gameplay scene.
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(dummy.gameObject, gameObject.scene);
                dummy.GetComponent<TrainingDummy>().PrepareServerSpawn(this, _players, anchors[i], i >= 4);
                _manager.ServerManager.Spawn(dummy); // No owner connection, ClientId = -1.
                _spawned.Add(dummy);
            }
        }

        public void ServerClearDummies()
        {
            foreach (var dummy in _spawned)
            {
                if (dummy == null) continue;
                if (_manager != null && _manager.ServerManager.Started && dummy.IsSpawned)
                    _manager.ServerManager.Despawn(dummy);
                else if (!dummy.IsSpawned)
                    Destroy(dummy.gameObject);
                // FishNet owns teardown of still-spawned objects during server shutdown.
            }
            _spawned.Clear();
        }
    }
}
