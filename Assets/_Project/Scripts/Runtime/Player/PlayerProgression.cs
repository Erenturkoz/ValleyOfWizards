using System;
using BuyucuArena.Progression;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    public sealed class PlayerProgression : NetworkBehaviour
    {
        [SerializeField] private ProgressionSettings settings;
        public readonly SyncVar<byte> Level = new(1);
        public readonly SyncVar<byte> PowerLevel = new(1);
        public readonly SyncVar<int> Xp = new();
        private readonly SyncVar<ushort> _firePicks = new();
        private readonly SyncVar<ushort> _frostPicks = new();
        private readonly SyncVar<ushort> _stormPicks = new();
        public event Action PicksChanged;

        private ProgressionRules _rules;
        private ProgressionLedger _ledger;
        private int _clientId;
        private PlayerCaster _caster;
        private PlayerCombat _combat;

        private ProgressionRules Rules => _rules ??= settings.BuildRules();
        public LevelStats Stats => Rules.StatsFor(PowerLevel.Value);

        public ushort PicksOf(int kit) => kit switch
        {
            0 => _firePicks.Value,
            1 => _frostPicks.Value,
            2 => _stormPicks.Value,
            _ => 0
        };

        public int PendingPicks(int kit) => kit < 0 || kit >= 3 ? 0 :
            Math.Max(0, Rules.PicksUnlocked(Level.Value) - PickBook.DecodeCount(PicksOf(kit)));

        // No [Server]: NetworkManager is not assigned until Spawn.
        public void PrepareServerSpawn(ProgressionLedger ledger, ProgressionRules rules, int clientId)
        {
            _ledger = ledger;
            _rules = rules;
            _clientId = clientId;
            RefreshFromLedger();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            RefreshFromLedger();
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _caster = GetComponent<PlayerCaster>();
            _combat = GetComponent<PlayerCombat>();
            _ = Rules;
            _firePicks.OnChange += OnPicksChanged;
            _frostPicks.OnChange += OnPicksChanged;
            _stormPicks.OnChange += OnPicksChanged;
        }

        public override void OnStopNetwork()
        {
            _firePicks.OnChange -= OnPicksChanged;
            _frostPicks.OnChange -= OnPicksChanged;
            _stormPicks.OnChange -= OnPicksChanged;
            _ledger = null;
            base.OnStopNetwork();
        }

        private void OnPicksChanged(ushort previous, ushort next, bool asServer)
        {
            if (!asServer && IsServerStarted) return;
            PicksChanged?.Invoke();
        }

        internal void RefreshFromLedger()
        {
            if (_ledger == null || !_ledger.Contains(_clientId)) return;
            byte level = (byte)_ledger.LevelOf(_clientId);
            byte power = (byte)_ledger.PowerLevelOf(_clientId);
            int xp = _ledger.XpOf(_clientId);
            if (Level.Value != level) Level.Value = level;
            if (PowerLevel.Value != power) PowerLevel.Value = power;
            if (Xp.Value != xp) Xp.Value = xp;
            var picks = _ledger.PicksOf(_clientId);
            SetPicks(_firePicks, picks.Encode(0));
            SetPicks(_frostPicks, picks.Encode(1));
            SetPicks(_stormPicks, picks.Encode(2));
        }

        private static void SetPicks(SyncVar<ushort> sync, ushort value)
        {
            if (sync.Value != value) sync.Value = value;
        }

        [ServerRpc]
        public void RequestPick(byte option)
        {
            if (_ledger == null || _caster == null || _combat == null || _combat.Health.Value <= 0 || Owner == null || Owner.ClientId != _clientId ||
                !_ledger.Contains(_clientId)) return;
            var picks = _ledger.PicksOf(_clientId);
            int kit = _caster.Kit.Value;
            if (kit >= 3) return;
            if (picks.TryChoose(kit, option, Rules.PicksUnlocked(_ledger.LevelOf(_clientId))))
                RefreshFromLedger();
        }
    }
}
