using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Per-prefab pool of <see cref="PooledEffect"/> instances, parented under one owner.
    /// Released effects stop emitting, fade for their lifetime, then go inactive and back to
    /// the free list. Call <see cref="Tick"/> once per frame; it allocates nothing.
    /// </summary>
    internal sealed class EffectPool
    {
        private struct Retiring
        {
            public PooledEffect Effect;
            public float At;
        }

        private readonly Transform _parent;
        private readonly Dictionary<GameObject, Stack<PooledEffect>> _free = new();
        private readonly List<Retiring> _retiring = new(16);
        private readonly List<PooledEffect> _all = new(16);

        public EffectPool(Transform parent) => _parent = parent;

        /// <summary>Returns an active, playing instance of <paramref name="prefab"/> at the pose.</summary>
        public PooledEffect Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null)
                return null;

            PooledEffect effect = null;
            if (_free.TryGetValue(prefab, out var stack))
            {
                while (stack.Count > 0 && effect == null)
                    effect = stack.Pop();
            }

            if (effect == null)
            {
                var go = Object.Instantiate(prefab, position, rotation, _parent);
                effect = go.GetComponent<PooledEffect>();
                if (effect == null)
                    effect = go.AddComponent<PooledEffect>();
                effect.Source = prefab;
                _all.Add(effect);
            }

            effect.transform.SetPositionAndRotation(position, rotation);
            effect.gameObject.SetActive(true);
            effect.Play();
            return effect;
        }

        /// <summary>Stops the effect now and returns it to the pool once its particles have faded.</summary>
        public void Release(PooledEffect effect)
        {
            if (effect == null)
                return;
            effect.Stop(false);
            _retiring.Add(new Retiring { Effect = effect, At = Time.time + effect.Lifetime });
        }

        /// <summary>Plays a one-shot effect that returns to the pool after its lifetime; null when there is no prefab.</summary>
        public PooledEffect PlayOnce(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var effect = Get(prefab, position, rotation);
            if (effect != null)
                _retiring.Add(new Retiring { Effect = effect, At = Time.time + effect.Lifetime });
            return effect;
        }

        public void Tick()
        {
            float now = Time.time;
            for (int i = _retiring.Count - 1; i >= 0; i--)
            {
                var entry = _retiring[i];
                if (entry.Effect != null && now < entry.At)
                    continue;
                _retiring.RemoveAt(i);
                Recycle(entry.Effect);
            }
        }

        /// <summary>Hides every instance immediately (e.g. when the client stops).</summary>
        public void ReleaseAllImmediately()
        {
            for (int i = _retiring.Count - 1; i >= 0; i--)
                Recycle(_retiring[i].Effect);
            _retiring.Clear();
            for (int i = 0; i < _all.Count; i++)
            {
                var effect = _all[i];
                if (effect != null && effect.gameObject.activeSelf)
                    Recycle(effect);
            }
        }

        public void DestroyAll()
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i] != null) Object.Destroy(_all[i].gameObject);
            _all.Clear();
            _retiring.Clear();
            _free.Clear();
        }

        private void Recycle(PooledEffect effect)
        {
            if (effect == null || !effect.gameObject.activeSelf)
                return;
            effect.Stop(true);
            effect.gameObject.SetActive(false);
            if (effect.Source == null)
                return;
            if (!_free.TryGetValue(effect.Source, out var stack))
            {
                stack = new Stack<PooledEffect>(4);
                _free.Add(effect.Source, stack);
            }
            stack.Push(effect);
        }
    }
}
