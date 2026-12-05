using System;
using System.Collections;
using BuyucuArena.Steam;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace BuyucuArena.Networking
{
    [RequireComponent(typeof(NetworkManager), typeof(SteamLobbyService))]
    public sealed class ConnectionService : MonoBehaviour
    {
        public static ConnectionService Instance { get; private set; }
        public static event Action BeforeHostStops;
        public bool LeaveRequested { get; private set; }
        public string PendingMessage { get; private set; } = string.Empty;
        public bool IsSteam => TransportSelector.Mode == TransportMode.Steam;
        public bool IsConnected => _manager != null && (_manager.IsServerStarted || _manager.IsClientStarted);
        public bool IsHost => _manager != null && _manager.IsServerStarted;

        private NetworkManager _manager;
        private SteamLobbyService _lobby;
        private bool _stoppingHost;
        private bool _quitAfterLeave;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            BeforeHostStops = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }
            Instance = this;
            _manager = GetComponent<NetworkManager>();
            _lobby = GetComponent<SteamLobbyService>();
            if (TransportSelector.FellBackToLocal)
                ShowMessage("Steam çalışmıyor, yerel modda");
        }

        private void OnEnable()
        {
            if (_lobby != null) _lobby.OnError += ShowMessage;
            Application.wantsToQuit += OnWantsToQuit;
        }

        private void OnDisable()
        {
            if (_lobby != null) _lobby.OnError -= ShowMessage;
            Application.wantsToQuit -= OnWantsToQuit;
        }

        private bool OnWantsToQuit()
        {
            if (_quitAfterLeave) return true;
            if (Application.isEditor || !IsHost || LeaveRequested) return true;
            _quitAfterLeave = true;
            Leave();
            StartCoroutine(QuitWhenStopped());
            return false;
        }

        private IEnumerator QuitWhenStopped()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (_manager != null && _manager.IsServerStarted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Application.Quit();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void HostLocal()
        {
            if (IsConnected || LeaveRequested) return;
            SetPendingMessage(string.Empty);
            if (_manager.ServerManager.StartConnection())
                _manager.ClientManager.StartConnection();
            else
                ShowMessage("Sunucu başlatılamadı");
        }

        public void JoinLocal(string address)
        {
            if (IsConnected || LeaveRequested) return;
            SetPendingMessage(string.Empty);
            if (!_manager.ClientManager.StartConnection(address))
                ShowMessage("Bağlanılamadı");
        }

        public void CreateSteamLobby()
        {
            if (IsConnected || LeaveRequested) return;
            SetPendingMessage(string.Empty);
            _lobby.CreateFriendsLobby();
        }

        public void OpenInviteOverlay() => _lobby.OpenInviteOverlay();

        public void Leave()
        {
            if (LeaveRequested) return;
            LeaveRequested = true;
            if (IsHost)
                StartCoroutine(StopHost());
            else
            {
                _manager.ClientManager.StopConnection();
                FinishLeaveIfClientStopped();
            }
        }

        private IEnumerator StopHost()
        {
            _stoppingHost = true;
            var subscribers = BeforeHostStops;
            if (subscribers != null)
                foreach (Action subscriber in subscribers.GetInvocationList())
                    try { subscriber(); }
                    catch (Exception exception) { Debug.LogException(exception); }
            yield return new WaitForSecondsRealtime(0.25f);
            _manager.ClientManager.StopConnection();
            _manager.ServerManager.StopConnection(sendDisconnectMessage: true);
            _stoppingHost = false;
            FinishLeaveIfClientStopped();
        }

        private void FinishLeaveIfClientStopped()
        {
            _lobby.Leave();
            // StopConnection can finish asynchronously. Keep suppressing disconnect errors
            // until the client Stopped callback, or clean up now if it already completed.
            if (_manager.TransportManager.Transport.GetConnectionState(false) == LocalConnectionState.Stopped)
                HandleConnectionStopped();
        }

        public void HandleConnectionStopped()
        {
            if (!_stoppingHost) LeaveRequested = false;
            _lobby.Leave();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ShowMessage(string message) => SetPendingMessage(message);
        public void SetPendingMessage(string message) => PendingMessage = message ?? string.Empty;

        public string ConsumePendingMessage()
        {
            string message = PendingMessage;
            PendingMessage = string.Empty;
            return message;
        }
    }
}
