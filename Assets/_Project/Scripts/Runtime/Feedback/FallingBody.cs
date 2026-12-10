using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Cosmetic body that drops from the sky onto a delayed ground spell and arrives exactly when
    /// the area detonates (meteor, comet). Starts partway down if the warning is already running.
    /// </summary>
    public sealed class FallingBody : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float height = 34f;
        [SerializeField] private float sideways = 12f;

        private Vector3 _start, _target;
        private float _seconds, _age;

        /// <param name="remaining">Seconds until detonation.</param>
        /// <param name="total">Full warning length, so a late start joins mid-fall.</param>
        public void Begin(Vector3 target, float remaining, float total)
        {
            _target = target;
            _start = target + Vector3.up * height + new Vector3(-0.6f, 0f, -0.8f) * sideways;
            _seconds = Mathf.Max(0.05f, total);
            _age = Mathf.Clamp(total - remaining, 0f, total);
            Place();
            foreach (var trail in GetComponentsInChildren<TrailRenderer>(true)) trail.Clear();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Place();
            if (_age >= _seconds) Destroy(gameObject);
        }

        private void Place()
        {
            float t = Mathf.Clamp01(_age / _seconds);
            Vector3 next = Vector3.LerpUnclamped(_start, _target, t * t);
            transform.position = next;
            Vector3 along = (_target - _start).normalized;
            if (along.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(along);
        }
    }
}
