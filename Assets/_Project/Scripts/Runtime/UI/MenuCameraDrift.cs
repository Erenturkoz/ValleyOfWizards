using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Slow, subtle hand-held drift for the main menu vignette camera: a few centimetres of sway and
    /// under a degree of turn around the pose it starts in. Uses unscaled time, so a paused or
    /// hit-stopped time scale never freezes the menu.
    /// </summary>
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] private Vector3 positionAmplitude = new Vector3(0.18f, 0.08f, 0.12f);
        [SerializeField] private Vector2 angleAmplitude = new Vector2(0.5f, 0.8f);
        [SerializeField] private float speed = 1f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            float t = Time.unscaledTime * speed;
            // Incommensurate frequencies so the motion never visibly loops.
            var offset = new Vector3(
                Mathf.Sin(t * 0.13f) * positionAmplitude.x,
                Mathf.Sin(t * 0.21f + 1.3f) * positionAmplitude.y,
                Mathf.Sin(t * 0.09f + 2.1f) * positionAmplitude.z);
            float pitch = Mathf.Sin(t * 0.17f + 0.7f) * angleAmplitude.x;
            float yaw = Mathf.Sin(t * 0.11f + 2.9f) * angleAmplitude.y;
            transform.localPosition = _basePosition + _baseRotation * offset;
            transform.localRotation = _baseRotation * Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
