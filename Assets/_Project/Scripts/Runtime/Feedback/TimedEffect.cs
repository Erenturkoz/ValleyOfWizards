using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Lifetime for a fire-and-forget effect instance (spell impacts): emits for
    /// <see cref="playSeconds"/>, lets live particles fade for <see cref="fadeSeconds"/>, then
    /// removes itself. Looping layers therefore end cleanly instead of being cut by a timer.
    /// </summary>
    public sealed class TimedEffect : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float playSeconds = 1.5f;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.5f;

        private ParticleSystem[] _systems;
        private float _age;
        private bool _stopped;

        public float PlaySeconds => playSeconds;
        public float TotalSeconds => playSeconds + fadeSeconds;

        private void Awake() => _systems = GetComponentsInChildren<ParticleSystem>(true);

        private void Update()
        {
            _age += Time.deltaTime;
            if (!_stopped && _age >= playSeconds)
            {
                _stopped = true;
                for (int i = 0; i < _systems.Length; i++)
                    if (_systems[i] != null) _systems[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
            if (_age >= TotalSeconds)
                Destroy(gameObject);
        }
    }
}
