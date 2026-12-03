using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Common;
using BuyucuArena.Elements;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(NetworkPlayerMotor), typeof(PlayerCombat))]
    public sealed class PlayerStatus : NetworkBehaviour
    {
        [SerializeField] private ElementCatalog catalog;
        public readonly SyncVar<StatusKind> Active = new();
        private const StatusKind Locks = StatusKind.Frozen | StatusKind.Stunned;
        private readonly List<PeriodicHit> _periodicHits = new(5);
        private StatusSet _statuses;
        private NetworkPlayerMotor _motor;
        private PlayerCombat _combat;

        public bool IsControlLocked => IsServerStarted
            ? _statuses != null && _statuses.IsControlLocked
            : (Active.Value & Locks) != 0;
        internal ElementCatalog Catalog => catalog;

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
            StatusKind before = _statuses.Active;
            _periodicHits.Clear();
            _statuses.Tick(TimeManager.LocalTick, _periodicHits);
            PublishAndClearRemoved(before);
        }

        private void OnServerTick()
        {
            if (!IsServerStarted || _combat == null) return;
            for (int i = 0; i < _periodicHits.Count; i++)
            {
                var pulse = _periodicHits[i];
                if (Owner == null || pulse.ApplierClientId == Owner.ClientId) continue;
                _combat.ServerApplyHit(HitInfo.Periodic(pulse.ApplierClientId, pulse.Damage, pulse.Kind));
                if (this == null || !IsServerStarted || _combat == null || !_combat.CanReceiveServerHit) break;
            }
            _periodicHits.Clear();
        }

        [Server]
        public bool ServerTryApply(StatusKind kind, int applier)
        {
            if (_statuses == null || _combat == null || !_combat.CanReceiveServerHit ||
                Owner == null || applier == Owner.ClientId) return false;
            uint tick = TimeManager.LocalTick;
            if (!_statuses.TryApply(kind, applier, tick)) return false;
            Active.Value = _statuses.Active;
            float seconds = _statuses.RemainingTicks(kind, tick) * (float)TimeManager.TickDelta;
            if (_motor != null)
            {
                if ((kind & Locks) != 0) _motor.ServerSetControlLock(seconds);
                if (kind == StatusKind.Chilled) _motor.ServerSetSlow(seconds, 0.7f);
            }
            return true;
        }

        [Server]
        public void ServerRemove(StatusKind kind)
        {
            if (_statuses == null) return;
            StatusKind before = _statuses.Active;
            _statuses.Remove(kind, TimeManager.LocalTick);
            PublishAndClearRemoved(before);
        }

        [Server]
        public int ApplierOf(StatusKind kind) => _statuses?.ApplierOf(kind) ?? HitInfo.NoAttacker;

        private void PublishAndClearRemoved(StatusKind before)
        {
            StatusKind after = _statuses.Active;
            Active.Value = after;
            if (_motor == null) return;
            if ((before & Locks) != 0 && (after & Locks) == 0) _motor.ServerClearControlLock();
            if ((before & StatusKind.Chilled) != 0 && (after & StatusKind.Chilled) == 0)
                _motor.ServerSetSlow(0f, 1f);
        }
    }
}
