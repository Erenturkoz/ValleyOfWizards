using System;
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
        [SerializeField] private GameObject[] points;
        public static PickupWorld Instance { get; private set; }
        public readonly SyncVar<int> AvailableMask = new();
        public readonly SyncVar<int> IntactMask = new();
        public readonly SyncList<PotionDropSnapshot> Drops = new();
        public static event Action<int, PotionKind, Vector3, bool> PotionShown;
        public static event Action<int> PotionHidden;
        public static event Action<PotionKind, Vector3, int> PotionTaken;
        public static event Action<int, Vector3> CrateBroken;
        public static event Action<int, Vector3> CrateRestored;

        private PickupRules _rules;
        private PlayerSpawner _spawner;
        private readonly PlayerCombat[] _players = new PlayerCombat[10];
        private readonly PlayerCombat[] _candidates = new PlayerCombat[10];
        private readonly float[] _distances = new float[10];
        private readonly Collider[] _occupants = new Collider[256];
        private readonly GameObject[] _dropVisuals = new GameObject[PickupRules.CrateCount];
        private MaterialPropertyBlock _tint;
        private bool _clientReady;
        private int _knownPoints, _shownPoints, _knownCrates, _shownCrates, _shownDrops;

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
            _tint = new MaterialPropertyBlock();
            Drops.Collection.Capacity = PickupRules.CrateCount;
            // Prewarm every possible drop; no instantiation or material allocation in the tick.
            for (int i = 0; i < _dropVisuals.Length; i++)
            {
                var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                visual.name = $"PotionDrop_{i}";
                visual.transform.SetParent(transform, false);
                visual.transform.localScale = Vector3.one * 0.3f;
                var collider = visual.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                visual.SetActive(false);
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
            _knownPoints = _shownPoints = _knownCrates = _shownCrates = _shownDrops = 0;
            _clientReady = true;
            // Sync callbacks may have happened before startup. Replay the complete snapshot.
            for (int i = 0; i < PickupRules.PointCount; i++) SetPoint(i, (AvailableMask.Value & (1 << i)) != 0);
            for (int i = 0; i < PickupRules.CrateCount; i++) SetCrate(i, (IntactMask.Value & (1 << i)) != 0);
            for (int i = 0; i < Drops.Count; i++) ShowDrop(Drops[i]);
        }
        public override void OnStopClient()
        {
            _clientReady = false;
            for (int i = 0; i < PickupRules.PointCount; i++) SetPoint(i, false);
            for (int i = 0; i < PickupRules.CrateCount; i++) HideDrop(i);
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

        private void OnPointsChanged(int previous, int next, bool asServer)
        {
            if (asServer || !_clientReady) return;
            for (int i = 0; i < PickupRules.PointCount; i++)
                if (((previous ^ next) & (1 << i)) != 0) SetPoint(i, (next & (1 << i)) != 0);
        }
        private void OnCratesChanged(int previous, int next, bool asServer)
        {
            if (asServer || !_clientReady) return;
            for (int i = 0; i < PickupRules.CrateCount; i++)
                if (((previous ^ next) & (1 << i)) != 0) SetCrate(i, (next & (1 << i)) != 0);
        }
        private void OnDropsChanged(SyncListOperation operation, int index,
            PotionDropSnapshot previous, PotionDropSnapshot next, bool asServer)
        {
            if (asServer || !_clientReady) return;
            if (operation == SyncListOperation.Add || operation == SyncListOperation.Insert) ShowDrop(next);
            else if (operation == SyncListOperation.RemoveAt) HideDrop(previous.CrateIndex);
            else if (operation == SyncListOperation.Clear)
                for (int i = 0; i < PickupRules.CrateCount; i++) HideDrop(i);
        }
        private void SetPoint(int index, bool shown)
        {
            points[index].SetActive(shown);
            int bit = 1 << index;
            if ((_knownPoints & bit) != 0 && ((_shownPoints & bit) != 0) == shown) return;
            _knownPoints |= bit;
            if (shown) _shownPoints |= bit;
            else _shownPoints &= ~bit;
            if (shown)
            {
                Tint(points[index], PickupRules.PointKind(index));
                PotionShown?.Invoke(index, PickupRules.PointKind(index), PickupLayout.Point(index), false);
            }
            else PotionHidden?.Invoke(index);
        }
        private void SetCrate(int index, bool intact)
        {
            // A host's delayed client callback must never restore a server-broken collider.
            crates[index].SetIntact(IsServerStarted ? (IntactMask.Value & (1 << index)) != 0 : intact);
            int bit = 1 << index;
            if ((_knownCrates & bit) != 0 && ((_shownCrates & bit) != 0) == intact) return;
            _knownCrates |= bit;
            if (intact) _shownCrates |= bit;
            else _shownCrates &= ~bit;
            if (intact) CrateRestored?.Invoke(index, PickupLayout.Crates[index]);
            else CrateBroken?.Invoke(index, PickupLayout.Crates[index]);
        }
        private void ShowDrop(PotionDropSnapshot drop)
        {
            int bit = 1 << drop.CrateIndex;
            if ((_shownDrops & bit) != 0) return;
            _shownDrops |= bit;
            var visual = _dropVisuals[drop.CrateIndex];
            visual.transform.position = drop.Position + Vector3.up * 0.35f;
            Tint(visual, drop.Kind);
            visual.SetActive(true);
            PotionShown?.Invoke(PickupRules.PointCount + drop.CrateIndex, drop.Kind, drop.Position, true);
        }
        private void HideDrop(int index)
        {
            _dropVisuals[index].SetActive(false);
            int bit = 1 << index;
            if ((_shownDrops & bit) == 0) return;
            _shownDrops &= ~bit;
            PotionHidden?.Invoke(PickupRules.PointCount + index);
        }
        private void Tint(GameObject visual, PotionKind kind)
        {
            _tint.SetColor("_BaseColor", kind == PotionKind.Health ? Color.red : Color.blue);
            visual.GetComponent<Renderer>().SetPropertyBlock(_tint);
        }
        [ObserversRpc]
        private void RpcPotionTaken(PotionKind kind, Vector3 position, int clientId) =>
            PotionTaken?.Invoke(kind, position, clientId);
    }
}
