using System;
using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Common;
using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Match;
using BuyucuArena.Player;
using BuyucuArena.Pickups;
using FishNet.Object;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyucuArena.Spells
{
    public sealed class SpellWorld : NetworkBehaviour
    {
        [SerializeField] private SpellCatalog catalog;
        [SerializeField] private LayerMask hitMask = Physics.DefaultRaycastLayers;
        public static SpellWorld Instance { get; private set; }
        /// <summary>Shared collision mask for spell hits and secondary reaction hits.</summary>
        public static int PlayerHitMask => Instance != null ? (int)Instance.hitMask : Physics.DefaultRaycastLayers;
        /// <summary>
        /// Client-only, cosmetic: raised once per cast on every client with the caster's ClientId
        /// (the owner from its local prediction, everyone else from the server's cast RPC).
        /// </summary>
        public static event Action<int> CastVisualStarted;
        // Same client-only dispatch and owner suppression as CastVisualStarted, with audio metadata.
        public static event Action<SpellDefinition, Vector3, int, byte?, bool, Vector3> CastVisualDetailed;
        public static event Action<SpellDefinition, Vector3> ImpactVisualStarted;
        public static event Action<SpellDefinition, Vector3, GameObject> LingeringVisualStarted;
        public static event Action VisualsCleared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CastVisualStarted = null;
            CastVisualDetailed = null;
            ImpactVisualStarted = null;
            LingeringVisualStarted = null;
            VisualsCleared = null;
        }

        private sealed class Projectile
        {
            public ushort Id;
            public int Attacker;
            public ulong VolleyId;
            public ResolvedSpell Spell;
            public Vector3 Origin, Direction, Position;
            public float Seconds;
        }

        private sealed class Area
        {
            public int Attacker;
            public ulong VolleyId;
            public ResolvedSpell Spell;
            public Vector3 Point;
            public uint StartTick, DelayTicks;
        }

        private sealed class VisualEntry
        {
            public SpellDefinition Spell;
            public ProjectileVisual Visual;
            public float Speed, Range, Radius;
            public int ProjectileCount;
            public float Expires;
        }

        private sealed class AreaVisual
        {
            public byte SpellId;
            public Vector3 Point;
            public GameObject Visual;
            public GameObject Decor;
            public GameObject Fall;
            public bool Predicted;
            public float Expires;
        }

        private readonly List<Projectile> _projectiles = new();
        private readonly List<Area> _areas = new();
        private readonly Dictionary<ushort, VisualEntry> _visuals = new();
        private readonly Dictionary<(int, byte, int), VisualEntry> _predicted = new();
        private readonly List<AreaVisual> _areaVisuals = new();
        private readonly List<(int, byte, int)> _expiredPredictions = new();
        private readonly List<GameObject> _impacts = new();
        // Arena budget: 10 players, 6 dummies, 14 obstacles, walls, ground and 12 crates.
        // Leave room for multiple colliders per combatant and large upgraded area spells.
        private const int PhysicsBufferSize = 256;
        private Collider[] _overlapHits = new Collider[PhysicsBufferSize];
        private RaycastHit[] _sweepHits = new RaycastHit[PhysicsBufferSize];
        private RaycastHit[] _groundHits = new RaycastHit[PhysicsBufferSize];
        private readonly HashSet<PlayerCombat> _areaVictims = new(PhysicsBufferSize);
        private ushort _nextProjectileId;
        private static ulong _nextVolleyId;
        private Material _projectileMaterial, _discMaterial;

        private void Awake() => Instance = this;

        public override void OnStartServer()
        {
            base.OnStartServer();
            TimeManager.OnTick += OnServerTick;
        }

        public override void OnStopServer()
        {
            TimeManager.OnTick -= OnServerTick;
            _projectiles.Clear();
            _areas.Clear();
            base.OnStopServer();
        }

        public override void OnStopClient()
        {
            ClearVisuals();
            base.OnStopClient();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ClearVisuals();
            if (_projectileMaterial != null) Destroy(_projectileMaterial);
            if (_discMaterial != null) Destroy(_discMaterial);
        }

        private void ClearVisuals()
        {
            VisualsCleared?.Invoke();
            foreach (var entry in _visuals.Values)
                if (entry.Visual != null) Destroy(entry.Visual.gameObject);
            foreach (var entry in _predicted.Values)
                if (entry.Visual != null) Destroy(entry.Visual.gameObject);
            foreach (var area in _areaVisuals)
                DestroyAreaVisual(area);
            foreach (var impact in _impacts)
                if (impact != null) Destroy(impact);
            _visuals.Clear();
            _predicted.Clear();
            _areaVisuals.Clear();
            _impacts.Clear();
        }

        [Server]
        public void ServerClearAll()
        {
            _projectiles.Clear();
            _areas.Clear();
            _areaVictims.Clear();
            RpcClearAll();
        }

        [ObserversRpc]
        private void RpcClearAll() => ClearVisuals();

        public void PlayLocalCast(PlayerCaster caster, ResolvedSpell spell, Vector3 origin, Vector3 aimPoint, byte castSequence)
        {
            if (!IsClientStarted || catalog == null || !catalog.TryGet(spell.SpellId, out var definition)) return;
            CastVisualStarted?.Invoke(caster.Owner.ClientId);
            CastVisualDetailed?.Invoke(definition, origin, caster.Owner.ClientId, castSequence, true,
                spell.Kind == SpellKind.GroundArea ? GroundPoint(aimPoint) : aimPoint);
            if (spell.Kind == SpellKind.GroundArea)
            {
                AddAreaVisual(definition, GroundPoint(aimPoint), spell.Radius, true, spell.DelaySeconds + 2f,
                    spell.DelaySeconds, spell.DelaySeconds);
                return;
            }
            if (!AimMath.TryGetDirection(origin, aimPoint, out var forward)) return;
            for (int index = 0; index < spell.ProjectileCount; index++)
            {
                var direction = SpellResolver.SpreadDirection(forward, index, spell.ProjectileCount, spell.SpreadDegrees);
                var key = (caster.Owner.ClientId, castSequence, index);
                if (_predicted.TryGetValue(key, out var old) && old.Visual != null) Destroy(old.Visual.gameObject);
                var visual = CreateProjectile(definition, origin, direction, spell.Speed, spell.Range, spell.Radius, 0f);
                visual.EnableLocalCollision(caster.transform, spell.Radius, hitMask);
                _predicted[key] = new VisualEntry { Spell = definition, Visual = visual,
                    Speed = spell.Speed, Range = spell.Range, Radius = spell.Radius, ProjectileCount = spell.ProjectileCount,
                    Expires = Time.time + (spell.Speed > 0f ? spell.Range / spell.Speed : 0f) + 10f };
            }
        }

        [Server]
        public void ServerCast(PlayerCaster caster, ResolvedSpell spell, Vector3 origin, Vector3 aimPoint, byte castSequence)
        {
            if (MatchDirector.Instance == null || MatchDirector.Instance.Phase.Value != MatchPhase.Playing) return;
            if (!AimMath.TryGetDirection(origin, aimPoint, out var forward)) return;
            int attacker = caster.Owner.ClientId;
            ulong volleyId = unchecked(++_nextVolleyId);
            if (volleyId == 0) volleyId = unchecked(++_nextVolleyId);
            if (spell.Kind == SpellKind.GroundArea)
            {
                Vector3 point = GroundPoint(aimPoint);
                uint delay = (uint)Mathf.Max(0, TickMath.SecondsToTicks(spell.DelaySeconds, (float)TimeManager.TickDelta));
                _areas.Add(new Area { Attacker = attacker, VolleyId = volleyId, Spell = spell, Point = point, StartTick = TimeManager.LocalTick, DelayTicks = delay });
                RpcAreaTelegraph(spell.SpellId, point, unchecked(TimeManager.Tick + delay),
                    spell.Radius, spell.DelaySeconds, attacker);
                return;
            }
            for (int index = 0; index < spell.ProjectileCount; index++)
            {
                // Never reuse an ID while its authoritative projectile is still alive.
                ushort id = 0;
                bool available = false;
                for (int attempt = 0; attempt <= ushort.MaxValue; attempt++)
                {
                    id = _nextProjectileId++;
                    bool used = false;
                    foreach (var active in _projectiles)
                        if (active.Id == id) { used = true; break; }
                    if (!used) { available = true; break; }
                }
                if (!available) return;
                var direction = SpellResolver.SpreadDirection(forward, index, spell.ProjectileCount, spell.SpreadDegrees);
                _projectiles.Add(new Projectile { Id = id, Attacker = attacker, VolleyId = volleyId, Spell = spell, Origin = origin, Position = origin, Direction = direction });
                RpcProjectileSpawned(id, spell.SpellId, origin, direction, TimeManager.Tick, attacker, castSequence,
                    index, spell.ProjectileCount, spell.Speed, spell.Range, spell.Radius);
            }
        }

        /// <summary>Players move and crates break, so neither may carry a ground spell or its zone.</summary>
        public static bool IsGround(Collider collider) =>
            collider.GetComponentInParent<PlayerCombat>() == null &&
            collider.GetComponentInParent<BreakableCrate>() == null;

        private Vector3 GroundPoint(Vector3 point)
        {
            int count;
            while (true)
            {
                count = Physics.RaycastNonAlloc(point + Vector3.up * 2f, Vector3.down,
                    _groundHits, Mathf.Infinity, hitMask, QueryTriggerInteraction.Ignore);
                if (count < _groundHits.Length) break;
                Array.Resize(ref _groundHits, checked(_groundHits.Length * 2));
            }
            float nearest = float.PositiveInfinity;
            Vector3 ground = point;
            // NonAlloc results are unordered; choose the nearest real surface.
            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.distance >= nearest || !IsGround(hit.collider)) continue;
                nearest = hit.distance;
                ground = hit.point;
            }
            return ground;
        }

        private void OnServerTick()
        {
            if (!IsServerStarted || MatchDirector.Instance == null ||
                MatchDirector.Instance.Phase.Value != MatchPhase.Playing) return;
            float delta = (float)TimeManager.TickDelta;
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = _projectiles[i];
                var spell = projectile.Spell;
                projectile.Seconds += delta;
                float seconds = spell.Speed > 0f ? Mathf.Min(projectile.Seconds, spell.Range / spell.Speed) : 0f;
                Vector3 next = ProjectileMath.PositionAt(projectile.Origin, projectile.Direction, spell.Speed, seconds);
                Vector3 step = next - projectile.Position;
                bool collided = false;
                float nearest = float.PositiveInfinity;
                Vector3 end = next;
                PlayerCombat victim = null;
                BreakableCrate crate = null;
                // SphereCast ignores initial overlaps, so check the starting volume as well.
                int overlapCount = OverlapSphere(projectile.Position, spell.Radius);
                for (int j = 0; j < overlapCount; j++)
                {
                    var combat = _overlapHits[j].GetComponentInParent<PlayerCombat>();
                    if (combat != null && combat.Owner.ClientId == projectile.Attacker) continue;
                    collided = true;
                    nearest = 0f;
                    end = projectile.Position;
                    // Keep scanning: an overlapping player takes precedence over a wall.
                    if (victim == null && combat != null) victim = combat;
                    if (crate == null && combat == null)
                        crate = _overlapHits[j].GetComponentInParent<BreakableCrate>();
                }
                if (!collided && step.sqrMagnitude > 0f)
                {
                    int sweepCount;
                    while (true)
                    {
                        sweepCount = Physics.SphereCastNonAlloc(projectile.Position, spell.Radius, step.normalized,
                            _sweepHits, step.magnitude, hitMask, QueryTriggerInteraction.Ignore);
                        if (sweepCount < _sweepHits.Length) break;
                        Array.Resize(ref _sweepHits, checked(_sweepHits.Length * 2));
                    }
                    for (int j = 0; j < sweepCount; j++)
                    {
                        var hit = _sweepHits[j];
                        var combat = hit.collider.GetComponentInParent<PlayerCombat>();
                        if ((combat != null && combat.Owner.ClientId == projectile.Attacker) || hit.distance > nearest ||
                            (hit.distance == nearest && (combat == null || victim != null))) continue;
                        collided = true;
                        nearest = hit.distance;
                        end = hit.point;
                        victim = combat;
                        crate = combat == null ? hit.collider.GetComponentInParent<BreakableCrate>() : null;
                    }
                }
                if (collided || spell.Speed <= 0f || ProjectileMath.IsExpired(projectile.Seconds, spell.Speed, spell.Range))
                {
                    _projectiles.RemoveAt(i);
                    if (victim != null) ApplyHit(victim, projectile.Attacker, spell, projectile.Origin, projectile.VolleyId);
                    else if (crate != null) crate.ServerBreak(projectile.Attacker);
                    RpcProjectileEnded(projectile.Id, end, victim != null);
                }
                else projectile.Position = next;
            }
            for (int i = _areas.Count - 1; i >= 0; i--)
            {
                var area = _areas[i];
                if (unchecked(TimeManager.LocalTick - area.StartTick) < area.DelayTicks) continue;
                _areas.RemoveAt(i);
                var zones = ZoneWorld.Instance;
                if (zones != null)
                {
                    zones.ServerTryReact(area.Point, area.Spell.Element, area.Spell.Tags, area.Attacker);
                    if (area.Spell.LeavesZone != null)
                        zones.ServerAdd(area.Spell.LeavesZone.Kind, area.Point, area.Attacker);
                }
                _areaVictims.Clear();
                int overlapCount = OverlapSphere(area.Point, area.Spell.Radius);
                for (int j = 0; j < overlapCount; j++)
                {
                    var victim = _overlapHits[j].GetComponentInParent<PlayerCombat>();
                    if (victim != null && victim.Owner.ClientId != area.Attacker) _areaVictims.Add(victim);
                }
                foreach (var victim in _areaVictims)
                    if (victim != null && victim.IsServerStarted) ApplyHit(victim, area.Attacker, area.Spell, area.Point, area.VolleyId);
                _areaVictims.Clear();
                // Only the detonation breaks crates; lingering zone pulses never use this path.
                for (int j = 0; j < overlapCount; j++)
                {
                    var crate = _overlapHits[j].GetComponentInParent<BreakableCrate>();
                    if (crate != null) crate.ServerBreak(area.Attacker);
                }
                RpcAreaDetonated(area.Spell.SpellId, area.Point, area.Spell.Radius);
            }
        }

        private int OverlapSphere(Vector3 position, float radius)
        {
            while (true)
            {
                int count = Physics.OverlapSphereNonAlloc(position, radius,
                    _overlapHits, hitMask, QueryTriggerInteraction.Ignore);
                if (count < _overlapHits.Length) return count;
                // Grow only on exceptional saturation; reuse the enlarged buffer thereafter.
                // Physics does not promise which colliders a truncated NonAlloc result keeps.
                Array.Resize(ref _overlapHits, checked(_overlapHits.Length * 2));
            }
        }

        // Pulls (negative knockback) stop at the centre under the victim's own knockback decay.
        private static float PullDeceleration(PlayerCombat victim) =>
            victim.TryGetComponent(out NetworkPlayerMotor motor) && motor.Settings != null
                ? motor.Settings.KnockbackDeceleration : DefaultPullDeceleration;
        private const float DefaultPullDeceleration = 12f;

        private static void ApplyHit(PlayerCombat victim, int attacker, ResolvedSpell spell, Vector3 from, ulong volleyId)
        {
            victim.ServerApplyHit(new HitInfo(attacker, spell.Damage,
                KnockbackMath.Pull(from, victim.transform.position, spell.KnockbackStrength, PullDeceleration(victim)), spell.SpellId,
                spell.Element, spell.Tags, spell.AppliesStatus, 0, false, volleyId));
        }

        [ObserversRpc]
        private void RpcProjectileSpawned(ushort projectileId, byte spellId, Vector3 origin, Vector3 direction, uint serverTick, int casterClientId, byte castSequence,
            int projectileIndex, int projectileCount, float speed, float range, float radius)
        {
            if (catalog == null || !catalog.TryGet(spellId, out var spell)) return;
            // The cast visual follows the centre pellet: index 0 is the left-most one of a spread volley.
            if (projectileIndex == (projectileCount - 1) / 2)
                RaiseRemoteCastVisual(casterClientId, spell, origin, castSequence, origin + direction * 10f);
            // Index zero also removes predicted siblings the server never spawned.
            if (projectileIndex == 0)
            {
                _expiredPredictions.Clear();
                foreach (var predicted in _predicted)
                    if (predicted.Key.Item1 == casterClientId && predicted.Key.Item2 == castSequence &&
                        predicted.Key.Item3 >= projectileCount)
                        _expiredPredictions.Add(predicted.Key);
                foreach (var extra in _expiredPredictions)
                {
                    if (_predicted[extra].Visual != null) Destroy(_predicted[extra].Visual.gameObject);
                    _predicted.Remove(extra);
                }
                _expiredPredictions.Clear();
            }
            var key = (casterClientId, castSequence, projectileIndex);
            _predicted.TryGetValue(key, out var entry);
            _predicted.Remove(key);
            // A pick/level update may have raced the owner's prediction. In that case replace
            // its visual with authoritative parameters. Ordinary aim/origin differences
            // retain the owner's visual and its local collision behavior.
            if (entry == null || entry.Spell.Id != spellId || entry.Speed != speed || entry.Range != range ||
                entry.Radius != radius || entry.ProjectileCount != projectileCount)
            {
                if (entry != null && entry.Visual != null) Destroy(entry.Visual.gameObject);
                float ahead = Mathf.Max(0, unchecked((int)(TimeManager.Tick - serverTick))) * (float)TimeManager.TickDelta;
                entry = new VisualEntry { Spell = spell, Speed = speed, Range = range, Radius = radius, ProjectileCount = projectileCount,
                    Visual = CreateProjectile(spell, origin, direction, speed, range, radius, ahead) };
            }
            if (_visuals.TryGetValue(projectileId, out var old) && old.Visual != null) Destroy(old.Visual.gameObject);
            _visuals[projectileId] = entry;
        }

        [ObserversRpc]
        private void RpcProjectileEnded(ushort projectileId, Vector3 point, bool hitPlayer)
        {
            // An observer may join after spawn, or the cosmetic projectile may have expired.
            if (!_visuals.TryGetValue(projectileId, out var entry)) return;
            _visuals.Remove(projectileId);
            if (entry.Visual != null) entry.Visual.End(point);
            PlayImpact(entry.Spell, point, entry.Radius);
        }

        [ObserversRpc]
        private void RpcAreaTelegraph(byte spellId, Vector3 point, uint detonateTick,
            float radius, float delaySeconds, int casterClientId)
        {
            if (catalog == null || !catalog.TryGet(spellId, out var spell)) return;
            RaiseRemoteCastVisual(casterClientId, spell, point, null);
            // This RPC has no cast identity; match only nearby, unconfirmed local telegraphs.
            for (int i = 0; i < _areaVisuals.Count; i++)
            {
                var area = _areaVisuals[i];
                if (!area.Predicted || area.SpellId != spellId || (area.Point - point).sqrMagnitude > 1f) continue;
                DestroyAreaVisual(area);
                _areaVisuals.RemoveAt(i);
                break;
            }
            float remaining = Mathf.Max(0, unchecked((int)(detonateTick - TimeManager.Tick))) * (float)TimeManager.TickDelta;
            AddAreaVisual(spell, point, radius, false, Mathf.Min(remaining, delaySeconds) + 2f,
                Mathf.Min(remaining, delaySeconds), delaySeconds);
        }

        [ObserversRpc]
        private void RpcAreaDetonated(byte spellId, Vector3 point, float radius)
        {
            for (int i = 0; i < _areaVisuals.Count; i++)
            {
                var area = _areaVisuals[i];
                if (area.SpellId != spellId || (area.Point - point).sqrMagnitude > 0.01f) continue;
                DestroyAreaVisual(area);
                _areaVisuals.RemoveAt(i);
                break;
            }
            if (catalog != null && catalog.TryGet(spellId, out var spell)) PlayImpact(spell, point, radius);
        }

        /// <summary>The owner already raised its cast from <see cref="PlayLocalCast"/>.</summary>
        private void RaiseRemoteCastVisual(int casterClientId, SpellDefinition spell, Vector3 point, byte? sequence, Vector3? aimPoint = null)
        {
            var local = ClientManager != null ? ClientManager.Connection : null;
            if (local != null && local.IsValid && local.ClientId == casterClientId) return;
            CastVisualStarted?.Invoke(casterClientId);
            CastVisualDetailed?.Invoke(spell, point, casterClientId, sequence, false, aimPoint ?? point);
        }

        private ProjectileVisual CreateProjectile(SpellDefinition spell, Vector3 origin, Vector3 direction, float speed, float range, float radius, float ahead)
        {
            var go = spell.ProjectileVisual != null ? Instantiate(spell.ProjectileVisual) : Placeholder(false, spell.Element);
            var visual = go.GetComponent<ProjectileVisual>();
            if (visual == null) visual = go.AddComponent<ProjectileVisual>();
            // Authored projectile prefabs represent the base radius; preserve their proportions.
            if (spell.ProjectileVisual != null && spell.Radius > 0f)
                go.transform.localScale *= radius / spell.Radius;
            else
                go.transform.localScale = Vector3.one * (2f * radius);
            visual.Init(origin, direction, speed, range, ahead);
            return visual;
        }

        private void AddAreaVisual(SpellDefinition spell, Vector3 point, float radius, bool predicted, float lifetime,
            float remainingSeconds, float delaySeconds)
        {
            var go = spell.TelegraphVisual != null ? Instantiate(spell.TelegraphVisual) : Placeholder(true, spell.Element);
            go.transform.position = point + Vector3.up * 0.015f;
            go.transform.localScale = new Vector3(radius, go.transform.localScale.y, radius);
            if (delaySeconds > 0f) go.AddComponent<TelegraphPulse>().Begin(remainingSeconds, delaySeconds);
            GameObject decor = null;
            if (spell.AreaDecorVisual != null)
            {
                decor = Instantiate(spell.AreaDecorVisual, point + Vector3.up * 0.02f, Quaternion.identity);
                decor.transform.localScale = Vector3.one * radius;
            }
            // The owner's predicted warning is replaced by the server's a moment later; only the
            // authoritative one drops the body, joined at the right height by the remaining time.
            GameObject fall = null;
            if (spell.FallVisual != null && !predicted && delaySeconds > 0.1f)
            {
                fall = Instantiate(spell.FallVisual, point, Quaternion.identity);
                var body = fall.GetComponent<FallingBody>();
                if (body != null) body.Begin(point, remainingSeconds, delaySeconds);
            }
            _areaVisuals.Add(new AreaVisual { SpellId = spell.Id, Point = point, Visual = go, Decor = decor, Fall = fall, Predicted = predicted, Expires = Time.time + lifetime });
        }

        private static void DestroyAreaVisual(AreaVisual area)
        {
            if (area.Visual != null) Destroy(area.Visual);
            if (area.Decor != null) Destroy(area.Decor);
            if (area.Fall != null) Destroy(area.Fall);
        }

        private void PlayImpact(SpellDefinition spell, Vector3 point, float radius)
        {
            ImpactVisualStarted?.Invoke(spell, point);
            var go = spell.ImpactVisual != null ? Instantiate(spell.ImpactVisual, point, Quaternion.identity) : Placeholder(false, spell.Element);
            go.transform.position = point;
            if (spell.Radius > 0f) go.transform.localScale *= radius / spell.Radius;
            _impacts.Add(go);
            bool lingering = spell.Id == 5 || spell.Id == 13 || spell.Id == 15 || spell.Id == 16;
            // These spells currently have no persistent server zone. Their cosmetic bed follows
            // the area visual, without introducing damage ticks or new network messages.
            if (lingering) LingeringVisualStarted?.Invoke(spell, point, go);
            // Pack effects carry their own length (TimedEffect stops and removes them); the
            // placeholder rules apply to everything else.
            var timed = go.GetComponent<TimedEffect>();
            float seconds = lingering ? 4f : 2f;
            if (timed != null) seconds = timed.TotalSeconds + 0.5f;
            Destroy(go, seconds);
        }

        private GameObject Placeholder(bool disc, ElementKind element)
        {
            var go = GameObject.CreatePrimitive(disc ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            go.name = disc ? "Spell Telegraph" : "Spell Projectile";
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            go.transform.localScale = disc ? new Vector3(1f, 0.015f, 1f) : Vector3.one * 0.25f;
            // Unity's cylinder has radius 0.5; use a child so the root remains authored at radius 1.
            if (disc)
            {
                var root = new GameObject("Spell Telegraph");
                go.transform.SetParent(root.transform, false);
                go.transform.localScale = new Vector3(2f, 0.015f, 2f);
                go = root;
            }
            if (_projectileMaterial == null) _projectileMaterial = CreateMaterial(false);
            if (_discMaterial == null) _discMaterial = CreateMaterial(true);
            var material = disc ? _discMaterial : _projectileMaterial;
            if (material != null)
            {
                var renderer = go.GetComponentInChildren<Renderer>();
                renderer.sharedMaterial = material;
                var tint = BuyucuArena.UI.ClassPalette.ColorOfElement(element);
                tint.a = disc ? 0.3f : 1f;
                var properties = new MaterialPropertyBlock();
                properties.SetColor("_BaseColor", tint);
                properties.SetColor("_Color", tint);
                renderer.SetPropertyBlock(properties);
            }
            return go;
        }

        private static Material CreateMaterial(bool transparent)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            bool useUrp = shader != null;
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            var material = new Material(shader);
            material.SetColor(useUrp ? "_BaseColor" : "_Color", new Color(1f, 0.35f, 0.05f, transparent ? 0.3f : 1f));
            if (transparent && useUrp)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            return material;
        }

        private void Update()
        {
            _expiredPredictions.Clear();
            foreach (var pair in _predicted)
                if (Time.time >= pair.Value.Expires) _expiredPredictions.Add(pair.Key);
            foreach (var key in _expiredPredictions) _predicted.Remove(key);
            // Preserve acknowledged spell metadata until the end RPC, even after visual expiry.
            for (int i = _areaVisuals.Count - 1; i >= 0; i--)
            {
                if (Time.time < _areaVisuals[i].Expires) continue;
                DestroyAreaVisual(_areaVisuals[i]);
                _areaVisuals.RemoveAt(i);
            }
            _impacts.RemoveAll(impact => impact == null);
        }
    }
}

