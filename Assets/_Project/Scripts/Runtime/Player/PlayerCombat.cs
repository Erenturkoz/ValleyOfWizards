using System;
using BuyucuArena.Combat;
using BuyucuArena.Elements;
using BuyucuArena.Networking;
using BuyucuArena.Spells;
using BuyucuArena.Training;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    public sealed class PlayerCombat : NetworkBehaviour
    {
        [SerializeField] private CombatSettings settings;

        public readonly SyncVar<int> Health = new();
        public readonly SyncVar<int> MaxHealth = new();
        public readonly SyncVar<int> Stocks = new();
        public readonly SyncVar<bool> IsProtected = new();
        public event Action<HitInfo, DamageResult> OnHitClient;

        private bool? _isTrainingDummy;
        public bool IsTrainingDummy => _isTrainingDummy ??= GetComponent<TrainingDummy>() != null;
        private TrainingDummy _dummy;
        private bool GrantsHitXp => _dummy == null || _dummy.GrantsXp;
        private Combat.Health _health;
        private NetworkPlayerMotor _motor;
        private PlayerSpawner _spawner;
        private int _spawnStocks;
        private PlayerStatus _status;
        private PlayerProgression _progression;
        private int _baseMaxHealth;
        private readonly VolleyReactionHistory _volleyReactions = new();
        private readonly Collider[] _reactionHits = new Collider[32];
        private readonly PlayerCombat[] _reactionVictims = new PlayerCombat[32];

        internal bool ServerMatchLive => _spawner != null && _spawner.ServerMatchLive;

        internal bool CanReceiveServerHit => IsServerStarted && ServerMatchLive && _health != null &&
            !_health.IsDead && !_health.IsInvulnerable(TimeManager.LocalTick);

        /// <summary>Called by the server spawner before Spawn, so initial SyncVars are ready for observers.</summary>
        public void PrepareServerSpawn(PlayerSpawner spawner, int stocks, int maxHealth)
        {
            _spawner = spawner;
            _spawnStocks = stocks;
            _progression = GetComponent<PlayerProgression>();
            _baseMaxHealth = _progression != null ? _progression.Stats.MaxHealth : maxHealth;
            _health = new Combat.Health(maxHealth);
            Health.Value = _health.Current;
            MaxHealth.Value = _health.Max;
            Stocks.Value = stocks;
        }

        private Transform _lifeVisualRoot;
        private Collider[] _lifeColliders;
        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _lifeVisualRoot = NetworkObject.GetGraphicalObject();
            if (_lifeVisualRoot == null) _lifeVisualRoot = transform.Find("Graphics");
            _lifeColliders = GetComponentsInChildren<Collider>();
            Health.OnChange += OnLifeHealthChanged;
        }
        public override void OnStartClient()
        {
            base.OnStartClient();
            SetLifeVisible(Health.Value > 0);
        }
        public override void OnStopNetwork()
        {
            Health.OnChange -= OnLifeHealthChanged;
            base.OnStopNetwork();
        }
        private void OnLifeHealthChanged(int previous, int next, bool asServer)
        {
            SetLifeVisible(next > 0);
        }
        private void SetLifeVisible(bool visible)
        {
            if (IsTrainingDummy) return;
            // The object remains only as a progression endpoint until respawn/lobby cleanup.
            // Includes inactive FX, lights and effects enabled later by level/status callbacks.
            if (_lifeVisualRoot != null) _lifeVisualRoot.gameObject.SetActive(visible);
            foreach (var collider in _lifeColliders) if (collider != null) collider.enabled = visible;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _dummy = GetComponent<TrainingDummy>();
            _motor = GetComponent<NetworkPlayerMotor>();
            _status = GetComponent<PlayerStatus>();
            _progression = GetComponent<PlayerProgression>();
            _health ??= new Combat.Health(_progression != null ? _progression.MaxHealth : 150);
            _baseMaxHealth = _progression != null ? _progression.Stats.MaxHealth : _health.Max;
            Health.Value = _health.Current;
            MaxHealth.Value = _health.Max;
            Stocks.Value = _spawnStocks;
            if (_dummy == null) ServerStartSpawnProtection();
            TimeManager.OnTick += OnServerTick;
        }

        public override void OnStopServer()
        {
            if (TimeManager != null) TimeManager.OnTick -= OnServerTick;
            _health = null;
            _volleyReactions.Clear();
            base.OnStopServer();
        }

        [Server]
        public void ServerStartSpawnProtection()
        {
            if (IsTrainingDummy || _health == null || TimeManager == null) return;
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
            if (IsTrainingDummy || _progression == null) return;
            var before = _progression.TreeState;
            _progression.RefreshFromLedger();
            var after = _progression.TreeState;
            if (before.Taken != after.Taken || before.OptionBits != after.OptionBits)
                GetComponent<PlayerCaster>()?.ServerTreeEdited();
            if (_health == null) return;
            int baseMaximum = _progression.Stats.MaxHealth;
            // Only level-derived growth heals, including a simultaneous tree change.
            if (baseMaximum > _baseMaxHealth)
                _health.SetMax(_health.Max + baseMaximum - _baseMaxHealth);
            _baseMaxHealth = baseMaximum;
            _health.SetMaxWithoutHealing(_progression.MaxHealth);
            if (MaxHealth.Value != _health.Max) MaxHealth.Value = _health.Max;
            if (Health.Value != _health.Current) Health.Value = _health.Current;
        }

        [Server]
        public bool ServerHeal(int amount)
        {
            if (!ServerMatchLive || IsTrainingDummy || _health == null || _health.Heal(amount) == 0)
                return false;
            Health.Value = _health.Current;
            return true;
        }

        [Server]
        public DamageResult ServerApplyHit(HitInfo hit)
        {
            // 1. Reject self hits and unavailable/protected targets.
            if (!CanReceiveServerHit || (!IsTrainingDummy &&
                (Owner == null || hit.AttackerClientId == Owner.ClientId)))
                return DamageResult.Ignored;

            int victimId = IsTrainingDummy ? HitInfo.NoAttacker : Owner.ClientId;
            int damage = hit.Damage;
            Vector3 knockback = hit.IsPeriodic ? Vector3.zero : hit.Knockback;
            byte reactionId = hit.ReactionId;
            // 2. Resolve and consume at most one status reaction.
            bool reacted = TryApplyStatusReaction(hit, victimId, ref damage, ref knockback,
                out ReactionRule reaction, out StatusKind appliedStatus);
            if (reacted) reactionId = reaction.Id;

            // 3. Apply damage and record attribution.
            if (damage > 0 && hit.AttackerClientId >= 0 && _spawner != null)
                damage = Progression.ProgressionRules.ScaleDamage(damage,
                    _spawner.ServerDamageMultiplierOf(hit.AttackerClientId));
            int healthBefore = _health.Current;
            DamageResult result = _health.ApplyDamage(damage, TimeManager.LocalTick);
            int damageDealt = healthBefore - _health.Current;
            Health.Value = _health.Current;
            if (result != DamageResult.Ignored && hit.AttackerClientId >= 0 && _spawner != null)
            {
                if (!IsTrainingDummy)
                {
                    _spawner.ServerRecordDamage(victimId, hit.AttackerClientId);
                    if (damageDealt > 0)
                        _spawner.ServerRecordDamageDealt(hit.AttackerClientId, damageDealt);
                }
                // A lethal hit on a player awards damage XP after the kill, so the bounty uses the killer's pre-hit level.
                // Periodic ticks (burning, zones) give no damage XP: they made damage-over-time kits level far too fast.
                if (GrantsHitXp && !hit.IsPeriodic && (result != DamageResult.Killed || _dummy != null))
                    _spawner.ServerAwardDamageXp(hit.AttackerClientId, damageDealt);
            }
            if (damageDealt > 0 && _dummy != null) _dummy.RecordDamage();
            if (!hit.IsPeriodic)
            {
                knockback *= _progression != null ? _progression.Bonuses.KnockbackTaken : 1f;
                if (_dummy != null) _dummy.ApplyKnockback(knockback);
                else if (_motor != null) _motor.ServerApplyKnockback(knockback);
            }
            // 4. Apply the spell status only without a reaction. Periodic source metadata never applies.
            if (!reacted && !hit.IsPeriodic && _status != null &&
                _status.ServerTryApply(hit.AppliesStatus, hit.AttackerClientId))
                appliedStatus = hit.AppliesStatus;

            // 5. Publish the actual outcome, then finish secondary hits and death handling.
            // Send primitive fields because HitInfo is immutable. Dummies reset in place, so their
            // lethal hit must not trigger the player's client-only death stand-in effect.
            RpcHit(hit.AttackerClientId, damage, knockback, hit.SpellId,
                hit.Element, hit.Tags, appliedStatus, reactionId, hit.IsPeriodic,
                IsTrainingDummy && result == DamageResult.Killed ? DamageResult.Damaged : result);
            if (reacted)
            {
                if (_spawner != null)
                {
                    // Dummy rewards are damage + kill only; observers still see reactions.
                    if (!IsTrainingDummy) _spawner.ServerAwardReactionXp(hit.AttackerClientId);
                    _spawner.ServerNotifyReaction(reactionId, transform.position, hit.AttackerClientId, victimId);
                }
                ApplyReactionArea(reaction, hit.AttackerClientId, hit.SpellId, hit.VolleyId);
            }
            if (result == DamageResult.Killed)
            {
                if (_dummy != null)
                {
                    if (_dummy.GrantsXp && _spawner != null)
                        _spawner.ServerAwardKillXp(hit.AttackerClientId,
                            _spawner.ServerLevelOf(hit.AttackerClientId));
                    _dummy.ResetAfterKill();
                }
                else if (_spawner != null)
                {
                    var spawner = _spawner;
                    spawner.ServerHandleDeath(this, new HitInfo(hit.AttackerClientId, damage, knockback,
                        hit.SpellId, hit.Element, hit.Tags, appliedStatus, reactionId, hit.IsPeriodic, hit.VolleyId));
                    if (hit.AttackerClientId >= 0 && !hit.IsPeriodic)
                        spawner.ServerAwardDamageXp(hit.AttackerClientId, damageDealt);
                }
            }
            return result;
        }

        private bool TryApplyStatusReaction(HitInfo hit, int victimId, ref int damage,
            ref Vector3 knockback, out ReactionRule reaction, out StatusKind appliedStatus)
        {
            reaction = default;
            appliedStatus = StatusKind.None;
            if (hit.IsPeriodic || hit.ReactionId != 0 || _volleyReactions.Contains(hit.VolleyId) || _status == null || _status.Catalog == null)
                return false;
            // A reaction whose result is a lock the target can't take (locked or immune) does not fire;
            // the hit falls through to the next rule or the spell's own status.
            StatusKind blocked = _status.ServerCanApplyLock ? StatusKind.None : LockKinds(_status.Catalog);
            if (!ReactionResolver.TryResolveStatus(_status.Catalog.ReactionRules, _status.ServerActive,
                    hit.Element, hit.Tags, blocked, out reaction))
                return false;

            _volleyReactions.Record(hit.VolleyId);
            damage += Progression.ProgressionRules.ScaleDamage(reaction.BonusDamage,
                _spawner != null ? _spawner.ServerTreeBonusesOf(hit.AttackerClientId).ReactionDamage : 1f);
            if (reaction.KnockbackStrength > 0f)
                // Catalog strength is the resulting impulse (Shatter), not an added bonus.
                knockback = hit.Knockback.normalized * reaction.KnockbackStrength *
                    (_spawner != null ? _spawner.ServerTreeBonusesOf(hit.AttackerClientId).Knockback : 1f);
            // Credit each consumed flag before removing it. Rejected result locks do not undo reactions.
            for (int i = 0; i < _status.Catalog.StatusRules.Count; i++)
            {
                var rule = _status.Catalog.StatusRules[i];
                if ((reaction.ConsumesStatus & rule.Kind) == 0) continue;
                int applier = _status.ApplierOf(rule.Kind);
                if (!IsTrainingDummy && applier != hit.AttackerClientId && _spawner != null)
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

        private void ApplyReactionArea(ReactionRule reaction, int triggerer, byte spellId, ulong volleyId)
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
                    (!target.IsTrainingDummy && (target.Owner == null || target.Owner.ClientId == triggerer))) continue;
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
                target.ServerApplyHit(new HitInfo(triggerer, Progression.ProgressionRules.ScaleDamage(reaction.AreaDamage,
                    _spawner != null ? _spawner.ServerTreeBonusesOf(triggerer).ReactionDamage : 1f), Vector3.zero,
                    spellId, ElementKind.None, SpellTags.None, reaction.AreaStatus, reaction.Id, false, volleyId));
            }
        }

        [Server]
        internal void ServerResetDummyHealth()
        {
            if (!IsTrainingDummy) return;
            _health = new Combat.Health(TrainingDummy.MaximumHealth);
            Health.Value = _health.Current;
            MaxHealth.Value = _health.Max;
            IsProtected.Value = false;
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
