using BuyucuArena.UI;
using FishNet.Object;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Points the scene's third-person camera at the local player and turns it with the mouse.
    /// The mouse wheel zooms (<see cref="CameraZoomRules"/>); the chosen distance survives respawns.
    /// The cursor is captured unless a UI (pause menu, lobby, results) blocks player input;
    /// sensitivity and Y inversion come from <see cref="GameSettings"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerCameraBinder : NetworkBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float degreesPerPixel = 0.12f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;

        private static float _wantedDistance = CameraZoomRules.DefaultDistance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _wantedDistance = CameraZoomRules.DefaultDistance;

        private PlayerInputReader _input;
        private PlayerCombat _combat;
        private bool CanCapture => (_combat == null || _combat.Health.Value > 0) &&
            !PlayerInputReader.AnyLocalBlock && !PlayerInputReader.TreeOpen;
        private CinemachineCamera _vcam;
        private CinemachineThirdPersonFollow _follow;
        private float _distance;
        private float _yaw;
        private float _pitch;
        private bool _active;
        private float _sensitivity = 1f;
        private float _ySign = 1f;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _combat = GetComponent<PlayerCombat>();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsOwner)
                return;

            var vcam = FindAnyObjectByType<CinemachineCamera>();
            if (vcam == null)
            {
                Debug.LogWarning("[PlayerCameraBinder] No CinemachineCamera in the scene.");
                return;
            }

            vcam.Target.TrackingTarget = cameraTarget;
            _vcam = vcam;
            _follow = vcam.GetComponent<CinemachineThirdPersonFollow>();
            _distance = _wantedDistance;
            ApplyZoom();
            _yaw = transform.eulerAngles.y;
            _active = true;
            ReadSettings();
            GameSettings.Changed += ReadSettings;
            SetCursorCaptured(CanCapture);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (!_active)
                return;
            _active = false;
            GameSettings.Changed -= ReadSettings;
            SetCursorCaptured(false);
        }

        private void OnDestroy() => GameSettings.Changed -= ReadSettings;

        private void ReadSettings()
        {
            _sensitivity = GameSettings.MouseSensitivity;
            _ySign = GameSettings.InvertY ? -1f : 1f;
        }

        private void LateUpdate()
        {
            if (!_active)
                return;

            bool wantCaptured = CanCapture;
            if (wantCaptured != (Cursor.lockState == CursorLockMode.Locked))
                SetCursorCaptured(wantCaptured);

            if (wantCaptured)
            {
                Vector2 look = _input.Look;
                float scale = degreesPerPixel * _sensitivity;
                _yaw += look.x * scale;
                _pitch = Mathf.Clamp(_pitch - look.y * scale * _ySign, minPitch, maxPitch);
                if (Mouse.current != null)
                    _wantedDistance = CameraZoomRules.Zoom(_wantedDistance, Mouse.current.scroll.ReadValue().y);
            }

            cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / CameraZoomRules.SmoothTime);
            _distance = Mathf.Lerp(_distance, _wantedDistance, blend);
            ApplyZoom();
        }

        /// <summary>Shapes the follow rig only while it follows this player (the spectator camera may hold it).</summary>
        private void ApplyZoom()
        {
            if (_follow == null || _vcam.Target.TrackingTarget != cameraTarget)
                return;
            _follow.CameraDistance = _distance;
            _follow.ShoulderOffset = CameraZoomRules.ShoulderOffset(_distance);
        }

        private static void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
