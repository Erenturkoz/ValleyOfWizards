using FishNet;
using FishNet.Managing;
using UnityEngine;

namespace BuyucuArena.Networking
{
    /// <summary>
    /// Development connection menu: host, join by address, leave.
    /// Drawn with IMGUI so it needs no scene setup; the real menu comes with the lobby plan.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private string address = "localhost";

        private NetworkManager _networkManager;
        private string _message = string.Empty;

        /// <summary>True between the player pressing "Ayrıl" and the client finishing its shutdown.</summary>
        public bool LeaveRequested { get; private set; }

        public bool IsConnected =>
            _networkManager != null && (_networkManager.IsServerStarted || _networkManager.IsClientStarted);

        private void Awake() => _networkManager = InstanceFinder.NetworkManager;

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

        public void Disconnect()
        {
            LeaveRequested = true;
            if (_networkManager.IsClientStarted)
                _networkManager.ClientManager.StopConnection();
            if (_networkManager.IsServerStarted)
                _networkManager.ServerManager.StopConnection(sendDisconnectMessage: true);
        }

        public void ShowMessage(string message) => _message = message;

        public void ClearLeaveRequest() => LeaveRequested = false;

        private void OnGUI()
        {
            if (_networkManager == null)
                return;

            if (IsConnected)
            {
                if (GUI.Button(new Rect(10, 10, 100, 30), "Ayrıl"))
                    Disconnect();
                return;
            }

            GUILayout.BeginArea(new Rect(10, 10, 240, 200), GUI.skin.box);
            if (GUILayout.Button("Host", GUILayout.Height(30)))
                StartHost();
            address = GUILayout.TextField(address);
            if (GUILayout.Button("Katıl", GUILayout.Height(30)))
                StartClient(address);
            if (!string.IsNullOrEmpty(_message))
                GUILayout.Label(_message);
            GUILayout.EndArea();
        }
    }
}
