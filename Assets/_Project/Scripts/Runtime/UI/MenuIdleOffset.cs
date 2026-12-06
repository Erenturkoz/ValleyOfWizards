using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Main menu vignette Mage: starts its Animator's default (idle) state at a different point and a
    /// slightly different speed, so the three Mages never breathe in lockstep. Purely cosmetic.
    /// </summary>
    public sealed class MenuIdleOffset : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float startTime;
        [SerializeField] private float speed = 1f;

        private void Start()
        {
            var animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = speed;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            animator.Play(state.fullPathHash, 0, startTime);
        }

        public void Configure(float normalizedStart, float playbackSpeed)
        {
            startTime = Mathf.Repeat(normalizedStart, 1f);
            speed = playbackSpeed;
        }
    }
}
