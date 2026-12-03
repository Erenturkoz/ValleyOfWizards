using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Reads the local player's input. Each instance clones the action asset so
    /// enabling or disabling one player never affects another in the same process.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _dodge;
        private bool _dodgeQueued;

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 Look => _look.ReadValue<Vector2>();

        /// <summary>Yaw of the rendering camera, or of this object when there is none.</summary>
        public float CameraYaw
        {
            get
            {
                var cam = Camera.main;
                return cam != null ? cam.transform.eulerAngles.y : transform.eulerAngles.y;
            }
        }

        private void Awake()
        {
            var instance = Instantiate(actions);
            _map = instance.FindActionMap("Player", throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _look = _map.FindAction("Look", throwIfNotFound: true);
            _dodge = _map.FindAction("Dodge", throwIfNotFound: true);
        }

        private void OnEnable()
        {
            _dodge.performed += QueueDodge;
            _map.Enable();
        }

        private void OnDisable()
        {
            _map.Disable();
            _dodge.performed -= QueueDodge;
            _dodgeQueued = false;
        }

        /// <summary>Returns true once per dodge press, so a press between ticks is never lost or repeated.</summary>
        public bool ConsumeDodgePressed()
        {
            bool pressed = _dodgeQueued;
            _dodgeQueued = false;
            return pressed;
        }

        private void QueueDodge(InputAction.CallbackContext _) => _dodgeQueued = true;
    }
}
