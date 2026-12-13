using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.Player;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Client-local lobby showcase: one class-tinted Mage per lobby member, standing on an arc at a fixed
    /// world anchor (<see cref="LobbyShowcaseLayout"/>) which the static lobby overview camera centres on screen between the two card columns. Visible in the Lobby and Countdown phases; they vanish
    /// when Playing begins (real players spawn then).
    /// Plain GameObjects, pooled, never networked. The Spawn trigger is the one-shot "ready" flourish
    /// (the player controller has no Use_Item state).
    /// </summary>
    public sealed class LobbyShowcase : MonoBehaviour
    {
        private const int MaxMages = 8;
        private const float CameraRetrySeconds = 0.5f;
        private static readonly int SpawnTrigger = Animator.StringToHash("Spawn");

        [SerializeField] private GameObject magePrefab;
        [SerializeField] private Material[] classMaterials = new Material[ClassPalette.KitCount];

        private sealed class Slot
        {
            public GameObject Root;
            public Animator Animator;
            public Renderer[] Tinted;
            public int Kit = -1;
            public int ClientId = -1;
        }

        private readonly List<Slot> _pool = new(MaxMages);
        private readonly Dictionary<int, bool> _ready = new();
        private readonly HashSet<int> _seen = new();
        private readonly List<int> _stale = new(MaxMages);
        private MatchDirector _watched;
        private Camera _camera;
        private float _nextCameraLookup;
        private int _active;
        private bool _shown;
        private bool _warnedKit;
        private Vector3 _lastCamPos;
        private Quaternion _lastCamRot;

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
            if (_shown) FaceCamera(false);
        }

        private void Refresh()
        {
            var director = MatchDirector.Instance;
            if (magePrefab == null || director == null || !director.IsClientStarted ||
                (director.Phase.Value != MatchPhase.Lobby && director.Phase.Value != MatchPhase.Countdown))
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
                if (!slot.Root.activeSelf || slot.ClientId != entry.ClientId)
                {
                    if (slot.Animator != null && slot.Root.activeSelf) slot.Animator.ResetTrigger(SpawnTrigger);
                    slot.ClientId = entry.ClientId;
                    slot.Root.SetActive(true);
                    if (slot.Animator != null) slot.Animator.ResetTrigger(SpawnTrigger);
                }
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
            Arrange();
            FaceCamera(true);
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
            if (kit < 0 || kit >= classMaterials.Length || classMaterials[kit] == null)
            {
                if (!_warnedKit)
                {
                    _warnedKit = true;
                    Debug.LogWarning($"[LobbyShowcase] No class material for kit {kit}.");
                }
                return;
            }
            slot.Kit = kit;
            foreach (var r in slot.Tinted) r.sharedMaterial = classMaterials[kit];
        }

        private void Arrange()
        {
            for (int i = 0; i < _active; i++)
            {
                Vector2 p = LobbyShowcaseLayout.WorldSlot(LobbyShowcaseLayout.Anchor, SpectatorCamera.LobbyOverviewYaw,
                    i, _active, LobbyShowcaseLayout.Radius, LobbyShowcaseLayout.StepDegrees);
                _pool[i].Root.transform.position = new Vector3(p.x, 0f, p.y);
            }
        }

        private void FaceCamera(bool force)
        {
            if ((_camera == null || !_camera.isActiveAndEnabled) && Time.unscaledTime >= _nextCameraLookup)
            {
                _camera = Camera.main;
                if (_camera == null) _nextCameraLookup = Time.unscaledTime + CameraRetrySeconds;
            }
            if (_camera == null)
            {
                if (force) FaceDirection(Quaternion.LookRotation(Vector3.back, Vector3.up));
                return;
            }

            var camTransform = _camera.transform;
            if (!force && camTransform.position == _lastCamPos && camTransform.rotation == _lastCamRot) return;
            _lastCamPos = camTransform.position;
            _lastCamRot = camTransform.rotation;

            for (int i = 0; i < _active; i++)
            {
                var mage = _pool[i].Root.transform;
                Vector3 toCamera = _lastCamPos - mage.position;
                toCamera.y = 0f;
                if (toCamera.sqrMagnitude > 0.0001f)
                    mage.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
            }
        }

        private void FaceDirection(Quaternion facing)
        {
            for (int i = 0; i < _active; i++) _pool[i].Root.transform.rotation = facing;
        }
    }
}
