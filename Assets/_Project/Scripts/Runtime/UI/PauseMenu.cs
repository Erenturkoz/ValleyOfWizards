using BuyucuArena.Match;
using BuyucuArena.Networking;
using BuyucuArena.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// ESC menu (UIDocument PauseMenu.uxml): Devam, Ayarlar, Maçı bitir (host, Playing only), Ayrıl.
    /// While open the cursor is free and the player gets no input; the match keeps running.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private VisualElement _overlay;
        private Button _resume;
        private Button _settings;
        private Button _end;
        private Button _leave;
        private SettingsPanel _settingsPanel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[PauseMenu] UIDocument has no root visual element.", this);
                return;
            }
            _overlay = root.Q<VisualElement>("pause-overlay");
            _resume = root.Q<Button>("pause-resume");
            _settings = root.Q<Button>("pause-settings");
            _end = root.Q<Button>("pause-end");
            _leave = root.Q<Button>("pause-leave");
            if (_resume != null) _resume.clicked += Close;
            if (_settings != null) _settings.clicked += OnSettings;
            if (_end != null) _end.clicked += OnEndMatch;
            if (_leave != null) _leave.clicked += OnLeave;
            _settingsPanel = SettingsPanel.Attach(root);
        }

        private void OnDisable()
        {
            if (_resume != null) _resume.clicked -= Close;
            if (_settings != null) _settings.clicked -= OnSettings;
            if (_end != null) _end.clicked -= OnEndMatch;
            if (_leave != null) _leave.clicked -= OnLeave;
            ReleaseBlock();
        }

        private void Update()
        {
            var director = MatchDirector.Instance;
            bool playing = director != null && director.IsClientStarted && director.Phase.Value == MatchPhase.Playing;
            if (IsOpen && !playing)
            {
                Close();
                return;
            }
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

            if (_settingsPanel != null && _settingsPanel.IsOpen) _settingsPanel.Hide();
            else if (IsOpen) Close();
            else if (playing && !PlayerInputReader.AnyLocalBlock) Open(director);
        }

        private void Open(MatchDirector director)
        {
            IsOpen = true;
            _overlay?.RemoveFromClassList("hidden");
            _end?.EnableInClassList("hidden", !director.IsLocalHost);
            PlayerInputReader.SetBlocked(this, true);
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        private void Close()
        {
            _settingsPanel?.Hide();
            _overlay?.AddToClassList("hidden");
            ReleaseBlock();
            if (!PlayerInputReader.AnyLocalBlock && MatchDirector.Instance != null)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }

        private void ReleaseBlock()
        {
            IsOpen = false;
            PlayerInputReader.SetBlocked(this, false);
        }

        private void OnSettings() => _settingsPanel?.Show();

        private void OnEndMatch()
        {
            var director = MatchDirector.Instance;
            if (director != null && director.IsLocalHost && director.Phase.Value == MatchPhase.Playing)
                director.RequestEndMatch();
            Close();
        }

        private void OnLeave()
        {
            Close();
            ConnectionService.Instance?.Leave();
        }
    }
}
