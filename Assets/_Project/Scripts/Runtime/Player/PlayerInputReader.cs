using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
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
        // Static so UI can block input before a local player exists (and across respawns).
        private sealed class OwnerComparer : IEqualityComparer<object>
        {
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
        }

        private static readonly HashSet<object> BlockOwners = new(new OwnerComparer());
        private static uint _blockVersion;
        private uint _observedBlockVersion;

        public static bool AnyLocalBlock => BlockOwners.Count > 0;

        /// <summary>Each UI owner must release its own block when it closes or is disabled.</summary>
        public static void SetBlocked(object owner, bool blocked)
        {
            if (ReferenceEquals(owner, null)) throw new ArgumentNullException(nameof(owner));
            if (blocked)
            {
                // Invalidate buffered presses even if the UI opens and closes between input ticks.
                if (BlockOwners.Add(owner)) _blockVersion++;
            }
            else BlockOwners.Remove(owner);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBlocks()
        {
            BlockOwners.Clear();
            _blockVersion++;
        }

        [SerializeField] private InputActionAsset actions;

        private InputActionAsset _actionInstance;
        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _dodge;
        private bool _dodgeQueued;
        private InputAction _jump;
        private bool _jumpQueued;
        private InputAction _cast0;
        private InputAction _cast1;
        private InputAction _cast2;
        private InputAction _cast3;
        private InputAction _pickLeft;
        private InputAction _pickRight;
        private int _pickQueued = -1;
        private readonly bool[] _castQueued = new bool[4];

        public Vector2 Move => AnyLocalBlock ? Vector2.zero : _move.ReadValue<Vector2>();
        public Vector2 Look => AnyLocalBlock ? Vector2.zero : _look.ReadValue<Vector2>();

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
            _jump = _map.FindAction("Jump", throwIfNotFound: true);
            _cast0 = _map.FindAction("Cast0", throwIfNotFound: true);
            _cast1 = _map.FindAction("Cast1", throwIfNotFound: true);
            _cast2 = _map.FindAction("Cast2", throwIfNotFound: true);
            _cast3 = _map.FindAction("Cast3", throwIfNotFound: true);
            _pickLeft = _map.FindAction("PickLeft", throwIfNotFound: true);
            _pickRight = _map.FindAction("PickRight", throwIfNotFound: true);
        }

        private void OnDestroy()
        {
            if (_actionInstance != null)
                Destroy(_actionInstance);
        }

        private void OnEnable()
        {
            _dodge.performed += QueueDodge;
            _jump.performed += QueueJump;
            _cast0.performed += QueueCast0;
            _cast1.performed += QueueCast1;
            _cast2.performed += QueueCast2;
            _cast3.performed += QueueCast3;
            _pickLeft.performed += QueuePickLeft;
            _pickRight.performed += QueuePickRight;
            _map.Enable();
        }

        private void OnDisable()
        {
            _map.Disable();
            _dodge.performed -= QueueDodge;
            _jump.performed -= QueueJump;
            _cast0.performed -= QueueCast0;
            _cast1.performed -= QueueCast1;
            _cast2.performed -= QueueCast2;
            _cast3.performed -= QueueCast3;
            _pickLeft.performed -= QueuePickLeft;
            _pickRight.performed -= QueuePickRight;
            ClearQueuedPresses();
        }

        private void ClearQueuedPresses()
        {
            _castQueued[0] = _castQueued[1] = _castQueued[2] = _castQueued[3] = false;
            _dodgeQueued = false;
            _jumpQueued = false;
            _pickQueued = -1;
        }

        private bool CanReadPress()
        {
            if (_observedBlockVersion != _blockVersion)
            {
                ClearQueuedPresses();
                _observedBlockVersion = _blockVersion;
            }
            return !AnyLocalBlock;
        }

        /// <summary>Returns true once per dodge press, so a press between ticks is never lost or repeated.</summary>
        public bool ConsumeDodgePressed()
        {
            if (!CanReadPress()) return false;
            bool pressed = _dodgeQueued;
            _dodgeQueued = false;
            return pressed;
        }

        public bool ConsumeJumpPressed()
        {
            if (!CanReadPress()) return false;
            bool pressed = _jumpQueued;
            _jumpQueued = false;
            return pressed;
        }

        public bool ConsumeCastPressed(int slot)
        {
            if (!CanReadPress()) return false;
            if (slot < 0 || slot >= _castQueued.Length)
                return false;
            bool pressed = _castQueued[slot];
            _castQueued[slot] = false;
            return pressed;
        }

        public bool ConsumePickPressed(out int option)
        {
            if (!CanReadPress())
            {
                option = -1;
                return false;
            }
            option = _pickQueued;
            _pickQueued = -1;
            return option >= 0;
        }

        private void QueuePickLeft(InputAction.CallbackContext _) { if (CanReadPress()) _pickQueued = 0; }
        private void QueuePickRight(InputAction.CallbackContext _) { if (CanReadPress()) _pickQueued = 1; }
        private void QueueCast3(InputAction.CallbackContext _) { if (CanReadPress()) _castQueued[3] = true; }
        private void QueueCast0(InputAction.CallbackContext _) { if (CanReadPress()) _castQueued[0] = true; }
        private void QueueCast1(InputAction.CallbackContext _) { if (CanReadPress()) _castQueued[1] = true; }
        private void QueueCast2(InputAction.CallbackContext _) { if (CanReadPress()) _castQueued[2] = true; }

        private void QueueJump(InputAction.CallbackContext _) { if (CanReadPress()) _jumpQueued = true; }

        private void QueueDodge(InputAction.CallbackContext _) { if (CanReadPress()) _dodgeQueued = true; }
    }
}

