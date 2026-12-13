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
        private readonly SyncVar<SkillTreeState> _treeState = new();
        public event Action TreeChanged;
        public event Action<byte, byte> LevelChangedClient;
        private byte _clientLevel;
        public SkillTreeState TreeState => _treeState.Value;
        public BuyucuArena.Spells.SkillTreeAsset Tree => _caster != null ? _caster.Tree : null;
        public int UnspentPoints => SkillTreeRules.UnspentPoints(TreeState, Level.Value);
        internal BuyucuArena.Spells.SkillCooldownState ServerCooldowns => _ledger?.CooldownsOf(_clientId);

        private ProgressionRules _rules;
        private ProgressionLedger _ledger;
        private int _clientId;
        private PlayerCaster _caster;
        private PlayerCombat _combat;

        private ProgressionRules Rules => _rules ??= settings.BuildRules();
        public LevelStats Stats => Rules.StatsFor(PowerLevel.Value);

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
            Level.OnChange += OnLevelChanged;
            _treeState.OnChange += OnTreeChanged;
        }

        public override void OnStopNetwork()
        {
            Level.OnChange -= OnLevelChanged;
            _treeState.OnChange -= OnTreeChanged;
            _ledger = null;
            base.OnStopNetwork();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // Spawn payload is already applied; initial OnChange follows OnStartClient.
            _clientLevel = Level.Value;
        }

        private void OnLevelChanged(byte previous, byte next, bool asServer)
        {
            if (!asServer)
            {
                byte before = _clientLevel;
                _clientLevel = next;
                if (before != next) LevelChangedClient?.Invoke(before, next);
            }
            NotifyTreeChanged(asServer);
        }

        private void OnTreeChanged(SkillTreeState previous, SkillTreeState next, bool asServer) => NotifyTreeChanged(asServer);

        private void NotifyTreeChanged(bool asServer)
        {
            if (!asServer && IsServerStarted) return;
            TreeChanged?.Invoke();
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
            var tree = _ledger.TreeOf(_clientId);
            _treeState.Value = tree;
        }

        [ServerRpc]
        public void RequestTake(byte node, byte option) => Handle(node, option, false);

        [ServerRpc]
        public void RequestRelease(byte node) => Handle(node, 0, true);

        private void Handle(byte node, byte option, bool release)
        {
            // Death is intentionally not a rejection condition.
            if (_ledger == null || _caster == null || _combat == null || !_combat.ServerMatchLive ||
                Owner == null || Owner.ClientId != _clientId || !_ledger.Contains(_clientId)) return;
            var state = _ledger.TreeOf(_clientId);
            if (SkillTreeAuthority.Handle(Tree, _caster.Kit.Value, _caster.Kit.Value,
                _ledger.LevelOf(_clientId), ref state, ServerCooldowns, node, option, release))
            {
                _ledger.SetTree(_clientId, state);
                RefreshFromLedger();
                _caster.ServerTreeEdited();
            }
        }
    }
}
