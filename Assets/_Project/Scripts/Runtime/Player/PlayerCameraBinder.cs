using FishNet.Object;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Points the scene's third-person camera at the local player and turns it with the mouse.
    /// Esc frees the cursor (to click menus); Esc again recaptures it.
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
            SetCursorCaptured(true);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (!_active)
                return;
            _active = false;
            SetCursorCaptured(false);
        }

        private void LateUpdate()
        {
            if (!_active)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorCaptured(Cursor.lockState != CursorLockMode.Locked);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = _input.Look;
                _yaw += look.x * degreesPerPixel;
                _pitch = Mathf.Clamp(_pitch - look.y * degreesPerPixel, minPitch, maxPitch);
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
