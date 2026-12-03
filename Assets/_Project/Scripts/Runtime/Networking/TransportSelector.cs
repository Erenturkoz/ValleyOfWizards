using BuyucuArena.Steam;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Transporting;
using FishNet.Transporting.Tugboat;
using UnityEngine;

namespace BuyucuArena.Networking
{
    public enum TransportMode
    {
        Local,
        Steam,
    }

    /// <summary>
    /// Picks the transport before the NetworkManager starts (FishNet initializes its transport once,
    /// so the NetworkManager object is kept inactive in the scene until this runs).
    /// Builds use Steam when it is running; the editor uses local UDP so Multiplayer Play Mode works.
    /// </summary>
    public sealed class TransportSelector : MonoBehaviour
    {
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private Tugboat localTransport;
        [SerializeField] private FishySteamworks.FishySteamworks steamTransport;
        [SerializeField] private SteamBootstrap steamBootstrap;
        [Tooltip("Use Steam inside the editor too. Every Multiplayer Play Mode player shares one Steam account, so leave this off for local testing.")]
        [SerializeField] private bool useSteamInEditor;

        public static TransportMode Mode { get; private set; }

        /// <summary>True when Steam was wanted but is not running, so local mode was used instead.</summary>
        public static bool FellBackToLocal { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Mode = TransportMode.Local;
            FellBackToLocal = false;
        }

        private void Awake()
        {
            bool wantSteam = !Application.isEditor || useSteamInEditor;
            bool steamReady = wantSteam && steamBootstrap.TryInitialize();

            Mode = steamReady ? TransportMode.Steam : TransportMode.Local;
            FellBackToLocal = wantSteam && !steamReady;

            Transport chosen = steamReady ? steamTransport : localTransport;
            Transport unused = steamReady ? (Transport)localTransport : steamTransport;
            // Disable first so the unused transport never runs Update before it is destroyed.
            unused.enabled = false;
            Destroy(unused);

            networkManager.GetComponent<TransportManager>().Transport = chosen;
            networkManager.gameObject.SetActive(true);
        }
    }
}
