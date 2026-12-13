using System;
using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Movement;
using BuyucuArena.Pickups;
using BuyucuArena.Spells;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Player
{
    public sealed class PlayerDash : NetworkBehaviour
    {
        public static event Action<PlayerDash, byte, Vector3, Vector3> DashStarted;
        public static event Action<PlayerDash, Vector3, float> DashSlammed;

        private PlayerCaster _caster;
        private SpellLoadout _loadout;
        private PlayerCombat _combat;
        private PlayerProgression _progression;
        private DashTrailSpacing _trail;
        private Collider[] _hits = new Collider[64];
        private readonly RaycastHit[] _floorHits = new RaycastHit[64];
        private readonly HashSet<PlayerCombat> _victims = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            DashStarted = null;
            DashSlammed = null;
        }

        private void Awake()
        {
            _caster = GetComponent<PlayerCaster>();
            _loadout = GetComponent<SpellLoadout>();
            _combat = GetComponent<PlayerCombat>();
            _progression = GetComponent<PlayerProgression>();
        }

        // Resolve on demand, after spawn callbacks. Do not cache kit 0 in OnStartNetwork:
        // Kit can be assigned in OnStartServer, and host client callbacks have prev == next.
        public DashDefinition Definition(out byte kit)
        {
            kit = _caster != null ? _caster.Kit.Value : (byte)0;
            var kits = _loadout != null ? _loadout.Kits : null;
            if (kits == null || kits.Length == 0) return null;
            if (kit >= kits.Length || kits[kit] == null) kit = 0;
            return kits[kit] != null ? kits[kit].Dash : null;
        }

        internal void LocalStarted(byte kit, Vector3 from, Vector3 to) =>
            DashStarted?.Invoke(this, kit, from, to);

        // Called exclusively from the motor's ticked, non-replayed replicate.
        internal void ServerStep(DashDefinition definition, byte kit, Vector3 from, Vector3 to,
            bool started, bool active, bool completed)
        {
            if (!IsServerStarted || _combat == null || _combat.Health.Value <= 0) return;
            if (started)
            {
                _trail = default;
                RpcStarted(kit, from, to);
                if (definition.TrailZone != null && _combat.ServerMatchLive) AddTrail(definition, from);
            }
            // Zones only age while a match is being played, so nothing may be left behind outside it.
            if (!_combat.ServerMatchLive) return;
            if (active && definition.TrailZone != null && definition.TrailSpacing > 0f)
            {
                Vector3 segment = to - from;
                float distance = segment.magnitude;
                _trail.Travel(distance);
                while (_trail.TryNext(definition.TrailSpacing, out float behind))
                    AddTrail(definition, distance > 0f ? to - segment * Mathf.Clamp01(behind / distance) : to);
            }
            if (completed && definition.SlamRadius > 0f) Slam(definition, to);
        }

        private void AddTrail(DashDefinition definition, Vector3 point)
        {
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 0.01f, Vector3.down,
                _floorHits, 3.01f, SpellWorld.PlayerHitMask, QueryTriggerInteraction.Ignore);
            if (count == _floorHits.Length) return; // Unknown nearest surface: fail closed.
            float nearest = float.PositiveInfinity;
            Vector3 floor = default;
            for (int i = 0; i < count; i++)
            {
                var hit = _floorHits[i];
                if (!SpellWorld.IsGround(hit.collider) || hit.normal.y <= 0f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                floor = hit.point;
            }
            if (float.IsFinite(nearest)) ZoneWorld.Instance?.ServerAdd(definition.TrailZone.Kind, floor, Owner.ClientId);
        }

        private void Slam(DashDefinition definition, Vector3 point)
        {
            int count;
            while (true)
            {
                count = Physics.OverlapSphereNonAlloc(point, definition.SlamRadius, _hits,
                    SpellWorld.PlayerHitMask, QueryTriggerInteraction.Ignore);
                if (count < _hits.Length) break;
                Array.Resize(ref _hits, checked(_hits.Length * 2));
            }
            _victims.Clear();
            for (int i = 0; i < count; i++)
            {
                var collider = _hits[i];
                _hits[i] = null;
                var victim = collider.GetComponentInParent<PlayerCombat>();
                if (victim != null && victim != _combat) _victims.Add(victim);
                var crate = collider.GetComponentInParent<BreakableCrate>();
                if (crate != null) crate.ServerBreak(Owner.ClientId);
            }
            foreach (var victim in _victims)
            {
                if (victim == null || !victim.CanReceiveServerHit) continue;
                var bonuses = _progression != null ? _progression.Bonuses : Progression.TreeBonuses.None;
                victim.ServerApplyHit(new HitInfo(Owner.ClientId,
                    Progression.ProgressionRules.ScaleDamage(definition.SlamDamage, bonuses.Damage),
                    KnockbackMath.Pull(point, victim.transform.position, definition.SlamKnockback * bonuses.Knockback, 12f),
                    0, definition.SlamElement, SpellTags.None, StatusKind.None, 0, false));
            }
            _victims.Clear();
            RpcSlammed(point, definition.SlamRadius);
        }

        [ObserversRpc(ExcludeOwner = true)]
        private void RpcStarted(byte kit, Vector3 from, Vector3 to) => DashStarted?.Invoke(this, kit, from, to);

        [ObserversRpc]
        private void RpcSlammed(Vector3 point, float radius) => DashSlammed?.Invoke(this, point, radius);
    }
}
