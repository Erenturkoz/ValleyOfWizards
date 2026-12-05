using System;
using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Match;
using BuyucuArena.Networking;
using BuyucuArena.Player;
using BuyucuArena.Spells;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Elements
{
    // Public fields are required by FishNet's generated serializer.
    public struct ZoneSnapshot
    {
        public int Id;
        public byte Kind;
        public Vector3 Center;
        public float Radius;
    }

    /// <summary>Server-owned ground zones, with snapshots for current and late-joining observers.</summary>
    public sealed class ZoneWorld : NetworkBehaviour
    {
        [SerializeField] private ElementCatalog catalog;
        [SerializeField] private PlayerSpawner spawner;
        public static ZoneWorld Instance { get; private set; }
        public readonly SyncList<ZoneSnapshot> Zones = new();
        public event Action ClientCleared;

        private ZoneSet _zones;
        private readonly List<ZonePulse> _pulses = new(32);
        private readonly List<int> _expired = new(32);
        private readonly Collider[] _overlaps = new Collider[32];
        private readonly PlayerCombat[] _victims = new PlayerCombat[32];
        private int _maxPulsesPerZone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            Instance = this;
        }

        public override void OnStopNetwork()
        {
            if (Instance == this) Instance = null;
            base.OnStopNetwork();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (catalog == null)
                throw new InvalidOperationException("[ZoneWorld] Missing element catalog.");
            catalog.BuildRules((float)TimeManager.TickDelta);
            _zones = new ZoneSet(catalog.ZoneRules);
            _maxPulsesPerZone = 0;
            for (int i = 0; i < catalog.ZoneRules.Count; i++)
            {
                var rule = catalog.ZoneRules[i];
                if (rule.PeriodTicks > 0)
                    _maxPulsesPerZone = Math.Max(_maxPulsesPerZone,
                        checked((int)(rule.DurationTicks / rule.PeriodTicks)));
            }
            Zones.Clear();
            TimeManager.OnPreTick += OnServerPreTick;
        }

        public override void OnStopServer()
        {
            if (TimeManager != null) TimeManager.OnPreTick -= OnServerPreTick;
            _zones = null;
            _pulses.Clear();
            _expired.Clear();
            Array.Clear(_overlaps, 0, _overlaps.Length);
            Array.Clear(_victims, 0, _victims.Length);
            Zones.Clear();
            base.OnStopServer();
        }

        [Server]
        public void ServerClearAll()
        {
            _zones = new ZoneSet(catalog.ZoneRules);
            _pulses.Clear();
            _expired.Clear();
            Array.Clear(_overlaps, 0, _overlaps.Length);
            Array.Clear(_victims, 0, _victims.Length);
            Zones.Clear();
            RpcClearAll();
        }

        [ObserversRpc]
        private void RpcClearAll() => ClientCleared?.Invoke();

        [Server]
        public void ServerAdd(byte kind, Vector3 center, int owner)
        {
            if (_zones == null) return;
            // Reserve even a full lifetime's catch-up pulses outside the tick handler.
            // The maximum includes upgrade rules, so upgrades need no extra capacity.
            int count = Zones.Count + 1;
            int pulseCapacity = checked(count * _maxPulsesPerZone);
            if (_pulses.Capacity < pulseCapacity) _pulses.Capacity = pulseCapacity;
            if (_expired.Capacity < count) _expired.Capacity = count;
            int id = _zones.Add(kind, center, owner, TimeManager.LocalTick);
            if (id >= 0 && _zones.TryGet(id, out var state))
                Zones.Add(Snapshot(state));
        }

        [Server]
        public bool ServerTryReact(Vector3 point, ElementKind element, SpellTags tags, int triggerer)
        {
            if (_zones == null) return false;
            // Preserve catalog priority across zone kinds, then choose the newest matching
            // zone at this XZ point. One detonation upgrades at most one zone.
            for (int i = 0; i < catalog.ReactionRules.Count; i++)
            {
                var candidate = catalog.ReactionRules[i];
                if (candidate.Target != ReactionTarget.Zone ||
                    !ReactionResolver.TryResolveZone(catalog.ReactionRules,
                        candidate.RequiredZoneKind, element, tags, out var rule) ||
                    rule.Id != candidate.Id ||
                    !_zones.TryFindAt(point, rule.RequiredZoneKind, out int id)) continue;

                _zones.Upgrade(id, rule.ResultZoneKind, triggerer,
                    rule.ZoneRadiusMultiplier, TimeManager.LocalTick);
                if (!_zones.TryGet(id, out var state) || state.Kind != rule.ResultZoneKind ||
                    state.Owner != triggerer) return false;
                int index = SnapshotIndex(id);
                if (index >= 0) Zones[index] = Snapshot(state);
                // Use the same scene-owned notification route as PlayerCombat.
                if (spawner != null)
                {
                    spawner.ServerAwardReactionXp(triggerer);
                    spawner.ServerNotifyReaction(rule.Id, state.Center, triggerer, -1);
                }
                return true;
            }
            return false;
        }

        private void OnServerPreTick()
        {
            if (!IsServerStarted || _zones == null || MatchDirector.Instance == null ||
                MatchDirector.Instance.Phase.Value != MatchPhase.Playing) return;
            _pulses.Clear();
            _expired.Clear();
            _zones.Tick(TimeManager.LocalTick, _pulses, _expired);
            // Only Tick's expired output removes snapshots. TryGet may hide an end-tick
            // zone before Tick has emitted its final pulse, so it is not an expiry signal.
            for (int i = 0; i < _expired.Count; i++)
            {
                int index = SnapshotIndex(_expired[i]);
                if (index >= 0) Zones.RemoveAt(index);
            }
            // Apply here, including final pulses, before SpellWorld.OnTick can upgrade
            // zones. Each pulse retains the owner/damage captured at this PreTick.
            for (int i = 0; i < _pulses.Count; i++)
                ApplyPulse(_pulses[i]);
            _pulses.Clear();
            _expired.Clear();
        }

        private void ApplyPulse(ZonePulse pulse)
        {
            int count = Physics.OverlapSphereNonAlloc(pulse.Center, pulse.Radius,
                _overlaps, SpellWorld.PlayerHitMask, QueryTriggerInteraction.Ignore);
            int victims = 0;
            for (int i = 0; i < count; i++)
            {
                var collider = _overlaps[i];
                _overlaps[i] = null;
                if (collider == null) continue;
                var target = collider.GetComponentInParent<PlayerCombat>();
                if (target == null || !target.CanReceiveServerHit || target.Owner == null ||
                    target.Owner.ClientId == pulse.Owner) continue;
                bool duplicate = false;
                for (int j = 0; j < victims; j++)
                    if (_victims[j] == target) { duplicate = true; break; }
                if (!duplicate) _victims[victims++] = target;
            }
            for (int i = 0; i < victims; i++)
            {
                var target = _victims[i];
                _victims[i] = null;
                if (target == null || !target.CanReceiveServerHit) continue;
                var result = target.ServerApplyHit(HitInfo.Periodic(
                    pulse.Owner, pulse.Damage, pulse.AppliesStatus));
                // Lethal damage can despawn the target synchronously. The status method
                // also rejects dead/protected targets and never needs an owner object.
                if (result == DamageResult.Killed || target == null || !target.CanReceiveServerHit) continue;
                var status = target.GetComponent<PlayerStatus>();
                if (status != null) status.ServerTryApply(pulse.AppliesStatus, pulse.Owner);
            }
        }

        private int SnapshotIndex(int id)
        {
            for (int i = 0; i < Zones.Count; i++)
                if (Zones[i].Id == id) return i;
            return -1;
        }

        private static ZoneSnapshot Snapshot(ZoneState state) => new ZoneSnapshot
        {
            Id = state.Id, Kind = state.Kind, Center = state.Center, Radius = state.Radius
        };
    }
}
