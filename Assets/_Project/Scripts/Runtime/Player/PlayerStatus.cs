using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Common;
using BuyucuArena.Elements;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(PlayerCombat))]
    public sealed class PlayerStatus : NetworkBehaviour
    {
        [SerializeField] private ElementCatalog catalog;
        public readonly SyncVar<StatusKind> Active = new();
        private readonly List<PeriodicHit> _periodicHits = new(5);
        private StatusSet _statuses;
        private NetworkPlayerMotor _motor;
        private PlayerCombat _combat;

        public bool IsControlLocked => IsServerStarted
            ? _statuses != null && _statuses.IsControlLocked
            : catalog != null && catalog.LocksControl(Active.Value);
        internal ElementCatalog Catalog => catalog;
        internal float ServerMoveMultiplier => _statuses?.MoveMultiplier ?? 1f;
        /// <summary>Server's authoritative mask (the SyncVar mirrors it for clients).</summary>
        internal StatusKind ServerActive => _statuses?.Active ?? StatusKind.None;
        internal bool ServerCanApplyLock => _statuses != null && _statuses.CanApplyLock(TimeManager.LocalTick);

        public override void OnStartServer()
        {
            base.OnStartServer();
            _motor = GetComponent<NetworkPlayerMotor>();
            _combat = GetComponent<PlayerCombat>();
            Active.Value = StatusKind.None;
            if (catalog == null)
            {
                Debug.LogError("[PlayerStatus] Missing element catalog; statuses disabled.", this);
                return;
            }
            float delta = (float)TimeManager.TickDelta;
            catalog.BuildRules(delta);
            _statuses = new StatusSet(catalog.StatusRules,
                (uint)TickMath.SecondsToTicks(catalog.ControlImmunitySeconds, delta));
            // Every player's expiry runs before any OnTick handler (including SpellWorld).
            // Pulses are deferred to OnTick so they also see all players' updated masks.
            TimeManager.OnPreTick += OnServerPreTick;
            TimeManager.OnTick += OnServerTick;
        }

        public override void OnStopServer()
        {
            if (TimeManager != null)
            {
                TimeManager.OnPreTick -= OnServerPreTick;
                TimeManager.OnTick -= OnServerTick;
            }
            _periodicHits.Clear();
            _statuses = null;
            base.OnStopServer();
        }

        private void OnServerPreTick()
        {
            if (!IsServerStarted || _statuses == null) return;
            bool wasLocked = _statuses.IsControlLocked;
            _periodicHits.Clear();
            _statuses.Tick(TimeManager.LocalTick, _periodicHits);
            PublishMovementEffects(wasLocked);
        }

        private void OnServerTick()
        {
            if (!IsServerStarted || _combat == null) return;
            for (int i = 0; i < _periodicHits.Count; i++)
            {
                var pulse = _periodicHits[i];
                if (!_combat.IsTrainingDummy && (Owner == null || pulse.ApplierClientId == Owner.ClientId)) continue;
                _combat.ServerApplyHit(HitInfo.Periodic(pulse.ApplierClientId, pulse.Damage, pulse.Kind));
                if (this == null || !IsServerStarted || _combat == null || !_combat.CanReceiveServerHit) break;
            }
            _periodicHits.Clear();
        }

        [Server]
        public bool ServerTryApply(StatusKind kind, int applier)
        {
            if (_statuses == null || _combat == null || !_combat.CanReceiveServerHit ||
                (!_combat.IsTrainingDummy && (Owner == null || applier == Owner.ClientId))) return false;
            uint tick = TimeManager.LocalTick;
            bool wasLocked = _statuses.IsControlLocked;
            bool applied = _statuses.TryApply(kind, applier, tick);
            PublishMovementEffects(wasLocked);
            return applied;
        }

        [Server]
        public void ServerRemove(StatusKind kind)
        {
            if (_statuses == null) return;
            bool wasLocked = _statuses.IsControlLocked;
            _statuses.Remove(kind, TimeManager.LocalTick);
            // A status consumed by a reaction this tick must not still pulse later in the tick.
            // (Expiry is different: StatusSet emits the final due hit on the expiry tick.)
            for (int i = _periodicHits.Count - 1; i >= 0; i--)
                if ((_periodicHits[i].Kind & kind) != 0)
                    _periodicHits.RemoveAt(i);
            PublishMovementEffects(wasLocked);
        }

        [Server]
        internal void ServerResetDummyStatuses()
        {
            if (_combat == null || !_combat.IsTrainingDummy || catalog == null) return;
            // Clear immunity as well as statuses and queued periodic damage for the new life.
            _statuses = new StatusSet(catalog.StatusRules,
                (uint)TickMath.SecondsToTicks(catalog.ControlImmunitySeconds, (float)TimeManager.TickDelta));
            _periodicHits.Clear();
            Active.Value = StatusKind.None;
        }

        [Server]
        public int ApplierOf(StatusKind kind) => _statuses?.ApplierOf(kind) ?? HitInfo.NoAttacker;

        // Runs every PreTick as well as on each change: re-syncing the motor every tick keeps its
        // input-driven countdown from drifting away from StatusSet. Do not "optimise" it away.
        private void PublishMovementEffects(bool wasLocked)
        {
            Active.Value = _statuses.Active;
            if (_motor == null) return;
            float multiplier = _statuses.MoveMultiplier;
            uint slowTicks = 0;
            uint lockTicks = 0;
            uint tick = TimeManager.LocalTick;
            for (int i = 0; i < catalog.StatusRules.Count; i++)
            {
                var rule = catalog.StatusRules[i];
                if (!_statuses.Has(rule.Kind)) continue;
                uint remaining = _statuses.RemainingTicks(rule.Kind, tick);
                // Equal-strength slows last until the last matching status expires.
                if (multiplier < 1f && rule.MoveMultiplier == multiplier && remaining > slowTicks)
                    slowTicks = remaining;
                if (rule.LocksControl && remaining > lockTicks) lockTicks = remaining;
            }
            float delta = (float)TimeManager.TickDelta;
            _motor.ServerSetSlow(slowTicks * delta, multiplier);
            if (_statuses.IsControlLocked)
                _motor.ServerSetControlLock(lockTicks * delta);
            else if (wasLocked)
                _motor.ServerClearControlLock();
        }
    }
}
