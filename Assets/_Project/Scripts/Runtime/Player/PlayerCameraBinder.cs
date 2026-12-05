using BuyucuArena.UI;
using FishNet.Object;
using Unity.Cinemachine;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Points the scene's third-person camera at the local player and turns it with the mouse.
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

        private PlayerInputReader _input;
        private float _yaw;
        private float _pitch;
        private bool _active;
        private float _sensitivity = 1f;
        private float _ySign = 1f;

        private void Awake() => _input = GetComponent<PlayerInputReader>();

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
            _yaw = transform.eulerAngles.y;
            _active = true;
            ReadSettings();
            GameSettings.Changed += ReadSettings;
            SetCursorCaptured(!PlayerInputReader.AnyLocalBlock);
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

            bool wantCaptured = !PlayerInputReader.AnyLocalBlock;
            if (wantCaptured != (Cursor.lockState == CursorLockMode.Locked))
                SetCursorCaptured(wantCaptured);

            if (wantCaptured)
            {
                Vector2 look = _input.Look;
                float scale = degreesPerPixel * _sensitivity;
                _yaw += look.x * scale;
                _pitch = Mathf.Clamp(_pitch - look.y * scale * _ySign, minPitch, maxPitch);
            }

            cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private static void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
