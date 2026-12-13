using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Hides a blinking player's body meshes while the smoothed graphics travel to the destination, then shows exactly
    /// the renderers it hid. Only enabled Mesh/SkinnedMesh renderers under Graphics/Model that are not part of a pooled
    /// effect are touched; the Graphics object itself and material swaps are left to PlayerCombat and PlayerAppearance.
    /// Plain class so it can be tested without a network.
    /// </summary>
    public sealed class BlinkBodyHider
    {
        /// <summary>Shortest hide: covers one tick of owner smoothing and jitter.</summary>
        public const float MinSeconds = 0.1f;
        /// <summary>Safety cap: a pure client's graphics need about 0.2 s (LAN) to 0.3 s and more (100-150 ms RTT) to arrive.</summary>
        public const float MaxSeconds = 0.6f;
        public const float ArrivalToleranceMetres = 0.5f;

        private sealed class Record
        {
            public Transform Root;
            public Transform Graphics;
            public readonly List<Renderer> Renderers = new(8);
            public float Since;
            public Vector3 From;
            public Vector3 Heading;
            public float Distance;
        }

        private readonly List<Record> _hidden = new(4);
        private readonly Stack<Record> _spare = new();
        private readonly List<Renderer> _scratch = new(16);

        public int HiddenCount => _hidden.Count;

        public void Hide(Transform root, Transform graphics, Vector3 from, Vector3 heading, float distance, float now)
        {
            if (root == null || graphics == null) return;
            for (int i = 0; i < _hidden.Count; i++)
            {
                var existing = _hidden[i];
                if (existing.Root != root) continue;
                Restart(existing, from, heading, distance, now);
                return;
            }

            var model = graphics.Find("Model");
            (model != null ? model : graphics).GetComponentsInChildren(false, _scratch);
            var record = _spare.Count > 0 ? _spare.Pop() : new Record();
            record.Renderers.Clear();
            for (int i = 0; i < _scratch.Count; i++)
            {
                var renderer = _scratch[i];
                if (!renderer.enabled || !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
                if (renderer.GetComponentInParent<PooledEffect>() != null) continue;
                renderer.enabled = false;
                record.Renderers.Add(renderer);
            }
            _scratch.Clear();
            if (record.Renderers.Count == 0)
            {
                _spare.Push(record);
                return;
            }
            record.Root = root;
            record.Graphics = graphics;
            Restart(record, from, heading, distance, now);
            _hidden.Add(record);
        }

        private static void Restart(Record record, Vector3 from, Vector3 heading, float distance, float now)
        {
            record.Since = now;
            record.From = from;
            record.Heading = heading;
            record.Distance = distance;
        }

        public void Tick(float now)
        {
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                var h = _hidden[i];
                bool gone = h.Root == null || h.Graphics == null || !h.Graphics.gameObject.activeInHierarchy;
                bool back = gone || DashVisualMath.BodyMayReturn(now - h.Since, MinSeconds, MaxSeconds,
                    DashVisualMath.BodyArrived(h.Graphics.position, h.From, h.Heading, h.Distance, ArrivalToleranceMetres));
                if (!back) continue;
                Show(h);
                _hidden.RemoveAt(i);
                _spare.Push(h);
            }
        }

        public void RestoreAll()
        {
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                Show(_hidden[i]);
                _spare.Push(_hidden[i]);
            }
            _hidden.Clear();
        }

        private static void Show(Record record)
        {
            for (int i = 0; i < record.Renderers.Count; i++)
                if (record.Renderers[i] != null) record.Renderers[i].enabled = true;
            record.Renderers.Clear();
            record.Root = null;
            record.Graphics = null;
        }
    }
}
