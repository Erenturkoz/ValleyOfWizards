using BuyucuArena.Steam;
using FishNet;
using FishNet.Managing;
using UnityEngine;

namespace BuyucuArena.Networking
{
    /// <summary>
    /// Development connection menu. Local mode: host, join by address, leave.
    /// Steam mode: create a friends lobby, invite friends, leave.
    /// Drawn with IMGUI so it needs no scene setup; the real menu comes with the lobby plan.
    /// </summary>
    [RequireComponent(typeof(SteamLobbyService))]
    public sealed class ConnectionMenu : MonoBehaviour
    {
        private const string SteamFallbackMessage = "Steam çalışmıyor, yerel modda";

        [SerializeField] private string address = "localhost";

        private NetworkManager _networkManager;
        private SteamLobbyService _lobby;
        private string _message = string.Empty;

        /// <summary>True between the player pressing "Ayrıl" and the client finishing its shutdown.</summary>
        public bool LeaveRequested { get; private set; }

        public bool IsConnected =>
            _networkManager != null && (_networkManager.IsServerStarted || _networkManager.IsClientStarted);

        private void Awake()
        {
            _networkManager = InstanceFinder.NetworkManager;
            _lobby = GetComponent<SteamLobbyService>();
            if (TransportSelector.FellBackToLocal)
                _message = SteamFallbackMessage;
        }

        private void OnEnable() => _lobby.OnError += ShowMessage;

        private void OnDisable() => _lobby.OnError -= ShowMessage;

        public void StartHost()
        {
            _message = string.Empty;
            if (_networkManager.ServerManager.StartConnection())
                _networkManager.ClientManager.StartConnection();
            else
                _message = "Sunucu başlatılamadı";
        }

        public void StartClient(string targetAddress)
        {
            _message = string.Empty;
            _networkManager.ClientManager.StartConnection(targetAddress);
        }

        public void CreateSteamLobby()
        {
            _message = string.Empty;
            _lobby.CreateFriendsLobby();
        }

        public void Disconnect()
        {
            LeaveRequested = true;
            if (_networkManager.IsClientStarted)
                _networkManager.ClientManager.StopConnection();
            if (_networkManager.IsServerStarted)
                _networkManager.ServerManager.StopConnection(sendDisconnectMessage: true);
            _lobby.Leave();
        }

        /// <summary>Called when the client connection has fully stopped, for any reason.</summary>
        public void HandleConnectionStopped()
        {
            LeaveRequested = false;
            _lobby.Leave();
        }

        public void ShowMessage(string message) => _message = message;

        private void OnGUI()
        {
            if (_networkManager == null)
                return;

            if (IsConnected)
                DrawConnectedMenu();
            else if (_lobby.IsAvailable)
                DrawSteamMenu();
            else
                DrawLocalMenu();
        }

        private void DrawConnectedMenu()
        {
            GUILayout.BeginArea(new Rect(10, 10, 200, 80));
            if (_lobby.InLobby && _networkManager.IsServerStarted && GUILayout.Button("Arkadaş davet et", GUILayout.Height(30)))
                _lobby.OpenInviteOverlay();
            if (GUILayout.Button("Ayrıl", GUILayout.Height(30)))
                Disconnect();
            GUILayout.EndArea();
        }

        private void DrawSteamMenu()
        {
            GUILayout.BeginArea(new Rect(10, 10, 240, 140), GUI.skin.box);
            if (GUILayout.Button("Lobi kur", GUILayout.Height(30)))
                CreateSteamLobby();
            GUILayout.Label("Katılmak için Steam'den gelen daveti kabul et.");
            DrawMessage();
            GUILayout.EndArea();
        }

        private void DrawLocalMenu()
        {
            GUILayout.BeginArea(new Rect(10, 10, 240, 200), GUI.skin.box);
            if (GUILayout.Button("Host", GUILayout.Height(30)))
                StartHost();
            address = GUILayout.TextField(address);
            if (GUILayout.Button("Katıl", GUILayout.Height(30)))
                StartClient(address);
            DrawMessage();
            GUILayout.EndArea();
        }

        private void DrawMessage()
        {
            if (!string.IsNullOrEmpty(_message))
                GUILayout.Label(_message);
        }
    }
}
