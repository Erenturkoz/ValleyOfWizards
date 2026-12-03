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
            _seconds += Time.deltaTime;
            Move();
            if (ProjectileMath.IsExpired(_seconds, _speed, _range))
                Destroy(gameObject);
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
