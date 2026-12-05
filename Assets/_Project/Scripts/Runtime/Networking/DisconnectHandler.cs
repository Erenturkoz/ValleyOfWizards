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
    [RequireComponent(typeof(ConnectionService))]
    public sealed class DisconnectHandler : MonoBehaviour
    {
        private const string ConnectionLostMessage = "Bağlantı koptu";
        private const string ConnectionFailedMessage = "Bağlanılamadı";

        private NetworkManager _networkManager;
        private ConnectionService _service;
        private bool _wasConnected;

        private void Awake()
        {
            _service = GetComponent<ConnectionService>();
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
                    _service.SetPendingMessage(string.Empty);
                    break;
                case LocalConnectionState.Stopped:
                    if (!_service.LeaveRequested && string.IsNullOrEmpty(_service.PendingMessage))
                        _service.ShowMessage(_wasConnected ? ConnectionLostMessage : ConnectionFailedMessage);
                    _wasConnected = false;
                    _service.HandleConnectionStopped();
                    break;
            }
        }
    }
}
