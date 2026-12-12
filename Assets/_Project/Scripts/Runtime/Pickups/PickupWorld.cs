using System;
using System.Collections.Generic;
using BuyucuArena.Feedback;
using BuyucuArena.Match;
using BuyucuArena.Networking;
using BuyucuArena.Player;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Pickups
{
    // Mutable public fields allow FishNet to generate the snapshot serializer.
    public struct PotionDropSnapshot
    {
        public int CrateIndex;
        public PotionKind Kind;
        public Vector3 Position;
    }

    public sealed class PickupWorld : NetworkBehaviour
    {
        [SerializeField] private BreakableCrate[] crates;
        [SerializeField] private PotionVisual[] points;
        [SerializeField] private PotionVisual dropPrefab;
        public static PickupWorld Instance { get; private set; }
        public readonly SyncVar<int> AvailableMask = new();
        // Send rate 0: a returning crate's collider must not wait for the default send interval.
        public readonly SyncVar<int> IntactMask = new(new SyncTypeSettings(0f));
        public readonly SyncList<PotionDropSnapshot> Drops = new();
        public static event Action<int, PotionKind, Vector3, bool> PotionShown;
        public static event Action<int> PotionHidden;
        public static event Action<PotionKind, Vector3, int> PotionTaken;
        // The bool is false while a late joiner replays the initial snapshot: no burst or sound for old events.
        public static event Action<int, Vector3, bool> CrateBroken;
        public static event Action<int, Vector3, bool> CrateRestored;

        private PickupRules _rules;
        private PlayerSpawner _spawner;
        private readonly PlayerCombat[] _players = new PlayerCombat[10];
        private readonly PlayerCombat[] _candidates = new PlayerCombat[10];
        private readonly float[] _distances = new float[10];
        private readonly Collider[] _occupants = new Collider[256];
        private readonly PotionVisual[] _dropVisuals = new PotionVisual[PickupRules.CrateCount];
        private readonly PickupViewSync _sync = new();
        private readonly List<PickupChange> _changes = new(32);
        private bool _clientReady, _replaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            PotionShown = null; PotionHidden = null; PotionTaken = null;
            CrateBroken = null; CrateRestored = null;
        }

        private void Awake()
        {
            _spawner = GetComponent<PlayerSpawner>();
            Drops.Collection.Capacity = PickupRules.CrateCount;
            for (int i = 0; i < points.Length; i++) points[i].SetKind(PickupRules.PointKind(i));
            // Prewarm every possible drop; no instantiation in the tick.
            for (int i = 0; i < _dropVisuals.Length; i++)
            {
                var visual = Instantiate(dropPrefab, transform);
                visual.name = $"PotionDrop_{i}";
                visual.SetSmall(true);
                visual.gameObject.SetActive(false);
                _dropVisuals[i] = visual;
            }
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            Instance = this;
            AvailableMask.OnChange += OnPointsChanged;
            IntactMask.OnChange += OnCratesChanged;
            Drops.OnChange += OnDropsChanged;
        }
        public override void OnStartServer()
        {
            base.OnStartServer();
            _rules = new PickupRules(TimeManager.TickDelta);
            ServerResetAll();
            TimeManager.OnTick += OnServerTick;
        }
        public override void OnStartClient()
        {
            base.OnStartClient();
            _sync.Reset();
            _clientReady = true;
            // Sync callbacks may have happened before startup. Replay the complete snapshot, marked as not live.
            _replaying = true;
            ApplyClientState();
            _replaying = false;
        }
        public override void OnStopClient()
        {
            _clientReady = false;
            _sync.Reset();
            for (int i = 0; i < points.Length; i++) points[i].gameObject.SetActive(false);
            for (int i = 0; i < _dropVisuals.Length; i++) _dropVisuals[i].gameObject.SetActive(false);
            base.OnStopClient();
        }
        public override void OnStopServer()
        {
            if (TimeManager != null) TimeManager.OnTick -= OnServerTick;
            _rules = null;
            Array.Clear(_players, 0, _players.Length);
            Array.Clear(_candidates, 0, _candidates.Length);
            base.OnStopServer();
        }
        public override void OnStopNetwork()
        {
            AvailableMask.OnChange -= OnPointsChanged;
            IntactMask.OnChange -= OnCratesChanged;
            Drops.OnChange -= OnDropsChanged;
            if (Instance == this) Instance = null;
            base.OnStopNetwork();
        }

        public BreakableCrate CrateAt(int index) => crates[index];

        private bool Playing => IsServerStarted && _rules != null &&
            MatchDirector.Instance != null && MatchDirector.Instance.Phase.Value == MatchPhase.Playing;

        [Server]
        public void ServerResetAll()
        {
            if (_rules == null) return;
            _rules.Reset();
            Drops.Clear();
            PublishMasks();
        }
        [Server]
        public void ServerBreakCrate(int index, int attackerClientId)
        {
            if (!Playing || !_rules.BreakCrate(index, TimeManager.LocalTick)) return;
            // Disable collision immediately, including on a dedicated server.
            PublishMasks();
            _spawner.ServerAwardCrateXp(attackerClientId);
            if (!PickupRules.ShouldDrop(UnityEngine.Random.value)) return;
            _rules.AddDrop(index, TimeManager.LocalTick);
            Drops.Add(new PotionDropSnapshot
            {
                CrateIndex = index,
                Kind = UnityEngine.Random.value < 0.5f ? PotionKind.Health : PotionKind.Energy,
                Position = PickupLayout.Crates[index]
            });
        }

        private void PublishMasks()
        {
            int previous = IntactMask.Value;
            AvailableMask.Value = _rules.AvailableMask;
            IntactMask.Value = _rules.IntactMask;
            for (int i = 0; i < crates.Length; i++)
                if (((previous ^ _rules.IntactMask) & (1 << i)) != 0)
                    crates[i].SetIntact((_rules.IntactMask & (1 << i)) != 0);
        }

        private void OnServerTick()
        {
            if (!Playing) return;
            uint tick = TimeManager.LocalTick;
            int blocked = 0;
            for (int i = 0; i < crates.Length; i++)
            {
                if ((_rules.IntactMask & (1 << i)) != 0) continue;
                int hits = Physics.OverlapBoxNonAlloc(PickupLayout.Crates[i] + Vector3.up * 0.6f,
                    Vector3.one * 0.6f, _occupants, Quaternion.identity,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore);
                // Saturation must delay a return, never create a collider inside a player.
                if (hits == _occupants.Length) blocked |= 1 << i;
                for (int j = 0; j < hits; j++)
                {
                    var combat = _occupants[j].GetComponentInParent<PlayerCombat>();
                    if (combat != null && combat.Health.Value > 0) blocked |= 1 << i;
                    _occupants[j] = null;
                }
            }
            _rules.Tick(tick, blocked);
            for (int i = Drops.Count - 1; i >= 0; i--)
                if ((_rules.DropMask & (1 << Drops[i].CrateIndex)) == 0) Drops.RemoveAt(i);
            int playerCount = _spawner.ServerCopyLivingPlayers(_players);
            for (int i = 0; i < PickupRules.PointCount; i++)
            {
                if ((_rules.AvailableMask & (1 << i)) == 0) continue;
                PotionKind kind = PickupRules.PointKind(i);
                Vector3 position = PickupLayout.Point(i);
                if (TryGive(kind, position, false, playerCount, out int clientId))
                {
                    _rules.TakePoint(i, tick);
                    RpcPotionTaken(kind, position, clientId);
                }
            }
            for (int i = Drops.Count - 1; i >= 0; i--)
            {
                var drop = Drops[i];
                if (!TryGive(drop.Kind, drop.Position, true, playerCount, out int clientId)) continue;
                _rules.TakeDrop(drop.CrateIndex);
                Drops.RemoveAt(i);
                RpcPotionTaken(drop.Kind, drop.Position, clientId);
            }
            PublishMasks();
            Array.Clear(_players, 0, playerCount);
        }

        private bool TryGive(PotionKind kind, Vector3 position, bool small, int playerCount, out int clientId)
        {
            int count = 0;
            for (int i = 0; i < playerCount; i++)
            {
                var player = _players[i];
                float distance = (player.transform.position - position).sqrMagnitude;
                if (distance > PickupLayout.PickupRadius * PickupLayout.PickupRadius) continue;
                int insert = count;
                while (insert > 0 && (distance < _distances[insert - 1] ||
                    (distance == _distances[insert - 1] && player.Owner.ClientId < _candidates[insert - 1].Owner.ClientId)))
                {
                    _candidates[insert] = _candidates[insert - 1];
                    _distances[insert] = _distances[insert - 1];
                    insert--;
                }
                _candidates[insert] = player;
                _distances[insert] = distance;
                count++;
            }
            clientId = -1;
            for (int i = 0; i < count; i++)
            {
                var player = _candidates[i];
                bool gained = kind == PotionKind.Health
                    ? player.ServerHeal(small ? PickupRules.SmallHealthAmount : PickupRules.HealthAmount)
                    : player.TryGetComponent<PlayerCaster>(out var caster) &&
                      caster.ServerAddEnergy(small ? PickupRules.SmallEnergyAmount : PickupRules.EnergyAmount);
                if (!gained) continue;
                clientId = player.Owner.ClientId;
                break;
            }
            Array.Clear(_candidates, 0, count);
            return clientId >= 0;
        }

        private void OnPointsChanged(int previous, int next, bool asServer) { if (!asServer) ApplyClientState(); }
        private void OnCratesChanged(int previous, int next, bool asServer) { if (!asServer) ApplyClientState(); }
        private void OnDropsChanged(SyncListOperation operation, int index,
            PotionDropSnapshot previous, PotionDropSnapshot next, bool asServer) { if (!asServer) ApplyClientState(); }

        // A host's callbacks carry unreliable previous values and indices, so every change
        // reconciles the current masks and drop list against what is shown.
        private void ApplyClientState()
        {
            if (!_clientReady) return;
            _changes.Clear();
            _sync.Sync(AvailableMask.Value, IntactMask.Value, Drops, !_replaying, _changes);
            // Colliders follow the server's current mask, never a delayed callback's older one.
            int intact = IntactMask.Value;
            for (int i = 0; i < crates.Length; i++) crates[i].SetIntact((intact & (1 << i)) != 0);
            for (int i = 0; i < _changes.Count; i++)
            {
                var change = _changes[i];
                switch (change.Kind)
                {
                    case PickupChangeKind.PointShown:
                        points[change.Index].gameObject.SetActive(true);
                        PotionShown?.Invoke(change.Index, change.Potion, change.Position, false);
                        break;
                    case PickupChangeKind.PointHidden:
                        points[change.Index].gameObject.SetActive(false);
                        PotionHidden?.Invoke(change.Index);
                        break;
                    case PickupChangeKind.CrateRestored:
                        CrateRestored?.Invoke(change.Index, change.Position, change.Live);
                        break;
                    case PickupChangeKind.CrateBroken:
                        CrateBroken?.Invoke(change.Index, change.Position, change.Live);
                        break;
                    case PickupChangeKind.DropShown:
                        var visual = _dropVisuals[change.Index];
                        visual.transform.position = change.Position;
                        visual.SetKind(change.Potion);
                        visual.gameObject.SetActive(true);
                        PotionShown?.Invoke(PickupRules.PointCount + change.Index, change.Potion, change.Position, true);
                        break;
                    case PickupChangeKind.DropHidden:
                        _dropVisuals[change.Index].gameObject.SetActive(false);
                        PotionHidden?.Invoke(PickupRules.PointCount + change.Index);
                        break;
                }
            }
        }
        [ObserversRpc]
        private void RpcPotionTaken(PotionKind kind, Vector3 position, int clientId) =>
            PotionTaken?.Invoke(kind, position, clientId);
    }
}
