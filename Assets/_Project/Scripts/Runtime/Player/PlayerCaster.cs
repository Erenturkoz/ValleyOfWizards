using System;
using System.Collections.Generic;
using FishNet.Connection;
using BuyucuArena.Match;
using BuyucuArena.Movement;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using FishNet.Utility.Template;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(SpellLoadout))]
    [RequireComponent(typeof(PlayerStatus))]
    public sealed class PlayerCaster : TickNetworkBehaviour
    {
        public const int FixedSlotCount = 6;
        [SerializeField] private SpellCatalog catalog;
        [SerializeField] private ProgressionSettings progressionSettings;
        public readonly SyncVar<byte> Kit = new();

        public struct CastData : IReplicateData
        {
            public byte Mask;
            public byte Sequence;
            public byte Kit;
            public ulong Taken;
            public ulong Options;
            public Vector3 Aim;
            public static CastData Create(byte mask, byte kit, SkillTreeState tree, Vector3 aim, byte sequence) =>
                mask == 0 ? default : new CastData
                {
                    Mask = mask, Kit = kit, Taken = tree.Taken, Options = tree.OptionBits,
                    Aim = aim, Sequence = sequence
                };
            private uint _tick;
            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }
        public struct CooldownData : IReconcileData
        {
            public SkillCooldownState.Snapshot Cooldowns;
            public float Energy;
            public SkillTreeState Tree;
            public byte Kit;
            public byte Level;
            public byte Power;
            private uint _tick;
            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerCombat _combat;
        private NetworkPlayerMotor _motor;
        private PlayerStatus _status;
        private PlayerProgression _progression;
        private SpellKit[] _kits;
        private ProgressionRules _rules;
        private byte? _pendingInitialKit;
        private byte _sequence;
        private bool _configured;
        // State updates travel unreliably, so a forced snapshot is repeated for a few ticks.
        private const byte ForcedReconcileRepeats = 3;
        private byte _forcedReconcilesLeft;
        private uint _ticksSinceForcedReconcile;
        private readonly HashSet<NetworkConnection> _cooldownRecipients = new();
        private readonly SpellDefinition[] _spells = new SpellDefinition[FixedSlotCount];
        private readonly ResolvedSpell[] _resolved = new ResolvedSpell[FixedSlotCount];
        private static PlayerCaster _localAimCaster;
        private readonly GroundAimHold[] _aimHolds =
            { new(), new(), new(), new(), new(), new() };
        private readonly SpellDefinition[] _heldSpells = new SpellDefinition[FixedSlotCount];
        private readonly uint[] _heldInputVersions = new uint[FixedSlotCount];
        private readonly bool[] _groundCastQueued = new bool[FixedSlotCount];
        private readonly bool[] _groundPressQueued = new bool[FixedSlotCount];
        private readonly Vector3[] _releaseAim = new Vector3[FixedSlotCount];
        private int _escapeConsumedFrame = -1;
        private readonly SkillCooldownState _predictedCooldowns = new();
        private readonly EnergyState _serverEnergy = new();
        private readonly EnergyState _predictedEnergy = new();
        private SkillTreeState _predictedTree;
        private byte _predictedKit;
        private byte _predictedLevel;
        private byte _predictedPower;
        private SkillCooldownState ServerCooldowns => _progression?.ServerCooldowns;
        private SpellKit Definition(int kit) => _kits != null && kit >= 0 && kit < _kits.Length ? _kits[kit] : null;
        public SkillTreeAsset Tree
        {
            get
            {
                var kits = _kits ?? GetComponent<SpellLoadout>()?.Kits;
                int kit = _pendingInitialKit ?? Kit.Value;
                return kits != null && kit < kits.Length ? kits[kit]?.Tree : null;
            }
        }
        private SkillTreeAsset _bonusAsset;
        private SkillTreeState _bonusState;
        private TreeBonuses _cachedBonuses = TreeBonuses.None;
        private TreeBonuses BonusesFor(byte kit, SkillTreeState state)
        {
            var asset = Definition(kit)?.Tree;
            if (asset != _bonusAsset || state.Taken != _bonusState.Taken || state.OptionBits != _bonusState.OptionBits)
            {
                _bonusAsset = asset;
                _bonusState = state;
                _cachedBonuses = asset != null ? asset.BonusesFor(state) : TreeBonuses.None;
            }
            return _cachedBonuses;
        }
        private static void ConfigureEnergy(EnergyState energy, TreeBonuses bonuses) =>
            energy.Configure(EnergyState.DefaultMax + bonuses.MaxEnergy, bonuses.EnergyRegen);
        public Vector3 CastOriginFor(Vector3 aim) => MovementMath.CastOrigin(transform.position, transform.forward, aim);
        public int SlotCount => FixedSlotCount;
        public string KitName => Definition(Kit.Value)?.DisplayName ?? "";
        public SpellDefinition SpellIn(int slot) => slot >= 0 && slot < FixedSlotCount ? _spells[slot] : null;
        public string SlotName(int slot) => SpellIn(slot)?.DisplayName ?? "";
        public bool IsSlotUnlocked(int slot) => _progression != null && SkillTreeRules.SlotUnlocked(slot, _progression.Level.Value);
        public bool SlotUnlocked(int slot) => IsSlotUnlocked(slot);
        public float Energy => IsServerStarted ? _serverEnergy.Current : IsOwner ? _predictedEnergy.Current : 0f;
        public float MaxEnergy => IsServerStarted ? _serverEnergy.Max : IsOwner ? _predictedEnergy.Max : 0f;
        public event Action<int> CastRefusedNoEnergy;
        public bool CanAfford(int slot)
        {
            var spell = SpellIn(slot);
            return (IsServerStarted || IsOwner) && spell != null &&
                (IsServerStarted ? _serverEnergy : _predictedEnergy).CanSpend(spell.EnergyCost);
        }
        public float CooldownRemaining(int slot)
        {
            if (!IsOwner || slot < 0 || slot >= FixedSlotCount) return 0f;
            return (IsServerStarted ? ServerCooldowns : _predictedCooldowns)?.Remaining(slot, SpellIn(slot)?.Id ?? 0) ?? 0f;
        }

        private void Awake() => SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGroundAimOwner() => _localAimCaster = null;
        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _combat = GetComponent<PlayerCombat>();
            _motor = GetComponent<NetworkPlayerMotor>();
            _status = GetComponent<PlayerStatus>();
            _progression = GetComponent<PlayerProgression>();
            _configured = false;
            _serverEnergy.Fill();
            _ticksSinceForcedReconcile = 0;
            _forcedReconcilesLeft = ForcedReconcileRepeats;
            // Spawn initialization; subsequent predicted mutations occur only in replicate/reconcile.
            _predictedEnergy.Fill();
            _kits = GetComponent<SpellLoadout>()?.Kits;
            if (catalog == null || progressionSettings == null || _kits == null || _kits.Length == 0 ||
                _progression == null || _combat == null || _input == null || _aim == null)
            {
                Debug.LogError("[PlayerCaster] Missing catalog, progression settings, kits or player components; casting disabled.", this);
                return;
            }
            _configured = true;
            _input.CastPressed += OnCastPressed;
            _input.CastReleased += OnCastReleased;
            _rules = progressionSettings.BuildRules();
            _progression.TreeChanged += ResolveVisuals;
            _progression.Level.OnChange += OnProgressionChanged;
            _progression.PowerLevel.OnChange += OnProgressionChanged;
            Kit.OnChange += OnProgressionChanged;
            ResolveVisuals();
        }
        public override void OnStartServer()
        {
            base.OnStartServer();
            Kit.Value = Definition(_pendingInitialKit ?? Kit.Value) != null ? _pendingInitialKit ?? Kit.Value : (byte)0;
            _pendingInitialKit = null;
            ConfigureEnergy(_serverEnergy, _progression.Bonuses);
            _serverEnergy.Fill();
            ResolveVisuals();
        }
        public override void OnStartClient()
        {
            base.OnStartClient();
            if (IsOwner) _localAimCaster = this;
            ResolveVisuals(); // Full initial SyncVar snapshot, also for spectators and late joiners.
        }
        public override void OnStopNetwork()
        {
            if (_localAimCaster == this) _localAimCaster = null;
            CancelGroundAim();
            if (_input != null)
            {
                _input.CastPressed -= OnCastPressed;
                _input.CastReleased -= OnCastReleased;
            }
            if (_progression != null)
            {
                _progression.TreeChanged -= ResolveVisuals;
                _progression.Level.OnChange -= OnProgressionChanged;
                _progression.PowerLevel.OnChange -= OnProgressionChanged;
            }
            Kit.OnChange -= OnProgressionChanged;
            _configured = false;
            _forcedReconcilesLeft = 0;
            if (IsOwner) PlayerInputReader.TreeOpen = false;
            base.OnStopNetwork();
        }
        private void OnProgressionChanged(byte previous, byte next, bool asServer) => ResolveVisuals();

        private bool CanPressSlot(int slot)
        {
            var director = MatchDirector.Instance;
            return _configured && IsOwner && isActiveAndEnabled && _input.isActiveAndEnabled &&
                !PlayerInputReader.TreeOpen && !PlayerInputReader.AnyLocalBlock &&
                Cursor.lockState == CursorLockMode.Locked && _combat.Health.Value > 0 &&
                (_status == null || !_status.IsControlLocked) && director != null &&
                director.Phase.Value == MatchPhase.Playing && IsSlotUnlocked(slot) &&
                SpellIn(slot) != null &&
                CooldownRemaining(slot) <= 0f;
        }

        private bool CanAimGround(int slot) => CanPressSlot(slot) &&
            SpellIn(slot).Kind == SpellKind.GroundArea && CanAfford(slot);

        private void OnCastPressed(int slot)
        {
            if (!IsOwner || slot < 0 || slot >= FixedSlotCount) return;
            // Preserve how this press was routed even if the slot changes before the next tick.
            _groundPressQueued[slot] = SpellIn(slot)?.Kind == SpellKind.GroundArea;
            if (CanPressSlot(slot) && !CanAfford(slot))
            {
                // InputReader queues before raising this event. Consume the refused edge now,
                // so regeneration before the next tick cannot turn it into a cast.
                _input.ConsumeCastPressed(slot);
                CastRefusedNoEnergy?.Invoke(slot);
                return;
            }
            if (!CanAimGround(slot)) return;
            _heldSpells[slot] = SpellIn(slot);
            _heldInputVersions[slot] = _input.CastVersion;
            _aimHolds[slot].Press(true, Time.unscaledTimeAsDouble);
        }

        private void OnCastReleased(int slot)
        {
            if (!IsOwner) return;
            ValidateGroundAim();
            if (!_aimHolds[slot].Release()) return;
            // Capture at the input edge, not at the next FishNet tick.
            _releaseAim[slot] = _aim.AimPoint;
            _groundCastQueued[slot] = true;
        }

        private void Update()
        {
            if (IsOwner) ValidateGroundAim();
        }

        private void OnDisable() => CancelGroundAim();

        private void ValidateGroundAim()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TryCancelLocalGroundAim();
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                if (!_aimHolds[slot].IsHolding && !_groundCastQueued[slot]) continue;
                if (CanAimGround(slot) && _heldSpells[slot] == SpellIn(slot) &&
                    _heldInputVersions[slot] == _input.CastVersion) continue;
                _aimHolds[slot].Cancel();
                _groundCastQueued[slot] = false;
            }
        }

        private void CancelGroundAim()
        {
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                _aimHolds[slot].Cancel();
                _groundCastQueued[slot] = false;
            }
        }

        /// <summary>Called before PauseMenu handles Escape; independent of Update ordering.</summary>
        public static bool TryCancelLocalGroundAim()
        {
            var caster = _localAimCaster;
            if (caster == null || !caster.IsOwner) return false;
            if (caster._escapeConsumedFrame == Time.frameCount) return true;
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                if (!caster._aimHolds[slot].IsHolding && !caster._groundCastQueued[slot]) continue;
                caster.CancelGroundAim();
                caster._escapeConsumedFrame = Time.frameCount;
                return true;
            }
            return false;
        }

        public bool TryGetGroundAimPreview(int slot, out SpellDefinition definition, out ResolvedSpell spell, out Vector3 point)
        {
            definition = null;
            spell = default;
            point = default;
            if (!IsOwner || slot < 0 || slot >= FixedSlotCount) return false;
            ValidateGroundAim();
            if (!_aimHolds[slot].PreviewVisible(Time.unscaledTimeAsDouble)) return false;
            definition = SpellIn(slot);
            spell = _resolved[slot];
            point = AimMath.ClampToRange(CastOriginFor(_aim.AimPoint), _aim.AimPoint, spell.Range);
            return true;
        }
        private void ResolveVisuals()
        {
            if (!_configured) return;
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                _spells[slot] = DefinitionFor(Kit.Value, slot, _progression.TreeState, _progression.Level.Value);
                _resolved[slot] = Resolve(Kit.Value, slot, _progression.TreeState,
                    _progression.Level.Value, _progression.PowerLevel.Value);
            }
        }
        private SpellDefinition DefinitionFor(byte kit, int slot, SkillTreeState tree, int level)
        {
            var definition = Definition(kit);
            if (definition == null || !SkillTreeRules.SlotUnlocked(slot, level)) return null;
            byte id = slot == 5 ? definition.UltimateSpellId : definition.Tree != null ? definition.Tree.SpellFor(slot, tree) : (byte)0;
            return catalog != null && catalog.TryGet(id, out var spell) ? spell : null;
        }
        private ResolvedSpell Resolve(byte kit, int slot, SkillTreeState tree, int level, int power)
        {
            var spell = DefinitionFor(kit, slot, tree, level);
            if (spell == null) return default;
            var stats = _rules.StatsFor(power);
            return SpellResolver.Resolve(spell, Definition(kit).Tree?.ModifiersFor(slot, tree),
                stats.CooldownMultiplier, stats.ProjectileSpeedMultiplier, BonusesFor(kit, tree));
        }

        // Called before Spawn; no FishNet guard is valid at that point.
        public void ServerSetInitialKit(byte kit)
        {
            if (!IsServerInitialized) _pendingInitialKit = kit;
            else Kit.Value = Definition(kit) != null ? kit : (byte)0;
        }

        protected override void TimeManager_OnTick()
        {
            if (!_configured) return;
            // Server time advances once per real tick, never once per queued client input.
            if (IsServerStarted)
            {
                ConfigureEnergy(_serverEnergy, _progression.Bonuses);
                ServerCooldowns?.Advance((float)TimeManager.TickDelta);
                _serverEnergy.Advance((float)TimeManager.TickDelta);
            }
            var data = new CastData();
            if (IsOwner && _input != null)
            {
                ValidateGroundAim();
                bool canAct = !PlayerInputReader.TreeOpen && !PlayerInputReader.AnyLocalBlock &&
                    Cursor.lockState == CursorLockMode.Locked && _combat.Health.Value > 0;
                // After a tree edit the SyncVar arrives a few ticks before the matching reconcile. A cast in
                // between would be refused by our own prediction but accepted by the server, so keep the
                // press buffered until both trees agree.
                bool waitForTree = canAct && !IsServerStarted &&
                    (_progression.TreeState.Taken != _predictedTree.Taken ||
                     _progression.TreeState.OptionBits != _predictedTree.OptionBits);
                for (int slot = 0; slot < FixedSlotCount && !waitForTree; slot++)
                {
                    bool pressed = _input.ConsumeCastPressed(slot);
                    _input.ConsumeCastReleased(slot);
                    if (pressed && canAct && !_groundPressQueued[slot] && SpellIn(slot)?.Kind != SpellKind.GroundArea)
                        data.Mask |= (byte)(1 << slot);
                    _groundPressQueued[slot] = false;
                }
                Vector3 castAim = _aim.AimPoint;
                // CastData has one aim point. Retain each release target when several slots release
                // between ticks, and send them individually without changing the network payload.
                if (data.Mask == 0 && canAct && !waitForTree)
                    for (int slot = 0; slot < FixedSlotCount; slot++)
                    {
                        if (!_groundCastQueued[slot]) continue;
                        _groundCastQueued[slot] = false;
                        data.Mask = (byte)(1 << slot);
                        castAim = _releaseAim[slot];
                        break;
                    }
                if (data.Mask != 0)
                {
                    data = CastData.Create(data.Mask, Kit.Value, _progression.TreeState, castAim, _sequence);
                    _sequence += FixedSlotCount;
                }
            }
            Simulate(data);
        }
        protected override void TimeManager_OnPostTick() => CreateReconcile();
        public override void CreateReconcile()
        {
            if (!_configured || !IsServerStarted || ServerCooldowns == null || !Owner.IsValid) return;
            // FishNet 4.7.4 uses Reliable to bypass idle resend suppression, but its
            // PredictionManager still transports state updates as Unreliable. Refresh
            // once per second even at full energy so a lost pickup/final regen snapshot
            // recovers without requiring another cast (or changing predicted state by RPC).
            if (++_ticksSinceForcedReconcile >= TimeManager.TickRate && _forcedReconcilesLeft == 0)
                _forcedReconcilesLeft = ForcedReconcileRepeats;
            bool forceReconcile = _forcedReconcilesLeft > 0;
            // Depends on FishNet 4.7.4 internals: synchronous reconcile serialization/copy.
            // Recheck this observer-reference swap whenever FishNet is upgraded.
            // Forward motor state normally, but never disclose private cooldowns or energy to observers.
            // Swap the collection reference only for this call; do not change observer membership.
            var observers = NetworkObject.Observers;
            _cooldownRecipients.Clear();
            _cooldownRecipients.Add(Owner);
            NetworkObject.Observers = _cooldownRecipients;
            try
            {
                ReconcileCooldowns(new CooldownData { Cooldowns = ServerCooldowns.Capture(), Energy = _serverEnergy.Current,
                    Tree = _progression.TreeState,
                    Kit = Kit.Value, Level = _progression.Level.Value, Power = _progression.PowerLevel.Value },
                    forceReconcile ? Channel.Reliable : Channel.Unreliable);
                if (forceReconcile) _ticksSinceForcedReconcile = 0;
                if (_forcedReconcilesLeft > 0) _forcedReconcilesLeft--;
            }
            finally { NetworkObject.Observers = observers; }
        }

        // Flush after simulation so the snapshot and FishNet's tick refer to the same state.
        internal void ServerTreeEdited()
        {
            ConfigureEnergy(_serverEnergy, _progression.Bonuses);
            _forcedReconcilesLeft = ForcedReconcileRepeats;
        }

        public bool ServerAddEnergy(float amount)
        {
            if (!IsServerStarted || !_configured || _serverEnergy.Add(amount) <= 0f) return false;
            _forcedReconcilesLeft = ForcedReconcileRepeats;
            return true;
        }

        [Replicate]
        private void Simulate(CastData data, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (!_configured || (!IsServerStarted && !IsOwner)) return;
            var cooldowns = IsServerStarted ? ServerCooldowns : _predictedCooldowns;
            var energy = IsServerStarted ? _serverEnergy : _predictedEnergy;
            if (cooldowns == null) return;
            if (!IsServerStarted)
            {
                ConfigureEnergy(energy, BonusesFor(_predictedKit, _predictedTree));
                cooldowns.Advance((float)TimeManager.TickDelta);
                energy.Advance((float)TimeManager.TickDelta);
            }
            // Never extrapolate a press, or execute server side effects during replay.
            if (!state.ContainsCreated() || (IsServerStarted && state.ContainsReplayed())) return;
            var director = MatchDirector.Instance;
            if (director == null || director.Phase.Value != MatchPhase.Playing || _combat.Health.Value <= 0 ||
                (_status != null && _status.IsControlLocked) || !AimMath.IsFinite(data.Aim)) return;
            var tree = IsServerStarted ? _progression.TreeState : _predictedTree;
            byte kit = IsServerStarted ? Kit.Value : _predictedKit;
            int level = IsServerStarted ? _progression.Level.Value : _predictedLevel;
            int power = IsServerStarted ? _progression.PowerLevel.Value : _predictedPower;
            // Old buffered input must not cast a different spell after a tree edit.
            if (data.Kit != kit || data.Taken != tree.Taken || data.Options != tree.OptionBits) return;
            var world = SpellWorld.Instance;
            if (world == null) return;
            for (int slot = 0; slot < FixedSlotCount; slot++)
            {
                if ((data.Mask & (1 << slot)) == 0 || !SkillTreeRules.SlotUnlocked(slot, level)) continue;
                var spell = IsServerStarted ? _resolved[slot] : Resolve(kit, slot, tree, level, power);
                if (spell.SpellId == 0 || cooldowns.Remaining(slot, spell.SpellId) > 0f) continue;
                float tolerance = IsServerStarted ? EnergyState.ServerTolerance : 0f;
                if (!energy.CanSpend(spell.EnergyCost, tolerance)) continue;
                Vector3 origin = CastOriginFor(data.Aim);
                Vector3 castTarget = MovementMath.CastTarget(transform.position, transform.forward,
                    data.Aim, origin, spell.Kind == SpellKind.GroundArea, out Vector3 facing);
                Vector3 aim = AimMath.ClampToRange(origin, castTarget, spell.Range);
                if (!AimMath.TryGetDirection(origin, aim, out _)) continue;
                if (!energy.TrySpend(spell.EnergyCost, tolerance)) continue;
                cooldowns.Record(slot, spell.SpellId, spell.CooldownSeconds);
                // Queue live owner input once; motor replay restores it from its own MoveData history.
                if (IsOwner && state.ContainsTicked() && state.ContainsCreated() && !state.ContainsReplayed())
                    _motor?.QueueCastFacing(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg);
                byte sequence = unchecked((byte)(data.Sequence + slot));
                if (IsOwner && !state.ContainsReplayed() && world.IsClientStarted)
                    world.PlayLocalCast(this, spell, origin, aim, sequence);
                if (IsServerStarted && world.IsServerStarted) world.ServerCast(this, spell, origin, aim, sequence);
            }
        }

        [Reconcile]
        private void ReconcileCooldowns(CooldownData data, Channel channel = Channel.Unreliable)
        {
            _predictedCooldowns.Restore(data.Cooldowns);
            ConfigureEnergy(_predictedEnergy, BonusesFor(data.Kit, data.Tree));
            _predictedEnergy.Restore(data.Energy);
            _predictedTree = data.Tree;
            _predictedKit = data.Kit;
            _predictedLevel = data.Level;
            _predictedPower = data.Power;
        }
    }
}
