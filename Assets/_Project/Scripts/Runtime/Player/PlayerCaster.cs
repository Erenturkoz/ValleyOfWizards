using BuyucuArena.Common;
using BuyucuArena.Spells;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(SpellLoadout))]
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
        private KitState _serverKit;
        private KitState _localKit;
        private byte _sequence;

        public Vector3 CastOrigin => transform.position + transform.forward * 0.6f + Vector3.up * 1.4f;
        public int SlotCount => FixedSlotCount;
        public string KitName => HasKit(Kit.Value) ? _kits[Kit.Value].Name : "";
        public string SlotName(int slot)
        {
            var state = IsOwner ? _localKit : GetKit(Kit.Value);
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
            _serverKit = _localKit = null;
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
            _serverKit = GetKit(Kit.Value);
            _localKit = GetKit(Kit.Value);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // Initial SyncVars can arrive before OnStartNetwork, including for a late joiner.
            _localKit = GetKit(Kit.Value);
        }

        public override void OnStopNetwork()
        {
            Kit.OnChange -= OnKitChanged;
            _kits = null;
            _serverKit = _localKit = null;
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
            // Lock a host owner immediately on the server change. Its later client callback
            // must not restart the cosmetic timer or restore an older, coalesced kit value.
            if (!IsOwner || (!asServer && IsServerStarted)) return;
            _localKit = GetKit(next);
            if (_localKit == null) return;
            uint until = KitLockEndTick();
            _localKit.LocalCooldowns.LockAll(until);
            _localKit.LocalLockedUntilTick = until;
            _localKit.LocalHasLock = true;
        }

        public float CooldownRemaining(int slot)
        {
            if (!IsOwner || !IsClientStarted || !ValidSlot(_localKit, slot)) return 0f;
            uint now = TimeManager.LocalTick;
            float remaining = 0f;
            if (_localKit.LocalHasCast[slot])
            {
                float elapsed = (float)((now - _localKit.LocalCastTicks[slot]) * TimeManager.TickDelta);
                remaining = Mathf.Max(0f, _localKit.Spells[slot].CooldownSeconds - elapsed);
            }
            if (_localKit.LocalHasLock)
            {
                int ticks = unchecked((int)(_localKit.LocalLockedUntilTick - now));
                if (ticks > 0) remaining = Mathf.Max(remaining, (float)(ticks * TimeManager.TickDelta));
            }
            return remaining;
        }

        private void Update()
        {
            if (!IsClientStarted || !IsOwner || _input == null) return;
            bool canAct = _combat != null && _combat.Health.Value > 0 && !IsControlLocked &&
                          Cursor.lockState == CursorLockMode.Locked;
            bool changingKit = false;
            // Always consume presses, even when dead, locked, or missing spell data.
            if (_input.ConsumeKitPressed(out int kit) && canAct && HasKit(kit) && kit != Kit.Value)
            {
                SelectKit((byte)kit);
                changingKit = true;
            }

            var world = SpellWorld.Instance;
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                if (!_input.ConsumeCastPressed(slot) || !canAct || changingKit || !ValidSlot(_localKit, slot) ||
                    world == null || !world.IsClientStarted)
                    continue;
                uint now = TimeManager.LocalTick;
                if (!_localKit.LocalCooldowns.CanCast(slot, now)) continue;
                var spell = _localKit.Spells[slot];
                Vector3 aim = _aim.AimPoint;
                if (!AimMath.IsFinite(aim)) continue;
                Vector3 clamped = AimMath.ClampToRange(CastOrigin, aim, spell.Range);
                if (!AimMath.TryGetDirection(CastOrigin, clamped, out _)) continue;
                _localKit.LocalCooldowns.Record(slot, now);
                _localKit.LocalCastTicks[slot] = now;
                _localKit.LocalHasCast[slot] = true;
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
            _serverKit = _kits[kit];
            _serverKit.ServerCooldowns.LockAll(KitLockEndTick());
            Kit.Value = kit;
        }

        [ServerRpc]
        private void CastRequest(byte slot, Vector3 aimPoint, byte castSequence)
        {
            if (!ValidSlot(_serverKit, slot) || _combat == null || _combat.Health.Value <= 0 ||
                IsControlLocked || !AimMath.IsFinite(aimPoint)) return;
            var world = SpellWorld.Instance;
            if (world == null || !world.IsServerStarted) return;
            uint now = TimeManager.LocalTick;
            if (!_serverKit.ServerCooldowns.CanCast(slot, now)) return;
            var spell = _serverKit.Spells[slot];
            Vector3 origin = CastOrigin;
            Vector3 clamped = AimMath.ClampToRange(origin, aimPoint, spell.Range);
            if (!AimMath.TryGetDirection(origin, clamped, out _)) return;
            _serverKit.ServerCooldowns.Record(slot, now);
            world.ServerCast(this, spell, origin, clamped, castSequence);
        }
    }
}
