using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Purely visual hit-stop: pins a model pivot in world space for a short time, then eases it
    /// back onto its parent. The pivot is a child of the NetworkObject's graphical object, so
    /// FishNet keeps smoothing the parent untouched; this only offsets the child, after the
    /// smoother has run (LateUpdate, late execution order). Never touches Time.timeScale,
    /// ticks or network state. Disabled while idle, so it costs nothing between hits.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class HitStop : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.01f)] private float catchUpSeconds = 0.08f;
        [Tooltip("If the parent moved further than this while frozen (e.g. respawn teleport), snap instead of easing.")]
        [SerializeField, Min(0f)] private float maxCatchUpDistance = 2f;

        private Vector3 _restLocalPosition;
        private Quaternion _restLocalRotation;
        private Vector3 _frozenPosition;
        private Quaternion _frozenRotation;
        private Vector3 _catchUpFromPosition;
        private Quaternion _catchUpFromRotation;
        private float _freezeEndTime;
        private float _catchUpEndTime;
        private bool _frozen;
        private bool _hasRestPose;

        public Transform Target => target;

        private void Awake()
        {
            enabled = false;
            // No fallback to our own transform: on the player that is the networked root.
            if (target == null || target == transform)
            {
                Debug.LogWarning($"[HitStop] No model pivot assigned on {name}; hit-stop disabled.", this);
                return;
            }
            _restLocalPosition = target.localPosition;
            _restLocalRotation = target.localRotation;
            _hasRestPose = true;
        }

        /// <summary>Freezes the model where it is now for <paramref name="seconds"/>.</summary>
        public void Play(float seconds)
        {
            if (!_hasRestPose || seconds <= 0f || !gameObject.activeInHierarchy)
                return;

            float now = Time.unscaledTime;
            if (!_frozen)
            {
                // Freeze at the pose currently on screen (mid catch-up included).
                _frozenPosition = target.position;
                _frozenRotation = target.rotation;
                _frozen = true;
            }
            _freezeEndTime = Mathf.Max(_freezeEndTime, now + seconds);
            enabled = true;
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (_frozen)
            {
                if (now < _freezeEndTime)
                {
                    target.SetPositionAndRotation(_frozenPosition, _frozenRotation);
                    return;
                }

                _frozen = false;
                _catchUpFromPosition = target.localPosition;
                _catchUpFromRotation = target.localRotation;
                _catchUpEndTime = now + catchUpSeconds;

                if ((_catchUpFromPosition - _restLocalPosition).sqrMagnitude > maxCatchUpDistance * maxCatchUpDistance)
                {
                    Finish();
                    return;
                }
            }

            float remaining = _catchUpEndTime - now;
            if (remaining <= 0f)
            {
                Finish();
                return;
            }

            float t = 1f - remaining / catchUpSeconds;
            t = t * t * (3f - 2f * t); // smoothstep
            target.SetLocalPositionAndRotation(
                Vector3.LerpUnclamped(_catchUpFromPosition, _restLocalPosition, t),
                Quaternion.SlerpUnclamped(_catchUpFromRotation, _restLocalRotation, t));
        }

        private void Finish()
        {
            ResetPose();
            enabled = false;
        }

        private void OnDisable() => ResetPose();

        private void ResetPose()
        {
            _frozen = false;
            _freezeEndTime = 0f;
            if (_hasRestPose && target != null)
                target.SetLocalPositionAndRotation(_restLocalPosition, _restLocalRotation);
        }
    }
}
