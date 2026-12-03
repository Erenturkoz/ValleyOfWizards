using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Handle on a cosmetic effect instance so it can be reused instead of re-instantiated:
    /// play, stop (letting live particles fade), and resize ground effects to a radius.
    /// Effects are authored for radius 1 m: <see cref="SetRadius"/> scales the listed meshes on
    /// X/Z and the listed particle shapes and emission rates, never particle sizes.
    /// Everything is cached once in Awake; nothing here allocates afterwards.
    /// </summary>
    public sealed class PooledEffect : MonoBehaviour
    {
        [Tooltip("Static meshes (rings, discs, shells) that are hidden when the effect stops.")]
        [SerializeField] private Renderer[] meshes;
        [Tooltip("Transforms scaled on X/Z by the radius (authored at radius 1).")]
        [SerializeField] private Transform[] radialTransforms;
        [Tooltip("Particle systems whose shape radius and emission rate follow the radius.")]
        [SerializeField] private ParticleSystem[] radialSystems;
        [Tooltip("Seconds a one-shot effect needs to finish; also the fade-out time after Stop.")]
        [SerializeField, Min(0.05f)] private float lifetime = 1.5f;

        private ParticleSystem[] _systems;
        private Vector3[] _baseScales;
        private float[] _baseShapeRadii;
        private float[] _baseRates;
        private bool _cached;

        /// <summary>Prefab this instance was made from; set by the pool that owns it.</summary>
        public GameObject Source { get; set; }
        public float Lifetime => lifetime;

        private void Awake() => Cache();

        private void Cache()
        {
            if (_cached)
                return;
            _cached = true;
            _systems = GetComponentsInChildren<ParticleSystem>(true);
            meshes ??= System.Array.Empty<Renderer>();
            radialTransforms ??= System.Array.Empty<Transform>();
            radialSystems ??= System.Array.Empty<ParticleSystem>();

            _baseScales = new Vector3[radialTransforms.Length];
            for (int i = 0; i < radialTransforms.Length; i++)
                _baseScales[i] = radialTransforms[i] != null ? radialTransforms[i].localScale : Vector3.one;

            _baseShapeRadii = new float[radialSystems.Length];
            _baseRates = new float[radialSystems.Length];
            for (int i = 0; i < radialSystems.Length; i++)
            {
                if (radialSystems[i] == null)
                    continue;
                _baseShapeRadii[i] = radialSystems[i].shape.radius;
                _baseRates[i] = radialSystems[i].emission.rateOverTimeMultiplier;
            }
        }

        /// <summary>Restarts every particle system and shows the meshes.</summary>
        public void Play()
        {
            Cache();
            for (int i = 0; i < meshes.Length; i++)
                if (meshes[i] != null) meshes[i].enabled = true;
            for (int i = 0; i < _systems.Length; i++)
            {
                if (_systems[i] == null)
                    continue;
                _systems[i].Clear(false);
                _systems[i].Play(false);
            }
        }

        /// <summary>
        /// Stops emitting and hides the meshes. With <paramref name="clear"/> live particles vanish
        /// at once; otherwise they finish their lifetime (at most <see cref="Lifetime"/>).
        /// </summary>
        public void Stop(bool clear)
        {
            Cache();
            for (int i = 0; i < meshes.Length; i++)
                if (meshes[i] != null) meshes[i].enabled = false;
            var behaviour = clear ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting;
            for (int i = 0; i < _systems.Length; i++)
                if (_systems[i] != null) _systems[i].Stop(false, behaviour);
        }

        /// <summary>Resizes ground effects authored at radius 1 m. Particle sizes are untouched.</summary>
        public void SetRadius(float radius)
        {
            Cache();
            radius = Mathf.Max(0.01f, radius);
            for (int i = 0; i < radialTransforms.Length; i++)
            {
                if (radialTransforms[i] == null)
                    continue;
                Vector3 s = _baseScales[i];
                radialTransforms[i].localScale = new Vector3(s.x * radius, s.y, s.z * radius);
            }
            for (int i = 0; i < radialSystems.Length; i++)
            {
                var system = radialSystems[i];
                if (system == null)
                    continue;
                var shape = system.shape;
                shape.radius = _baseShapeRadii[i] * radius;
                var emission = system.emission;
                // Keep density constant over the disc area.
                emission.rateOverTimeMultiplier = _baseRates[i] * radius * radius;
                var main = system.main;
                int needed = Mathf.CeilToInt(emission.rateOverTimeMultiplier * main.startLifetime.constantMax) + 8;
                if (main.maxParticles < needed)
                    main.maxParticles = needed;
            }
        }
    }
}
