using FishNet.Managing;
using UnityEngine;

namespace BuyucuArena.Networking
{
    /// <summary>Activates the scene's inactive bootstrap only on the first menu visit.</summary>
    public sealed class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField] private GameObject bootstrap;
        [SerializeField] private NetworkManager networkManager;

        private void Awake()
        {
            if (NetworkManager.Instances.Count > 0)
            {
                // Neither object has run Awake: in particular, the unused SteamBootstrap
                // must never initialize or shut down the surviving Steam session.
                Destroy(bootstrap);
                Destroy(networkManager.gameObject);
            }
            else
            {
                bootstrap.SetActive(true); // TransportSelector activates NetworkManager.
                bootstrap.transform.SetParent(networkManager.transform, false);
            }
            Destroy(gameObject);
        }
    }
}
