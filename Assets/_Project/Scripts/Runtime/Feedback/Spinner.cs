using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>Spins its transform around local Y. Cosmetic (stun stars, flame columns).</summary>
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 180f;

        private void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
