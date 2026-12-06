using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Drives the cosmetic copy left behind when a character dies: a short white flash, then the
    /// copy's own materials while its Animator plays the death clip, then it destroys itself.
    /// Without an Animator it only flashes (the old frozen stand-in).
    /// </summary>
    public sealed class KillStandIn : MonoBehaviour
    {
        private static readonly int DeathId = Animator.StringToHash("Death");

        private readonly List<Renderer> _renderers = new();
        private readonly List<Material[]> _originals = new();
        private float _restoreTime;
        private bool _flashing;

        public void Play(Material flash, float flashSeconds, Animator animator, float deathSeconds)
        {
            GetComponentsInChildren(true, _renderers);
            if (flash != null && flashSeconds > 0f)
            {
                foreach (var r in _renderers)
                {
                    var materials = r.sharedMaterials;
                    _originals.Add(materials);
                    var white = new Material[materials.Length];
                    for (int i = 0; i < white.Length; i++) white[i] = flash;
                    r.sharedMaterials = white;
                }
                _flashing = true;
                _restoreTime = Time.unscaledTime + flashSeconds;
            }

            bool animated = animator != null && animator.runtimeAnimatorController != null && deathSeconds > 0f;
            if (animated)
            {
                animator.enabled = true;
                animator.SetTrigger(DeathId);
            }
            enabled = _flashing;
            Destroy(gameObject, animated ? Mathf.Max(deathSeconds, flashSeconds) : flashSeconds);
        }

        private void Update()
        {
            if (!_flashing || Time.unscaledTime < _restoreTime) return;
            for (int i = 0; i < _renderers.Count && i < _originals.Count; i++)
                if (_renderers[i] != null) _renderers[i].sharedMaterials = _originals[i];
            _flashing = false;
            enabled = false;
        }
    }
}
