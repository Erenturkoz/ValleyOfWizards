using System.Collections.Generic;
using BuyucuArena.Match;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Client-local lobby showcase: one class-tinted Mage per lobby member, standing on an arc in the
    /// half of the overview picture the lobby panel leaves free. Visible only in the Lobby phase.
    /// Plain GameObjects, pooled, never networked. The Spawn trigger is the one-shot "ready" flourish
    /// (the player controller has no Use_Item state).
    /// </summary>
    public sealed class LobbyShowcase : MonoBehaviour
    {
        private const int MaxMages = 8;
        private static readonly int SpawnTrigger = Animator.StringToHash("Spawn");

        [SerializeField] private GameObject magePrefab;
        [SerializeField] private Material[] classMaterials = new Material[3];
        [SerializeField] private Vector3 center = new Vector3(0f, 0f, 0f);
        [SerializeField, Tooltip("Metres to the left (negative) or right of the camera's view centre.")]
        private float lateralOffset = -15f;
        [SerializeField] private float arcRadius = 4.5f;
        [SerializeField] private float stepDegrees = 14f;

        private sealed class Slot
        {
            public GameObject Root;
            public Animator Animator;
            public Renderer[] Tinted;
            public int Kit = -1;
        }

        private readonly List<Slot> _pool = new(MaxMages);
        private readonly Dictionary<int, bool> _ready = new();
        private readonly HashSet<int> _seen = new();
        private readonly List<int> _stale = new(MaxMages);
        private MatchDirector _watched;
        private Camera _camera;
        private int _active;
        private bool _shown;

        private void OnEnable()
        {
            MatchDirector.EntriesChanged += Refresh;
            MatchDirector.PhaseChanged += Refresh;
        }

        private void OnDisable()
        {
            MatchDirector.EntriesChanged -= Refresh;
            MatchDirector.PhaseChanged -= Refresh;
            Hide();
        }

        private void LateUpdate()
        {
            var director = MatchDirector.Instance;
            if (director != _watched)
            {
                _watched = director;
                Refresh();
            }
            if (_shown) Place();
        }

        private void Refresh()
        {
            var director = MatchDirector.Instance;
            if (magePrefab == null || director == null || !director.IsClientStarted ||
                director.Phase.Value != MatchPhase.Lobby)
            {
                Hide();
                return;
            }

            _shown = true;
            _seen.Clear();
            int count = Mathf.Min(director.LobbyEntries.Count, MaxMages);
            for (int i = 0; i < count; i++)
            {
                var entry = director.LobbyEntries[i];
                var slot = SlotAt(i);
                slot.Root.SetActive(true);
                Tint(slot, entry.Kit);
                _seen.Add(entry.ClientId);
                if (entry.Ready && _ready.TryGetValue(entry.ClientId, out bool wasReady) && !wasReady &&
                    slot.Animator != null)
                    slot.Animator.SetTrigger(SpawnTrigger);
                _ready[entry.ClientId] = entry.Ready;
            }

            for (int i = count; i < _pool.Count; i++)
                if (_pool[i].Root.activeSelf) _pool[i].Root.SetActive(false);
            _active = count;

            _stale.Clear();
            foreach (var pair in _ready)
                if (!_seen.Contains(pair.Key)) _stale.Add(pair.Key);
            foreach (int id in _stale) _ready.Remove(id);
            Place();
        }

        private void Hide()
        {
            _shown = false;
            _active = 0;
            _ready.Clear();
            foreach (var slot in _pool)
                if (slot.Root != null && slot.Root.activeSelf) slot.Root.SetActive(false);
        }

        private Slot SlotAt(int index)
        {
            while (_pool.Count <= index)
            {
                var root = Instantiate(magePrefab, transform);
                root.name = "LobbyMage" + _pool.Count;
                root.SetActive(false);
                var animator = root.GetComponentInChildren<Animator>();
                if (animator != null) animator.applyRootMotion = false;
                _pool.Add(new Slot { Root = root, Animator = animator, Tinted = FindTinted(root) });
            }
            return _pool[index];
        }

        private Renderer[] FindTinted(GameObject root)
        {
            var found = new List<Renderer>();
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (IsClassMaterial(r.sharedMaterial)) found.Add(r);
            return found.ToArray();
        }

        private bool IsClassMaterial(Material material)
        {
            if (material == null) return false;
            for (int i = 0; i < classMaterials.Length; i++)
                if (classMaterials[i] == material) return true;
            return false;
        }

        private void Tint(Slot slot, int kit)
        {
            if (slot.Kit == kit) return;
            slot.Kit = kit;
            if (kit < 0 || kit >= classMaterials.Length || classMaterials[kit] == null) return;
            foreach (var r in slot.Tinted) r.sharedMaterial = classMaterials[kit];
        }

        private void Place()
        {
            if (_camera == null) _camera = Camera.main;
            Vector3 forward = Vector3.forward;
            if (_camera != null)
            {
                forward = _camera.transform.forward;
                forward.y = 0f;
                forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            }
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Quaternion facing = Quaternion.LookRotation(-forward, Vector3.up);
            Vector3 origin = center + right * lateralOffset;

            for (int i = 0; i < _active; i++)
            {
                Vector2 s = LobbyShowcaseLayout.Slot(i, _active, arcRadius, stepDegrees);
                _pool[i].Root.transform.SetPositionAndRotation(origin + right * s.x - forward * s.y, facing);
            }
        }
    }
}
