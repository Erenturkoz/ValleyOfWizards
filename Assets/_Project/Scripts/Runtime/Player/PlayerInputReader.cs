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

        private InputActionAsset _actionInstance;
        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _dodge;
        private bool _dodgeQueued;
        private InputAction _cast0;
        private InputAction _cast1;
        private InputAction _cast2;
        private InputAction _cast3;
        private InputAction _pickLeft;
        private InputAction _pickRight;
        private int _pickQueued = -1;
        private InputAction _kit0;
        private InputAction _kit1;
        private InputAction _kit2;
        private int _kitQueued = -1;
        private readonly bool[] _castQueued = new bool[4];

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
            _actionInstance = Instantiate(actions);
            _map = _actionInstance.FindActionMap("Player", throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _look = _map.FindAction("Look", throwIfNotFound: true);
            _dodge = _map.FindAction("Dodge", throwIfNotFound: true);
            _cast0 = _map.FindAction("Cast0", throwIfNotFound: true);
            _cast1 = _map.FindAction("Cast1", throwIfNotFound: true);
            _cast2 = _map.FindAction("Cast2", throwIfNotFound: true);
            _cast3 = _map.FindAction("Cast3", throwIfNotFound: true);
            _pickLeft = _map.FindAction("PickLeft", throwIfNotFound: true);
            _pickRight = _map.FindAction("PickRight", throwIfNotFound: true);
            _kit0 = _map.FindAction("Kit0", throwIfNotFound: true);
            _kit1 = _map.FindAction("Kit1", throwIfNotFound: true);
            _kit2 = _map.FindAction("Kit2", throwIfNotFound: true);
        }

        private void OnDestroy()
        {
            if (_actionInstance != null)
                Destroy(_actionInstance);
        }

        private void OnEnable()
        {
            _dodge.performed += QueueDodge;
            _cast0.performed += QueueCast0;
            _cast1.performed += QueueCast1;
            _cast2.performed += QueueCast2;
            _cast3.performed += QueueCast3;
            _pickLeft.performed += QueuePickLeft;
            _pickRight.performed += QueuePickRight;
            _kit0.performed += QueueKit0;
            _kit1.performed += QueueKit1;
            _kit2.performed += QueueKit2;
            _map.Enable();
        }

        private void OnDisable()
        {
            _map.Disable();
            _dodge.performed -= QueueDodge;
            _cast0.performed -= QueueCast0;
            _cast1.performed -= QueueCast1;
            _cast2.performed -= QueueCast2;
            _cast3.performed -= QueueCast3;
            _pickLeft.performed -= QueuePickLeft;
            _pickRight.performed -= QueuePickRight;
            _kit0.performed -= QueueKit0;
            _kit1.performed -= QueueKit1;
            _kit2.performed -= QueueKit2;
            _castQueued[0] = _castQueued[1] = _castQueued[2] = _castQueued[3] = false;
            _kitQueued = -1;
            _dodgeQueued = false;
            _pickQueued = -1;
        }

        /// <summary>Returns true once per dodge press, so a press between ticks is never lost or repeated.</summary>
        public bool ConsumeDodgePressed()
        {
            bool pressed = _dodgeQueued;
            _dodgeQueued = false;
            return pressed;
        }

        public bool ConsumeCastPressed(int slot)
        {
            if (slot < 0 || slot >= _castQueued.Length)
                return false;
            bool pressed = _castQueued[slot];
            _castQueued[slot] = false;
            return pressed;
        }

        public bool ConsumePickPressed(out int option)
        {
            option = _pickQueued;
            _pickQueued = -1;
            return option >= 0;
        }

        private void QueuePickLeft(InputAction.CallbackContext _) => _pickQueued = 0;
        private void QueuePickRight(InputAction.CallbackContext _) => _pickQueued = 1;
        private void QueueCast3(InputAction.CallbackContext _) => _castQueued[3] = true;
        private void QueueCast0(InputAction.CallbackContext _) => _castQueued[0] = true;
        private void QueueCast1(InputAction.CallbackContext _) => _castQueued[1] = true;
        private void QueueCast2(InputAction.CallbackContext _) => _castQueued[2] = true;

        /// <summary>Consumes the most recent kit press, including presses discarded while locked.</summary>
        public bool ConsumeKitPressed(out int kit)
        {
            kit = _kitQueued;
            _kitQueued = -1;
            return kit >= 0;
        }

        private void QueueKit0(InputAction.CallbackContext _) => _kitQueued = 0;
        private void QueueKit1(InputAction.CallbackContext _) => _kitQueued = 1;
        private void QueueKit2(InputAction.CallbackContext _) => _kitQueued = 2;

        private void QueueDodge(InputAction.CallbackContext _) => _dodgeQueued = true;
    }
}

