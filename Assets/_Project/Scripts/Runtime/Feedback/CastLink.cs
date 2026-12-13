using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Cosmetic streak that flies from the caster's hand to a ground-spell target when the cast
    /// starts, so everyone sees who is casting at what. The prefab supplies glow and trail.
    /// </summary>
    public sealed class CastLink : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float arcHeight = 1.2f;
        [SerializeField, Min(0.05f)] private float lingerSeconds = 0.5f;

        private Vector3 _from, _to;
        private float _seconds, _age;
        private bool _arrived;

        public void Begin(Vector3 from, Vector3 to, float seconds)
        {
            _from = from;
            _to = to;
            _seconds = Mathf.Max(0.05f, seconds);
            _age = 0f;
            _arrived = false;
            transform.position = from;
            foreach (var trail in GetComponentsInChildren<TrailRenderer>(true)) trail.Clear();
        }

        private void Update()
        {
            if (_arrived) return;
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _seconds);
            Vector3 previous = transform.position;
            Vector3 next = Vector3.Lerp(_from, _to, t * (2f - t)) + Vector3.up * (arcHeight * Mathf.Sin(Mathf.PI * t));
            transform.position = next;
            if ((next - previous).sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(next - previous);
            if (t < 1f) return;
            _arrived = true;
            foreach (var system in GetComponentsInChildren<ParticleSystem>(true))
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(gameObject, lingerSeconds);
        }
    }
}
