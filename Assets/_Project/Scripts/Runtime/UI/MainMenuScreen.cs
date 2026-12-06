using BuyucuArena.Networking;
using FishNet;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Main menu controller (UIDocument MainMenu.uxml). Steam mode: create lobby; local mode:
    /// name, host, join by address. Connection logic lives in <see cref="ConnectionService"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuScreen : MonoBehaviour
    {
        private const float ConnectTimeoutSeconds = 15f;
        private const string FallbackMessage = "Steam çalışmıyor, yerel modda";

        private UIDocument _document;
        private VisualElement _steamGroup;
        private VisualElement _localGroup;
        private Label _hint;
        private Button _createLobby;
        private Button _host;
        private Button _join;
        private Button _settings;
        private Button _quit;
        private TextField _name;
        private TextField _address;
        private Label _message;
        private SettingsPanel _settingsPanel;

        private bool _modeApplied;
        private bool _connecting;
        private LocalConnectionState _lastClientState = LocalConnectionState.Stopped;
        private float _connectStartedAt;

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            var root = _document.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[MainMenuScreen] UIDocument has no root visual element.", this);
                return;
            }

            _steamGroup = root.Q<VisualElement>("menu-steam");
            _localGroup = root.Q<VisualElement>("menu-local");
            _hint = root.Q<Label>("menu-hint");
            _createLobby = root.Q<Button>("menu-create-lobby");
            _host = root.Q<Button>("menu-host");
            _join = root.Q<Button>("menu-join");
            _settings = root.Q<Button>("menu-settings");
            _quit = root.Q<Button>("menu-quit");
            _name = root.Q<TextField>("menu-name");
            _address = root.Q<TextField>("menu-address");
            _message = root.Q<Label>("menu-message");
            var version = root.Q<Label>("menu-version");
            if (version != null) version.text = "v" + Application.version;

            if (_createLobby != null) _createLobby.clicked += OnCreateLobby;
            if (_host != null) _host.clicked += OnHost;
            if (_join != null) _join.clicked += OnJoin;
            if (_settings != null) _settings.clicked += OnSettings;
            if (_quit != null) _quit.clicked += OnQuit;
            if (_name != null)
            {
                _name.isDelayed = false;
                _name.SetValueWithoutNotify(GameSettings.PlayerName);
                _name.RegisterValueChangedCallback(OnNameChanged);
                _name.RegisterCallback<BlurEvent>(OnNameBlur);
            }

            _settingsPanel = SettingsPanel.Attach(root);

            _modeApplied = false;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            SetMessage(string.Empty);
            SetBusy(false);
        }

        private void OnDisable()
        {
            if (_createLobby != null) _createLobby.clicked -= OnCreateLobby;
            if (_host != null) _host.clicked -= OnHost;
            if (_join != null) _join.clicked -= OnJoin;
            if (_settings != null) _settings.clicked -= OnSettings;
            if (_quit != null) _quit.clicked -= OnQuit;
            if (_name != null)
            {
                _name.UnregisterValueChangedCallback(OnNameChanged);
                _name.UnregisterCallback<BlurEvent>(OnNameBlur);
            }
        }

        private void Update()
        {
            var service = ConnectionService.Instance;
            if (service == null) return;

            if (!_modeApplied)
            {
                ApplyMode(service.IsSteam);
                _modeApplied = true;
                if (TransportSelector.FellBackToLocal && string.IsNullOrEmpty(service.PendingMessage))
                    service.ShowMessage(FallbackMessage);
            }

            string message = service.ConsumePendingMessage();
            if (!string.IsNullOrEmpty(message))
            {
                SetMessage(message);
                SetBusy(false);
            }

            var manager = InstanceFinder.NetworkManager;
            var state = manager != null
                ? manager.TransportManager.Transport.GetConnectionState(false)
                : LocalConnectionState.Stopped;
            if (state != _lastClientState)
            {
                if (state == LocalConnectionState.Starting) SetBusy(true);
                else if (state == LocalConnectionState.Stopped) SetBusy(false);
                _lastClientState = state;
            }
            if (_connecting && Time.unscaledTime - _connectStartedAt > ConnectTimeoutSeconds)
                SetBusy(false);

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        private void ApplyMode(bool steam)
        {
            SetVisible(_steamGroup, steam);
            SetVisible(_localGroup, !steam);
            SetVisible(_hint, steam);
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList("hidden", !visible);
        }

        private void OnCreateLobby() => Connect(service => service.CreateSteamLobby());
        private void OnHost() => Connect(service => service.HostLocal());

        private void OnJoin()
        {
            string address = string.IsNullOrWhiteSpace(_address?.value) ? "localhost" : _address.value.Trim();
            Connect(service => service.JoinLocal(address));
        }

        private void Connect(System.Action<ConnectionService> action)
        {
            var service = ConnectionService.Instance;
            if (service == null || _connecting) return;
            SetMessage(string.Empty);
            SetBusy(true);
            action(service);
            // Instant failures set the message synchronously; Update picks them up next frame.
        }

        private void OnSettings() => _settingsPanel?.Show();

        private void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnNameChanged(ChangeEvent<string> evt) => GameSettings.PlayerName = evt.newValue;

        private void OnNameBlur(BlurEvent evt)
        {
            _name.SetValueWithoutNotify(GameSettings.PlayerName);
            GameSettings.Save();
        }

        private void SetBusy(bool busy)
        {
            _connecting = busy;
            if (busy) _connectStartedAt = Time.unscaledTime;
            _createLobby?.SetEnabled(!busy);
            _host?.SetEnabled(!busy);
            _join?.SetEnabled(!busy);
        }

        private void SetMessage(string text)
        {
            if (_message == null) return;
            bool has = !string.IsNullOrEmpty(text);
            _message.enableRichText = false;
            _message.text = has ? text : string.Empty;
            _message.EnableInClassList("hidden", !has);
            bool muted = has && text == FallbackMessage;
            _message.EnableInClassList("label-muted", muted);
            _message.EnableInClassList("text-bad", has && !muted);
        }
    }
}
