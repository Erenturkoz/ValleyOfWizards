using System.Collections.Generic;
using BuyucuArena.Movement;
using BuyucuArena.Player;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Scene object that shows every class dash on this client, from <see cref="PlayerDash.DashStarted"/> and
    /// <see cref="PlayerDash.DashSlammed"/> (the same events for the owner and for everyone else). Pooled,
    /// cosmetic and local only; shows nothing on a dedicated server.
    ///
    /// Dash and slide effects follow the player's smoothed Graphics for the dash time, then fade out; the effect
    /// is never parented to the player, so a death or despawn mid-dash only stops it. The owner's effect starts at
    /// once; a remote player's waits (<see cref="DashStartGate"/>) until the graphics have actually left the start
    /// point, because on a pure client the event arrives before the body moves. A blink hides the body while the
    /// graphics travel to the destination (<see cref="BlinkBodyHider"/>); the departure flash and arc stay on the event.
    /// </summary>
    public sealed class DashVisuals : MonoBehaviour
    {
        public const float ArcSeconds = 0.18f;
        public const int ArcPoints = 13;
        private const float ArcHeight = 1.0f;
        private const float ArcWobble = 0.45f;
        private const int MaxFollowers = 32;
        private const int MaxPending = 16;

        private sealed class Follower
        {
            public PlayerDash Player;
            public Transform Graphics;
            public PooledEffect Effect;
            public Quaternion Rotation;
            public Vector3 LastPosition;
            public bool Steered;
            public float EndsAt;
        }

        private sealed class Pending
        {
            public DashStartGate Gate;
            public PlayerDash Player;
            public Transform Graphics;
            public DashDefinition Definition;
            public Vector3 From;
            public Vector3 Heading;
            public float ArmedAt;
        }

        private sealed class Arc
        {
            public LineRenderer Line;
            public float Since;
        }

        private readonly List<Follower> _followers = new(8);
        private readonly Stack<Follower> _spareFollowers = new();
        private readonly List<Pending> _pending = new(4);
        private readonly Stack<Pending> _sparePending = new();
        private readonly List<Arc> _arcs = new(4);
        private readonly Stack<Arc> _spareArcs = new();
        private readonly List<LineRenderer> _lines = new(2);
        private readonly BlinkBodyHider _hider = new();
        private EffectPool _pool;

        private void Awake() => _pool = new EffectPool(transform);

        private void OnEnable()
        {
            PlayerDash.DashStarted += OnDashStarted;
            PlayerDash.DashSlammed += OnDashSlammed;
        }

        private void OnDisable()
        {
            PlayerDash.DashStarted -= OnDashStarted;
            PlayerDash.DashSlammed -= OnDashSlammed;
            _hider.RestoreAll();
            _followers.Clear();
            _pending.Clear();
            _arcs.Clear();
            _pool?.ReleaseAllImmediately();
        }

        private void OnDestroy() => _pool?.DestroyAll();

        private void Update()
        {
            _pool.Tick();
            UpdateArcs();
            _hider.Tick(Time.time);
        }

        private void LateUpdate()
        {
            UpdatePending();
            UpdateFollowers();
        }

        private void OnDashStarted(PlayerDash player, byte kit, Vector3 from, Vector3 to)
        {
            if (player == null || !player.isActiveAndEnabled) return;
            var definition = player.Definition(out _);
            if (definition == null) return;
            var graphics = player.transform.Find("Graphics");
            var heading = DashVisualMath.Heading(from, to, player.transform.forward);
            var rotation = Quaternion.LookRotation(heading, Vector3.up);

            if (definition.Kind == DashKind.Blink)
            {
                var flat = to - from;
                flat.y = 0f;
                _hider.Hide(player.transform, graphics, from, heading, flat.magnitude, Time.time);
                var flash = _pool.PlayOnce(definition.Visual, from, rotation);
                if (flash != null) StartArc(flash, Vector3.Distance(from, to), player.GetInstanceID() ^ (int)(Time.time * 60f));
                if (definition.LandVisual != null) _pool.PlayOnce(definition.LandVisual, to, rotation);
                return;
            }

            if (definition.Visual == null) return;
            if (player.IsOwner || graphics == null)
            {
                StartFollower(player, graphics, definition, from, heading);
                return;
            }
            if (_pending.Count >= MaxPending) return;
            var pending = _sparePending.Count > 0 ? _sparePending.Pop() : new Pending();
            pending.Player = player;
            pending.Graphics = graphics;
            pending.Definition = definition;
            pending.From = from;
            pending.Heading = heading;
            pending.ArmedAt = Time.time;
            pending.Gate = DashStartGate.Armed();
            _pending.Add(pending);
        }

        private void OnDashSlammed(PlayerDash player, Vector3 point, float radius)
        {
            if (player == null) return;
            var definition = player.Definition(out _);
            if (definition == null || definition.LandVisual == null) return;
            _pool.PlayOnce(definition.LandVisual, point, Quaternion.identity);
        }

        private void StartFollower(PlayerDash player, Transform graphics, DashDefinition definition, Vector3 from, Vector3 heading)
        {
            if (_followers.Count >= MaxFollowers) return;
            var start = graphics != null ? graphics.position : from;
            var rotation = Quaternion.LookRotation(heading, Vector3.up);
            var effect = _pool.Get(definition.Visual, start, rotation);
            if (effect == null) return;
            var follower = _spareFollowers.Count > 0 ? _spareFollowers.Pop() : new Follower();
            follower.Player = player;
            follower.Graphics = graphics;
            follower.Effect = effect;
            follower.Rotation = rotation;
            follower.LastPosition = start;
            follower.Steered = definition.Kind == DashKind.Slide || definition.SteerDegreesPerSecond > 0f;
            follower.EndsAt = Time.time + Mathf.Max(0.1f, definition.DurationSeconds);
            _followers.Add(follower);
        }

        private void UpdatePending()
        {
            float now = Time.time;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                bool gone = p.Player == null || p.Graphics == null || !p.Graphics.gameObject.activeInHierarchy
                    || !p.Player.isActiveAndEnabled;
                if (!gone)
                {
                    float along = DashVisualMath.Along(p.Graphics.position, p.From, p.Heading);
                    if (!p.Gate.ShouldStart(now - p.ArmedAt, along)) continue;
                    StartFollower(p.Player, p.Graphics, p.Definition, p.From, p.Heading);
                }
                p.Player = null;
                p.Graphics = null;
                p.Definition = null;
                _pending.RemoveAt(i);
                _sparePending.Push(p);
            }
        }

        private void UpdateFollowers()
        {
            float now = Time.time;
            for (int i = _followers.Count - 1; i >= 0; i--)
            {
                var f = _followers[i];
                bool gone = f.Player == null || f.Effect == null || f.Graphics == null
                    || !f.Graphics.gameObject.activeInHierarchy || !f.Player.isActiveAndEnabled;
                if (gone || now >= f.EndsAt)
                {
                    if (f.Effect != null) _pool.Release(f.Effect);
                    f.Player = null;
                    f.Graphics = null;
                    f.Effect = null;
                    _followers.RemoveAt(i);
                    _spareFollowers.Push(f);
                    continue;
                }
                var position = f.Graphics.position;
                if (f.Steered)
                {
                    var step = position - f.LastPosition;
                    step.y = 0f;
                    if (step.sqrMagnitude > 1e-4f) f.Rotation = Quaternion.LookRotation(step.normalized, Vector3.up);
                }
                f.LastPosition = position;
                f.Effect.transform.SetPositionAndRotation(position, f.Rotation);
            }
        }

        // ---------------------------------------------------------------- blink: lightning arc

        private void StartArc(PooledEffect effect, float length, int seed)
        {
            effect.GetComponentsInChildren(true, _lines);
            for (int i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i];
                PlaceArc(line, length, seed);
                var arc = _spareArcs.Count > 0 ? _spareArcs.Pop() : new Arc();
                arc.Line = line;
                arc.Since = Time.time;
                line.widthMultiplier = 1f;
                _arcs.Add(arc);
            }
            _lines.Clear();
        }

        private void UpdateArcs()
        {
            float now = Time.time;
            for (int i = _arcs.Count - 1; i >= 0; i--)
            {
                var arc = _arcs[i];
                float t = (now - arc.Since) / ArcSeconds;
                if (arc.Line == null || t >= 1f)
                {
                    if (arc.Line != null) arc.Line.enabled = false;
                    arc.Line = null;
                    _arcs.RemoveAt(i);
                    _spareArcs.Push(arc);
                    continue;
                }
                arc.Line.widthMultiplier = 1f - t;
            }
        }

        /// <summary>
        /// Lays a jagged line along local +Z over <paramref name="length"/> metres at chest height; the ends stay put and
        /// the points between wobble sideways. The line must use local space. Lines with the same seed run together.
        /// </summary>
        public static void PlaceArc(LineRenderer line, float length, int seed)
        {
            line.useWorldSpace = false;
            line.positionCount = ArcPoints;
            for (int i = 0; i < ArcPoints; i++)
            {
                float along = i / (float)(ArcPoints - 1);
                float edge = Mathf.Sin(along * Mathf.PI);
                float x = DashVisualMath.ArcOffset(seed, i, 0) * ArcWobble * edge;
                float y = DashVisualMath.ArcOffset(seed, i, 1) * ArcWobble * edge;
                line.SetPosition(i, new Vector3(x, ArcHeight + y, along * length));
            }
        }
    }
}
