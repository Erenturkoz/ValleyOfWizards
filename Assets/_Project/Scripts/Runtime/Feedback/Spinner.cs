using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Spins its transform around local Y. Cosmetic (stun stars, flame columns, the main menu's
    /// arcane circle). <c>unscaledTime</c> keeps menu decoration turning when time scale changes.
    /// </summary>
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 180f;
        [SerializeField] private bool unscaledTime;

        private void Update()
        {
            float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(0f, degreesPerSecond * dt, 0f, Space.Self);
        }
    }
}
