using BuyucuArena.Spells;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(SpellLoadout))]
    public sealed class PlayerCaster : NetworkBehaviour
    {
        private const uint ServerCooldownToleranceTicks = 6;
        [SerializeField] private SpellCatalog catalog;
        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerCombat _combat;
        private SpellDefinition[] _spells;
        private SpellCooldowns _serverCooldowns;
        private SpellCooldowns _localCooldowns;
        private uint[] _localCastTicks;
        private bool[] _localHasCast;
        private byte _sequence;

        public Vector3 CastOrigin => transform.position + transform.forward * 0.6f + Vector3.up * 1.4f;
        public int SlotCount => _spells?.Length ?? 0;
        public string SlotName(int slot) => ValidSlot(slot) ? _spells[slot].DisplayName ?? "" : "";

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _combat = GetComponent<PlayerCombat>();
            _spells = null;
            var ids = GetComponent<SpellLoadout>().SpellIds;
            if (catalog == null || ids == null || ids.Length > 256 || _combat == null)
            {
                Debug.LogError("[PlayerCaster] Missing catalog, loadout, or combat component; casting disabled.", this);
                return;
            }
            foreach (byte id in ids)
            {
                if (catalog.TryGet(id, out _)) continue;
                Debug.LogError($"[PlayerCaster] Unknown loadout spell ID {id}; casting disabled.", this);
                return;
            }
            _spells = new SpellDefinition[ids.Length];
            for (int i = 0; i < ids.Length; i++) catalog.TryGet(ids[i], out _spells[i]);
            float[] cooldowns = catalog.CooldownsFor(ids);
            _serverCooldowns = new SpellCooldowns(cooldowns, (float)TimeManager.TickDelta, ServerCooldownToleranceTicks);
            _localCooldowns = new SpellCooldowns(cooldowns, (float)TimeManager.TickDelta, 0);
            _localCastTicks = new uint[ids.Length];
            _localHasCast = new bool[ids.Length];
        }

        public float CooldownRemaining(int slot)
        {
            if (!IsOwner || !IsClientStarted || !ValidSlot(slot) || !_localHasCast[slot]) return 0f;
            float elapsed = (float)((TimeManager.LocalTick - _localCastTicks[slot]) * TimeManager.TickDelta);
            return Mathf.Max(0f, _spells[slot].CooldownSeconds - elapsed);
        }

        private bool ValidSlot(int slot) => _spells != null && slot >= 0 && slot < _spells.Length;

        private void Update()
        {
            if (!IsClientStarted || !IsOwner || _spells == null) return;
            var world = SpellWorld.Instance;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (!_input.ConsumeCastPressed(slot) || Cursor.lockState != CursorLockMode.Locked ||
                    _combat.Health.Value <= 0 || world == null || !world.IsClientStarted)
                    continue;
                uint now = TimeManager.LocalTick;
                if (!_localCooldowns.CanCast(slot, now)) continue;
                var spell = _spells[slot];
                Vector3 aim = _aim.AimPoint;
                if (!AimMath.IsFinite(aim)) continue;
                Vector3 clamped = AimMath.ClampToRange(CastOrigin, aim, spell.Range);
                if (!AimMath.TryGetDirection(CastOrigin, clamped, out _)) continue;
                _localCooldowns.Record(slot, now);
                _localCastTicks[slot] = now;
                _localHasCast[slot] = true;
                byte sequence = _sequence++;
                world.PlayLocalCast(this, spell, CastOrigin, clamped, sequence);
                CastRequest((byte)slot, aim, sequence);
            }
        }

        [ServerRpc]
        private void CastRequest(byte slot, Vector3 aimPoint, byte castSequence)
        {
            if (!ValidSlot(slot) || _combat.Health.Value <= 0 || !AimMath.IsFinite(aimPoint)) return;
            var world = SpellWorld.Instance;
            if (world == null || !world.IsServerStarted) return;
            uint now = TimeManager.LocalTick;
            if (!_serverCooldowns.CanCast(slot, now)) return;
            var spell = _spells[slot];
            Vector3 origin = CastOrigin;
            Vector3 clamped = AimMath.ClampToRange(origin, aimPoint, spell.Range);
            if (!AimMath.TryGetDirection(origin, clamped, out _)) return;
            _serverCooldowns.Record(slot, now);
            world.ServerCast(this, spell, origin, clamped, castSequence);
        }
    }
}
