using UnityEngine;

namespace BuyucuArena.Spells
{
    public sealed class ProjectileVisual : MonoBehaviour
    {
        private Vector3 _origin;
        private Vector3 _direction;
        private float _speed;
        private float _range;
        private float _seconds;
        private Transform _caster;
        private float _radius;
        private LayerMask _hitMask;
        private RaycastHit[] _sweepHits;

        /// <summary>Only the caster's predicted visual checks collisions; never applies damage.</summary>
        public void EnableLocalCollision(Transform caster, float radius, LayerMask hitMask)
        {
            _caster = caster;
            _radius = radius;
            _hitMask = hitMask;
            _sweepHits = new RaycastHit[16];
        }

        public void Init(Vector3 origin, Vector3 direction, float speed, float range, float secondsAhead)
        {
            _origin = origin;
            _direction = direction;
            _speed = speed;
            _range = range;
            _seconds = Mathf.Max(0f, secondsAhead);
            Move();
            ResetEffects();
        }

        /// <summary>
        /// The visual is instantiated at the origin and then teleported here; drop anything the
        /// trails and world-space particles recorded during that jump.
        /// </summary>
        private void ResetEffects()
        {
            foreach (var trail in GetComponentsInChildren<TrailRenderer>(true))
                trail.Clear();
            foreach (var system in GetComponentsInChildren<ParticleSystem>(true))
            {
                system.Clear(false);
                system.Play(false);
            }
        }

        private void Update()
        {
            Vector3 previous = transform.position;
            _seconds += Time.deltaTime;
            Move();
            if (_sweepHits != null && TryStopAtHit(previous, transform.position))
                return;
            if (ProjectileMath.IsExpired(_seconds, _speed, _range))
                Destroy(gameObject);
        }

        private bool TryStopAtHit(Vector3 previous, Vector3 next)
        {
            Vector3 step = next - previous;
            float distance = step.magnitude;
            if (distance <= 0f) return false;

            int count;
            // A full NonAlloc buffer may omit the nearest non-caster collider. Retry if full.
            while (true)
            {
                count = Physics.SphereCastNonAlloc(previous, _radius, step / distance,
                    _sweepHits, distance, _hitMask, QueryTriggerInteraction.Ignore);
                if (count < _sweepHits.Length) break;
                System.Array.Resize(ref _sweepHits, _sweepHits.Length * 2);
            }

            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = _sweepHits[i];
                if ((_caster != null && hit.collider.transform.IsChildOf(_caster)) ||
                    hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest)
                    continue;
                nearest = hit.distance;
            }
            if (float.IsPositiveInfinity(nearest)) return false;

            transform.position = previous + step / distance * nearest;
            // Keep the component available to End(), but hide all effects while awaiting the RPC.
            gameObject.SetActive(false);
            Destroy(gameObject, 1f);
            return true;
        }

        private void Move()
        {
            float seconds = _speed > 0f ? Mathf.Min(_seconds, _range / _speed) : 0f;
            transform.position = ProjectileMath.PositionAt(_origin, _direction, _speed, seconds);
            if (_direction.sqrMagnitude > 0f)
                transform.rotation = Quaternion.LookRotation(_direction);
        }

        public void End(Vector3 point)
        {
            transform.position = point;
            Destroy(gameObject);
        }
    }
}
