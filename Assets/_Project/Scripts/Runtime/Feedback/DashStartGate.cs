using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// When a remote player's dash look (effect and pose) may begin. The event reaches a pure client a few ticks before
    /// the smoothed body starts to move, so the look waits until the graphics move along the heading, and starts anyway
    /// after a timeout. The graphics lag behind, so a player who dashes back the way they came (or against a knockback)
    /// is still shown ahead of the start point: the gate therefore also asks for real progress from the rearmost point
    /// seen since arming. The owner never waits. Shared by DashVisuals and PlayerAnimationDriver.
    /// </summary>
    public struct DashStartGate
    {
        public const float MovedMetres = 0.2f;
        public const float TimeoutSeconds = 0.5f;

        private float _rearmost;

        public static DashStartGate Armed() => new() { _rearmost = float.PositiveInfinity };

        /// <summary>Call once per frame with the graphics' distance past the start point along the heading.</summary>
        public bool ShouldStart(float elapsedSeconds, float alongMetres)
        {
            _rearmost = Mathf.Min(_rearmost, alongMetres);
            return elapsedSeconds >= TimeoutSeconds ||
                (alongMetres >= MovedMetres && alongMetres - _rearmost >= MovedMetres);
        }
    }
}
