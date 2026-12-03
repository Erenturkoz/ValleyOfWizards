using BuyucuArena.Common;
using BuyucuArena.Spells;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(SpellLoadout))]
    [RequireComponent(typeof(PlayerStatus))]
    public sealed class PlayerCaster : NetworkBehaviour
    {
        private const int FixedSlotCount = 3;
        private const uint ServerCooldownToleranceTicks = 6;
        [SerializeField] private SpellCatalog catalog;
        public readonly SyncVar<byte> Kit = new();

        // Allocate and validate once at network start, never in Update or a kit-change callback.
        // Retaining each kit's timers prevents switching away and back to bypass cooldowns.
        private sealed class KitState
        {
            public string Name;
            public readonly SpellDefinition[] Spells = new SpellDefinition[FixedSlotCount];
            public SpellCooldowns ServerCooldowns;
            public SpellCooldowns LocalCooldowns;
            public readonly uint[] LocalCastTicks = new uint[FixedSlotCount];
            public readonly bool[] LocalHasCast = new bool[FixedSlotCount];
            public uint LocalLockedUntilTick;
            public bool LocalHasLock;
        }

        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerCombat _combat;
        private PlayerStatus _status;
        private KitState[] _kits;
        private byte? _pendingInitialKit;
        private byte _pendingKit;
        private bool _hasPendingKit;
        private double _pendingKitDeadline;
        private byte _sequence;

        private KitState LocalKit => GetKit(Kit.Value);
        public Vector3 CastOrigin => transform.position + transform.forward * 0.6f + Vector3.up * 1.4f;
        public int SlotCount => FixedSlotCount;
        public string KitName => LocalKit?.Name ?? "";
        public string SlotName(int slot)
        {
            var state = LocalKit;
            return ValidSlot(state, slot) ? state.Spells[slot].DisplayName ?? "" : "";
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _combat = GetComponent<PlayerCombat>();
            _status = GetComponent<PlayerStatus>();
            var kits = GetComponent<SpellLoadout>().Kits;
            _hasPendingKit = false;
            _kits = null;
            Kit.OnChange += OnKitChanged;
            if (catalog == null || kits == null || _combat == null)
            {
                Debug.LogError("[PlayerCaster] Missing catalog, kits, or combat component; casting disabled.", this);
                return;
            }

            _kits = new KitState[Mathf.Min(kits.Length, 256)];
            float tickDelta = (float)TimeManager.TickDelta;
            for (int kit = 0; kit < _kits.Length; kit++)
            {
                var definition = kits[kit];
                if (definition == null) continue;
                var state = new KitState { Name = definition.DisplayName ?? "" };
                var cooldowns = new float[FixedSlotCount];
                var ids = definition.SpellIds;
                // Validate every ID; invalid entries stay empty rather than shifting other slots.
                for (int slot = 0; ids != null && slot < ids.Length; slot++)
                {
                    if (!catalog.TryGet(ids[slot], out var spell))
                    {
                        Debug.LogError($"[PlayerCaster] Unknown spell ID {ids[slot]} in kit {kit}; slot left empty.", this);
                        continue;
                    }
                    if (slot >= FixedSlotCount) continue;
                    state.Spells[slot] = spell;
                    cooldowns[slot] = spell.CooldownSeconds;
                }
                state.ServerCooldowns = new SpellCooldowns(cooldowns, tickDelta, ServerCooldownToleranceTicks);
                state.LocalCooldowns = new SpellCooldowns(cooldowns, tickDelta, 0);
                _kits[kit] = state;
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            SetKit(_pendingInitialKit ?? Kit.Value, false);
            _pendingInitialKit = null;
        }

        public override void OnStopNetwork()
        {
            Kit.OnChange -= OnKitChanged;
            _kits = null;
            _hasPendingKit = false;
            base.OnStopNetwork();
        }

        private bool IsControlLocked => _status != null && _status.IsControlLocked;
        private bool HasKit(int kit) => _kits != null && kit >= 0 && kit < _kits.Length && _kits[kit] != null;
        private KitState GetKit(int kit) => HasKit(kit) ? _kits[kit] : null;
        private static bool ValidSlot(KitState state, int slot) =>
            state != null && slot >= 0 && slot < FixedSlotCount && state.Spells[slot] != null;

        private uint KitLockEndTick() =>
            TimeManager.LocalTick + (uint)TickMath.SecondsToTicks(1f, (float)TimeManager.TickDelta);

        private void OnKitChanged(byte previous, byte next, bool asServer)
        {
            // Only confirmation of an owner's selection starts its cosmetic lock.
            // Initial kit replication must not lock slots; a host's client echo must not relock them.
            if (!IsOwner || (!asServer && IsServerStarted)) return;
            if (!_hasPendingKit || Kit.Value != _pendingKit) return;
            _hasPendingKit = false;
            var state = LocalKit;
            if (state == null) return;
            uint until = KitLockEndTick();
            state.LocalCooldowns.LockAll(until);
            state.LocalLockedUntilTick = until;
            state.LocalHasLock = true;
        }

        public float CooldownRemaining(int slot)
        {
            var state = LocalKit;
            if (!IsOwner || !IsClientStarted || !ValidSlot(state, slot)) return 0f;
            uint now = TimeManager.LocalTick;
            float remaining = 0f;
            if (state.LocalHasCast[slot])
            {
                float elapsed = (float)((now - state.LocalCastTicks[slot]) * TimeManager.TickDelta);
                remaining = Mathf.Max(0f, state.Spells[slot].CooldownSeconds - elapsed);
            }
            if (state.LocalHasLock)
            {
                int ticks = unchecked((int)(state.LocalLockedUntilTick - now));
                if (ticks > 0) remaining = Mathf.Max(remaining, (float)(ticks * TimeManager.TickDelta));
            }
            return remaining;
        }

        private void Update()
        {
            if (!IsClientStarted || !IsOwner || _input == null) return;
            if (_hasPendingKit && (Kit.Value == _pendingKit ||
                Time.realtimeSinceStartupAsDouble >= _pendingKitDeadline))
                _hasPendingKit = false;
            bool canAct = _combat != null && _combat.Health.Value > 0 && !IsControlLocked &&
                          Cursor.lockState == CursorLockMode.Locked;
            bool changingKit = false;
            // Always consume presses, even when dead, locked, or missing spell data.
            if (_input.ConsumeKitPressed(out int kit) && canAct && HasKit(kit) && kit != Kit.Value)
            {
                // Set before the RPC: a host can acknowledge the change synchronously.
                _pendingKit = (byte)kit;
                _pendingKitDeadline = Time.realtimeSinceStartupAsDouble + 1d;
                _hasPendingKit = true;
                SelectKit((byte)kit);
                changingKit = true;
            }

            var world = SpellWorld.Instance;
            var state = LocalKit;
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                if (!_input.ConsumeCastPressed(slot) || !canAct || changingKit || _hasPendingKit || !ValidSlot(state, slot) ||
                    world == null || !world.IsClientStarted)
                    continue;
                uint now = TimeManager.LocalTick;
                if (!state.LocalCooldowns.CanCast(slot, now)) continue;
                var spell = state.Spells[slot];
                Vector3 aim = _aim.AimPoint;
                if (!AimMath.IsFinite(aim)) continue;
                Vector3 clamped = AimMath.ClampToRange(CastOrigin, aim, spell.Range);
                if (!AimMath.TryGetDirection(CastOrigin, clamped, out _)) continue;
                state.LocalCooldowns.Record(slot, now);
                state.LocalCastTicks[slot] = now;
                state.LocalHasCast[slot] = true;
                byte sequence = _sequence++;
                world.PlayLocalCast(this, spell, CastOrigin, clamped, sequence);
                CastRequest((byte)slot, aim, sequence);
            }
        }

        [ServerRpc]
        public void SelectKit(byte kit)
        {
            if (_combat == null || _combat.Health.Value <= 0 || IsControlLocked ||
                kit == Kit.Value || !HasKit(kit)) return;
            SetKit(kit, true);
        }

        /// <summary>Prepares a respawn kit before Spawn, or sets it on an initialized server object, without a switch lock.</summary>
        // No [Server] attribute: before Spawn the object has no NetworkManager yet, so FishNet's
        // guard would silently skip the call. Only server code (PlayerSpawner) calls this.
        public void ServerSetInitialKit(byte kit)
        {
            // OnStartNetwork builds the kit states before OnStartServer applies a pre-spawn value.
            if (!IsServerInitialized)
                _pendingInitialKit = kit;
            else
                SetKit(kit, false);
        }

        [Server]
        private void SetKit(byte kit, bool lockSlots)
        {
            if (!HasKit(kit)) kit = 0;
            var state = GetKit(kit);
            if (lockSlots && state != null)
                state.ServerCooldowns.LockAll(KitLockEndTick());
            if (!lockSlots) _hasPendingKit = false;
            Kit.Value = kit;
        }

        [ServerRpc]
        private void CastRequest(byte slot, Vector3 aimPoint, byte castSequence)
        {
            var state = GetKit(Kit.Value);
            if (!ValidSlot(state, slot) || _combat == null || _combat.Health.Value <= 0 ||
                IsControlLocked || !AimMath.IsFinite(aimPoint)) return;
            var world = SpellWorld.Instance;
            if (world == null || !world.IsServerStarted) return;
            uint now = TimeManager.LocalTick;
            if (!state.ServerCooldowns.CanCast(slot, now)) return;
            var spell = state.Spells[slot];
            Vector3 origin = CastOrigin;
            Vector3 clamped = AimMath.ClampToRange(origin, aimPoint, spell.Range);
            if (!AimMath.TryGetDirection(origin, clamped, out _)) return;
            state.ServerCooldowns.Record(slot, now);
            world.ServerCast(this, spell, origin, clamped, castSequence);
        }
    }
}
