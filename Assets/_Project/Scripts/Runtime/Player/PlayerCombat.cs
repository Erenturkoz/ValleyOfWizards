using System;
using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Networking;
using BuyucuArena.Spells;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(NetworkPlayerMotor))]
    public sealed class PlayerCombat : NetworkBehaviour
    {
        [SerializeField] private CombatSettings settings;

        public readonly SyncVar<int> Health = new();
        public readonly SyncVar<int> MaxHealth = new();
        public readonly SyncVar<int> Stocks = new();
        public readonly SyncVar<bool> IsProtected = new();
        public event Action<HitInfo, DamageResult> OnHitClient;

        private Combat.Health _health;
        private NetworkPlayerMotor _motor;
        private PlayerSpawner _spawner;
        private int _spawnStocks;
        private PlayerStatus _status;
        private PlayerProgression _progression;
        private readonly Collider[] _reactionHits = new Collider[32];
        private readonly PlayerCombat[] _reactionVictims = new PlayerCombat[32];

        internal bool CanReceiveServerHit => IsServerStarted && _health != null &&
            !_health.IsDead && !_health.IsInvulnerable(TimeManager.LocalTick);

        /// <summary>Called by the server spawner before Spawn, so initial SyncVars are ready for observers.</summary>
        public void PrepareServerSpawn(PlayerSpawner spawner, int stocks, int maxHealth)
        {
            _spawner = spawner;
            _spawnStocks = stocks;
            _progression = GetComponent<PlayerProgression>();
            _health = new Combat.Health(maxHealth);
            Health.Value = _health.Current;
            MaxHealth.Value = _health.Max;
            Stocks.Value = stocks;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _motor = GetComponent<NetworkPlayerMotor>();
            _status = GetComponent<PlayerStatus>();
            _progression = GetComponent<PlayerProgression>();
            _health ??= new Combat.Health(_progression != null ? _progression.Stats.MaxHealth : 150);
            Health.Value = _health.Current;
            MaxHealth.Value = _health.Max;
            Stocks.Value = _spawnStocks;
            ServerStartSpawnProtection();
            TimeManager.OnTick += OnServerTick;
        }

        public override void OnStopServer()
        {
            if (TimeManager != null) TimeManager.OnTick -= OnServerTick;
            _health = null;
            base.OnStopServer();
        }

        [Server]
        public void ServerStartSpawnProtection()
        {
            if (_health == null || TimeManager == null) return;
            uint now = TimeManager.LocalTick;
            uint ticks = (uint)Math.Ceiling(Math.Max(0f, settings.SpawnProtectionSeconds) / TimeManager.TickDelta);
            _health.SetInvulnerableUntil(now + ticks);
            IsProtected.Value = _health.IsInvulnerable(now);
        }

        private void OnServerTick()
        {
            if (IsServerStarted && _health != null && IsProtected.Value && !_health.IsInvulnerable(TimeManager.LocalTick))
                IsProtected.Value = false;
        }

        internal void RefreshProgression()
        {
            if (_progression == null) return;
            _progression.RefreshFromLedger();
            if (_health == null || _health.IsDead) return;
            int maximum = _progression.Stats.MaxHealth;
            if (_health.Max != maximum) _health.SetMax(maximum);
            if (MaxHealth.Value != _health.Max) MaxHealth.Value = _health.Max;
            if (Health.Value != _health.Current) Health.Value = _health.Current;
        }

        [Server]
        public DamageResult ServerApplyHit(HitInfo hit)
        {
            // 1. Reject self hits and unavailable/protected targets.
            if (!CanReceiveServerHit || Owner == null || hit.AttackerClientId == Owner.ClientId)
                return DamageResult.Ignored;

            int victimId = Owner.ClientId;
            int damage = hit.Damage;
            Vector3 knockback = hit.IsPeriodic ? Vector3.zero : hit.Knockback;
            byte reactionId = hit.ReactionId;
            // 2. Resolve and consume at most one status reaction.
            bool reacted = TryApplyStatusReaction(hit, victimId, ref damage, ref knockback,
                out ReactionRule reaction, out StatusKind appliedStatus);
            if (reacted) reactionId = reaction.Id;

            // 3. Apply damage and record attribution.
            if (damage > 0 && hit.AttackerClientId >= 0 && _spawner != null)
                damage = Math.Max(1, (int)Math.Round(damage *
                    _spawner.ServerDamageMultiplierOf(hit.AttackerClientId), MidpointRounding.AwayFromZero));
            int healthBefore = _health.Current;
            DamageResult result = _health.ApplyDamage(damage, TimeManager.LocalTick);
            int damageDealt = healthBefore - _health.Current;
            Health.Value = _health.Current;
            if (result != DamageResult.Ignored && hit.AttackerClientId >= 0 && _spawner != null)
            {
                _spawner.ServerRecordDamage(victimId, hit.AttackerClientId);
                _spawner.ServerAwardDamageXp(hit.AttackerClientId, damageDealt);
            }
            if (_motor != null && !hit.IsPeriodic) _motor.ServerApplyKnockback(knockback);
            // 4. Apply the spell status only without a reaction. Periodic source metadata never applies.
            if (!reacted && !hit.IsPeriodic && _status != null &&
                _status.ServerTryApply(hit.AppliesStatus, hit.AttackerClientId))
                appliedStatus = hit.AppliesStatus;

            // 5. Publish the actual outcome, then finish secondary hits and death handling.
            // Send primitive fields because HitInfo is immutable.
            RpcHit(hit.AttackerClientId, damage, knockback, hit.SpellId,
                hit.Element, hit.Tags, appliedStatus, reactionId, hit.IsPeriodic, result);
            if (reacted)
            {
                if (_spawner != null)
                {
                    _spawner.ServerAwardReactionXp(hit.AttackerClientId);
                    _spawner.ServerNotifyReaction(reactionId, transform.position, hit.AttackerClientId, victimId);
                }
                ApplyReactionArea(reaction, hit.AttackerClientId, hit.SpellId);
            }
            if (result == DamageResult.Killed && _spawner != null)
                _spawner.ServerHandleDeath(this, new HitInfo(hit.AttackerClientId, damage, knockback,
                    hit.SpellId, hit.Element, hit.Tags, appliedStatus, reactionId, hit.IsPeriodic));
            return result;
        }

        private bool TryApplyStatusReaction(HitInfo hit, int victimId, ref int damage,
            ref Vector3 knockback, out ReactionRule reaction, out StatusKind appliedStatus)
        {
            reaction = default;
            appliedStatus = StatusKind.None;
            if (hit.IsPeriodic || hit.ReactionId != 0 || _status == null || _status.Catalog == null)
                return false;
            // A reaction whose result is a lock the target can't take (locked or immune) does not fire;
            // the hit falls through to the next rule or the spell's own status.
            StatusKind blocked = _status.ServerCanApplyLock ? StatusKind.None : LockKinds(_status.Catalog);
            if (!ReactionResolver.TryResolveStatus(_status.Catalog.ReactionRules, _status.ServerActive,
                    hit.Element, hit.Tags, blocked, out reaction))
                return false;

            damage += reaction.BonusDamage;
            if (reaction.KnockbackStrength > 0f)
                // Catalog strength is the resulting impulse (Shatter: 14), not a bonus of 14.
                knockback = hit.Knockback.normalized * reaction.KnockbackStrength;
            // Credit each consumed flag before removing it. Rejected result locks do not undo reactions.
            for (int i = 0; i < _status.Catalog.StatusRules.Count; i++)
            {
                var rule = _status.Catalog.StatusRules[i];
                if ((reaction.ConsumesStatus & rule.Kind) == 0) continue;
                int applier = _status.ApplierOf(rule.Kind);
                if (applier != hit.AttackerClientId && _spawner != null)
                    _spawner.ServerRecordConsumedStatus(victimId, applier);
            }
            _status.ServerRemove(reaction.ConsumesStatus);
            if (_status.ServerTryApply(reaction.ResultStatus, hit.AttackerClientId))
                appliedStatus = reaction.ResultStatus;
            return true;
        }

        private static StatusKind LockKinds(ElementCatalog catalog)
        {
            StatusKind kinds = StatusKind.None;
            for (int i = 0; i < catalog.StatusRules.Count; i++)
                if (catalog.StatusRules[i].LocksControl)
                    kinds |= catalog.StatusRules[i].Kind;
            return kinds;
        }

        private void ApplyReactionArea(ReactionRule reaction, int triggerer, byte spellId)
        {
            if (reaction.AreaRadius <= 0f) return;
            int count = Physics.OverlapSphereNonAlloc(transform.position, reaction.AreaRadius,
                _reactionHits, SpellWorld.PlayerHitMask, QueryTriggerInteraction.Ignore);
            int victims = 0;
            for (int i = 0; i < count; i++)
            {
                var collider = _reactionHits[i];
                _reactionHits[i] = null;
                if (collider == null) continue;
                var target = collider.GetComponentInParent<PlayerCombat>();
                if (target == null || target == this || !target.IsServerStarted ||
                    target.Owner == null || target.Owner.ClientId == triggerer) continue;
                bool duplicate = false;
                for (int j = 0; j < victims; j++)
                    if (_reactionVictims[j] == target) { duplicate = true; break; }
                if (!duplicate) _reactionVictims[victims++] = target;
            }
            for (int i = 0; i < victims; i++)
            {
                var target = _reactionVictims[i];
                _reactionVictims[i] = null;
                if (target == null || !target.IsServerStarted) continue;
                // A nonzero reaction ID prevents recursion; secondary hits are not periodic.
                target.ServerApplyHit(new HitInfo(triggerer, reaction.AreaDamage, Vector3.zero,
                    spellId, ElementKind.None, SpellTags.None, reaction.AreaStatus, reaction.Id, false));
            }
        }

        [ObserversRpc]
        private void RpcHit(int attackerClientId, int damage, Vector3 knockback, byte spellId,
            ElementKind element, SpellTags tags, StatusKind appliesStatus, byte reactionId,
            bool isPeriodic, DamageResult result)
        {
            OnHitClient?.Invoke(new HitInfo(attackerClientId, damage, knockback, spellId,
                element, tags, appliesStatus, reactionId, isPeriodic), result);
        }
    }
}
