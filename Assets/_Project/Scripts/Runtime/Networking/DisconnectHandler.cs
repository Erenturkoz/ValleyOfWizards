using FishNet;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace BuyucuArena.Networking
{
    /// <summary>
    /// Returns the player to the connection menu with a message when the
    /// client connection drops without the player asking to leave.
    /// </summary>
    [RequireComponent(typeof(ConnectionMenu))]
    public sealed class DisconnectHandler : MonoBehaviour
    {
        private const string ConnectionLostMessage = "Bağlantı koptu";
        private const string ConnectionFailedMessage = "Bağlanılamadı";

        private NetworkManager _networkManager;
        private ConnectionMenu _menu;
        private bool _wasConnected;

        private void Awake()
        {
            _menu = GetComponent<ConnectionMenu>();
            _networkManager = InstanceFinder.NetworkManager;
        }

        private void OnEnable()
        {
            if (_networkManager != null)
                _networkManager.ClientManager.OnClientConnectionState += HandleClientState;
        }

        private void OnDisable()
        {
            if (_networkManager != null)
                _networkManager.ClientManager.OnClientConnectionState -= HandleClientState;
        }

        private void HandleClientState(ClientConnectionStateArgs args)
        {
            switch (args.ConnectionState)
            {
                case LocalConnectionState.Started:
                    _wasConnected = true;
                    break;
                case LocalConnectionState.Stopped:
                    if (!_menu.LeaveRequested)
                        _menu.ShowMessage(_wasConnected ? ConnectionLostMessage : ConnectionFailedMessage);
                    _wasConnected = false;
                    _menu.HandleConnectionStopped();
                    break;
            }
        }
    }
}
