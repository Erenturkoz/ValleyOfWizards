using System;
using BuyucuArena.Networking;
using FishNet.Managing;
using Steamworks;
using UnityEngine;

namespace BuyucuArena.Steam
{
    /// <summary>
    /// Friends-only Steam lobbies: the host creates a lobby and stores its SteamID in it;
    /// friends accept the invite in Steam, join the lobby and connect to that SteamID.
    /// Inactive unless the transport is Steam.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed class SteamLobbyService : MonoBehaviour
    {
        private const string HostAddressKey = "HostAddress";
        private const string ConnectLobbyArgument = "+connect_lobby";

        private NetworkManager _networkManager;
        private CallResult<LobbyCreated_t> _lobbyCreated;
        private Callback<GameLobbyJoinRequested_t> _joinRequested;
        private Callback<LobbyEnter_t> _lobbyEntered;

        public CSteamID CurrentLobby { get; private set; } = CSteamID.Nil;
        public bool InLobby => CurrentLobby != CSteamID.Nil;
        public bool IsAvailable => TransportSelector.Mode == TransportMode.Steam;

        /// <summary>Raised with a player-facing (Turkish) message when a lobby step fails.</summary>
        public event Action<string> OnError;

        private void Awake()
        {
            _networkManager = GetComponent<NetworkManager>();
            if (!IsAvailable)
                return;

            _lobbyCreated = CallResult<LobbyCreated_t>.Create(HandleLobbyCreated);
            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(HandleJoinRequested);
            _lobbyEntered = Callback<LobbyEnter_t>.Create(HandleLobbyEntered);
        }

        private void Start()
        {
            if (IsAvailable)
                JoinLobbyFromCommandLine();
        }

        public void CreateFriendsLobby(int maxPlayers = 8)
        {
            if (!IsAvailable || InLobby)
                return;
            _lobbyCreated.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, maxPlayers));
        }

        public void OpenInviteOverlay()
        {
            if (InLobby)
                SteamFriends.ActivateGameOverlayInviteDialog(CurrentLobby);
        }

        public void Leave()
        {
            if (!InLobby)
                return;
            SteamMatchmaking.LeaveLobby(CurrentLobby);
            CurrentLobby = CSteamID.Nil;
        }

        private void HandleLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                OnError?.Invoke("Lobi kurulamadı");
                return;
            }

            CurrentLobby = new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(CurrentLobby, HostAddressKey, SteamUser.GetSteamID().ToString());

            if (_networkManager.ServerManager.StartConnection())
            {
                _networkManager.ClientManager.StartConnection();
            }
            else
            {
                Leave();
                OnError?.Invoke("Sunucu başlatılamadı");
            }
        }

        private void HandleJoinRequested(GameLobbyJoinRequested_t request)
        {
            if (_networkManager.IsServerStarted || _networkManager.IsClientStarted)
                return;
            SteamMatchmaking.JoinLobby(request.m_steamIDLobby);
        }

        private void HandleLobbyEntered(LobbyEnter_t entered)
        {
            var lobby = new CSteamID(entered.m_ulSteamIDLobby);

            // The host also receives this for its own lobby. Check ownership rather than server state:
            // Steam does not guarantee LobbyCreated_t (which starts the server) arrives first.
            if (SteamMatchmaking.GetLobbyOwner(lobby) == SteamUser.GetSteamID())
                return;
            if (entered.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                OnError?.Invoke(entered.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseFull
                    ? "Lobi dolu"
                    : "Lobiye katılınamadı");
                return;
            }

            CurrentLobby = lobby;
            string hostAddress = SteamMatchmaking.GetLobbyData(lobby, HostAddressKey);
            if (string.IsNullOrEmpty(hostAddress))
            {
                Leave();
                OnError?.Invoke("Lobi artık yok");
                return;
            }

            _networkManager.ClientManager.StartConnection(hostAddress);
        }

        /// <summary>Steam launches the game with "+connect_lobby id" when an invite is accepted while it is closed.</summary>
        private static void JoinLobbyFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == ConnectLobbyArgument && ulong.TryParse(args[i + 1], out ulong lobbyId))
                {
                    SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
                    return;
                }
            }
        }
    }
}
