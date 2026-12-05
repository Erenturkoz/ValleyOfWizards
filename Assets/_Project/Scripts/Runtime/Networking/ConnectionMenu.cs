using UnityEngine;

namespace BuyucuArena.Networking
{
    /// <summary>
    /// Development connection menu. Local mode: host, join by address, leave.
    /// Steam mode: create a friends lobby, invite friends, leave.
    /// Drawn with IMGUI so it needs no scene setup; the real menu comes with the lobby plan.
    /// </summary>
    [RequireComponent(typeof(ConnectionService))]
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private string address = "localhost";
        private ConnectionService _service;

        private void Awake() => _service = GetComponent<ConnectionService>();

        private void OnGUI()
        {
            if (_service == null)
                return;

            if (_service.IsConnected)
                DrawConnectedMenu();
            else if (_service.IsSteam)
                DrawSteamMenu();
            else
                DrawLocalMenu();
        }

        private void DrawConnectedMenu()
        {
            GUILayout.BeginArea(new Rect(10, 10, 200, 80));
            if (_service.IsSteam && _service.IsHost && GUILayout.Button("Arkadaş davet et", GUILayout.Height(30)))
                _service.OpenInviteOverlay();
            if (GUILayout.Button("Ayrıl", GUILayout.Height(30)))
                _service.Leave();
            GUILayout.EndArea();
        }

        private void DrawSteamMenu()
        {
            GUILayout.BeginArea(new Rect(10, 10, 240, 140), GUI.skin.box);
            if (GUILayout.Button("Lobi kur", GUILayout.Height(30)))
                _service.CreateSteamLobby();
            GUILayout.Label("Katılmak için Steam'den gelen daveti kabul et.");
            DrawMessage();
            GUILayout.EndArea();
        }

        private void DrawLocalMenu()
        {
            GUILayout.BeginArea(new Rect(10, 10, 240, 200), GUI.skin.box);
            if (GUILayout.Button("Host", GUILayout.Height(30)))
                _service.HostLocal();
            address = GUILayout.TextField(address);
            if (GUILayout.Button("Katıl", GUILayout.Height(30)))
                _service.JoinLocal(address);
            DrawMessage();
            GUILayout.EndArea();
        }

        private void DrawMessage()
        {
            if (!string.IsNullOrEmpty(_service.PendingMessage))
                GUILayout.Label(_service.PendingMessage);
        }
    }
}
