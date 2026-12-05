using System.Collections.Generic;
using BuyucuArena.Elements;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Scene object that mirrors <see cref="ZoneWorld.Zones"/> as pooled ground effects
    /// (<see cref="ZoneDefinition.Visual"/>, authored at radius 1 m and resized to each zone's
    /// radius). Any list change only marks the view dirty; the next frame reconciles by zone Id,
    /// so Add/Insert/Set/RemoveAt/Clear/Complete, host and late-join initial lists are all handled
    /// the same way. Cosmetic and local only; shows nothing on a dedicated server.
    /// </summary>
    public sealed class ZoneVisuals : MonoBehaviour
    {
        [SerializeField] private ElementCatalog catalog;

        private sealed class Entry
        {
            public byte Kind;
            public float Radius;
            public Vector3 Center;
            public PooledEffect Effect;
            public int Seen;
        }

        private readonly Dictionary<int, Entry> _entries = new();
        private readonly List<int> _stale = new(8);
        private readonly Stack<Entry> _spareEntries = new();
        private EffectPool _pool;
        private ZoneWorld _world;
        private bool _dirty;
        private bool _wasLive;
        private bool _awaitingClear;
        private int _generation;

        private void Awake() => _pool = new EffectPool(transform);

        private void OnDisable()
        {
            Unhook();
            ClearAll();
        }

        private void OnDestroy() => _pool?.DestroyAll();

        private void Update()
        {
            // ZoneWorld is a scene NetworkObject that may not exist or be spawned yet: poll cheaply.
            var instance = ZoneWorld.Instance;
            if (_world != instance || (_world is not null && _world == null))
            {
                Unhook();
                if (instance != null)
                    Hook(instance);
            }

            bool live = _world != null && _world.IsClientStarted;
            if (_awaitingClear)
            {
                // Reliable RPCs may precede the SyncList clear in the same server tick.
                // Do not recreate the old zones while that delta is still in flight.
                if (live && _world.Zones.Count != 0) return;
                _awaitingClear = false;
                _dirty = true;
            }
            if (live != _wasLive)
            {
                _wasLive = live;
                _dirty = true;
            }

            if (_dirty)
            {
                _dirty = false;
                if (live) Reconcile();
                else ClearAll();
            }

            _pool.Tick();
        }

        private void Hook(ZoneWorld world)
        {
            _world = world;
            _world.Zones.OnChange += HandleZonesChanged;
            _world.ClientCleared += HandleClear;
            _dirty = true; // Pick up entries that already exist (late join, host).
        }

        private void Unhook()
        {
            // Unsubscribing works even if the Unity object was destroyed.
            if (_world is not null)
            {
                _world.Zones.OnChange -= HandleZonesChanged;
                _world.ClientCleared -= HandleClear;
            }
            _world = null;
            _awaitingClear = false;
        }

        private void HandleClear()
        {
            ClearAll();
            _awaitingClear = true;
        }

        private void HandleZonesChanged(SyncListOperation op, int index, ZoneSnapshot oldItem, ZoneSnapshot newItem, bool asServer)
        {
            if (op == SyncListOperation.Clear) _awaitingClear = false;
            // Indices differ between server and client callbacks on a host; reconciling the
            // whole (small) list by Id next frame is simpler and always correct.
            _dirty = true;
        }

        private void Reconcile()
        {
            _generation++;
            var zones = _world.Zones;
            for (int i = 0; i < zones.Count; i++)
            {
                ZoneSnapshot zone = zones[i];
                if (!_entries.TryGetValue(zone.Id, out var entry))
                {
                    entry = _spareEntries.Count > 0 ? _spareEntries.Pop() : new Entry();
                    entry.Effect = null;
                    entry.Kind = 0;
                    _entries.Add(zone.Id, entry);
                }
                entry.Seen = _generation;

                if (entry.Effect == null || entry.Kind != zone.Kind)
                {
                    // Kind changed (Burning Ground → Firestorm) or first sight: swap the effect.
                    if (entry.Effect != null)
                        _pool.Release(entry.Effect);
                    entry.Effect = null;
                    entry.Kind = zone.Kind;
                    entry.Radius = -1f;
                    if (catalog != null && catalog.TryGetZone(zone.Kind, out var definition) && definition.Visual != null)
                        entry.Effect = _pool.Get(definition.Visual, zone.Center, Quaternion.identity);
                }

                if (entry.Effect == null)
                    continue;
                if (entry.Center != zone.Center)
                {
                    entry.Center = zone.Center;
                    entry.Effect.transform.position = zone.Center;
                }
                if (!Mathf.Approximately(entry.Radius, zone.Radius))
                {
                    entry.Radius = zone.Radius;
                    entry.Effect.SetRadius(zone.Radius);
                }
            }

            _stale.Clear();
            foreach (var pair in _entries)
                if (pair.Value.Seen != _generation) _stale.Add(pair.Key);
            for (int i = 0; i < _stale.Count; i++)
                Remove(_stale[i], immediate: false);
        }

        private void Remove(int id, bool immediate)
        {
            if (!_entries.TryGetValue(id, out var entry))
                return;
            _entries.Remove(id);
            if (entry.Effect != null && !immediate)
                _pool.Release(entry.Effect);
            entry.Effect = null;
            _spareEntries.Push(entry);
        }

        private void ClearAll()
        {
            _stale.Clear();
            foreach (var id in _entries.Keys)
                _stale.Add(id);
            for (int i = 0; i < _stale.Count; i++)
                Remove(_stale[i], immediate: true);
            _pool?.ReleaseAllImmediately();
        }
    }
}
