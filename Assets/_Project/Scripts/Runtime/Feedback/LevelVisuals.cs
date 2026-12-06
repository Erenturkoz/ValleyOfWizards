using BuyucuArena.Player;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Cosmetic level feedback seen by every observer, driven by <see cref="PlayerProgression.Level"/>:
    /// - a short ring + light burst when the level goes up (a bigger variant when a milestone
    ///   level such as 3, 7, 12 or 15 is reached),
    /// - a persistent aura while the real level is at or above <see cref="auraLevel"/>, a stronger
    ///   one at <see cref="auraMaxLevel"/>, so the leader can be spotted from afar.
    /// The level seen in OnStartClient is the baseline: the initial/late-join sync never bursts,
    /// only a later increase does. Effects are instantiated once in Awake and replayed; the light
    /// fade in Update does no allocation. A NetworkBehaviour only for the OnStartClient ordering
    /// guarantee (it runs before the SyncVar's initial OnChange); it has no synced state or RPCs.
    /// </summary>
    [RequireComponent(typeof(PlayerProgression))]
    public sealed class LevelVisuals : NetworkBehaviour
    {
        [SerializeField] private PlayerProgression progression;
        [Tooltip("Transform the effects follow (the smoothed Graphics object). Effects are authored in player space, feet at 0.")]
        [SerializeField] private Transform anchor;

        [Header("Effects (player space, feet at 0)")]
        [SerializeField] private GameObject levelUpEffect;
        [SerializeField] private GameObject milestoneEffect;
        [SerializeField] private GameObject auraEffect;
        [SerializeField] private GameObject auraMaxEffect;

        [Header("Levels")]
        [Tooltip("Reaching any of these levels plays the bigger burst.")]
        [SerializeField] private byte[] milestoneLevels = { 3, 7, 12, 15 };
        [SerializeField] private byte auraLevel = 10;
        [SerializeField] private byte auraMaxLevel = 15;

        [Header("Light burst")]
        [SerializeField] private Color lightColor = new(1f, 0.82f, 0.4f);
        [SerializeField, Min(0f)] private float lightHeight = 1.2f;
        [SerializeField, Min(0f)] private float lightIntensity = 3f;
        [SerializeField, Min(0f)] private float lightRange = 6f;
        [SerializeField, Min(0.05f)] private float lightSeconds = 0.6f;
        [SerializeField, Min(0f)] private float milestoneLightIntensity = 6f;
        [SerializeField, Min(0f)] private float milestoneLightRange = 10f;
        [SerializeField, Min(0.05f)] private float milestoneLightSeconds = 1f;

        private PooledEffect _levelUp;
        private PooledEffect _milestone;
        private PooledEffect _aura;
        private PooledEffect _auraMax;
        private PooledEffect _shownAura;
        private Light _light;
        private float _lightLeft;
        private float _lightDuration;
        private float _lightPeak;
        private byte _baseline;
        private bool _subscribed;

        private void Awake()
        {
            if (progression == null) progression = GetComponent<PlayerProgression>();
            if (anchor == null) anchor = transform;

            var root = new GameObject("LevelFx").transform;
            root.SetParent(anchor, false);
            _levelUp = Spawn(levelUpEffect, root);
            _milestone = Spawn(milestoneEffect, root);
            _aura = Spawn(auraEffect, root);
            _auraMax = Spawn(auraMaxEffect, root);

            var lightGo = new GameObject("LevelLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, lightHeight, 0f);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = lightColor;
            _light.shadows = LightShadows.None;
            _light.intensity = 0f;
            _light.enabled = false;
        }

        private static PooledEffect Spawn(GameObject prefab, Transform parent)
        {
            if (prefab == null)
                return null;
            var go = Instantiate(prefab, parent, false);
            go.name = prefab.name;
            var effect = go.GetComponent<PooledEffect>();
            if (effect == null)
                effect = go.AddComponent<PooledEffect>();
            effect.Stop(true);
            go.SetActive(false);
            return effect;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (progression == null)
                return;
            // Values from the spawn payload are already applied here; the SyncVar's cached
            // initial OnChange fires after every OnStartClient, so it compares equal and is ignored.
            _baseline = progression.Level.Value;
            ShowAura(_baseline, immediate: true);
            progression.Level.OnChange += HandleLevelChanged;
            _subscribed = true;
        }

        public override void OnStopClient()
        {
            if (_subscribed && progression != null)
                progression.Level.OnChange -= HandleLevelChanged;
            _subscribed = false;
            HideAll();
            base.OnStopClient();
        }

        private void HandleLevelChanged(byte previous, byte next, bool asServer)
        {
            // Visuals follow the client view. On a host "previous" already equals "next" for the
            // client callback, so compare with our own baseline instead.
            if (asServer)
                return;
            if (next > _baseline)
                PlayLevelUp(ReachesMilestone(_baseline, next));
            _baseline = next;
            ShowAura(next, immediate: false);
        }

        private bool ReachesMilestone(byte from, byte to)
        {
            if (milestoneLevels == null)
                return false;
            for (int i = 0; i < milestoneLevels.Length; i++)
            {
                byte level = milestoneLevels[i];
                if (level > from && level <= to)
                    return true;
            }
            return false;
        }

        private void PlayLevelUp(bool milestone)
        {
            var effect = milestone && _milestone != null ? _milestone : _levelUp;
            if (effect == null)
                effect = _milestone;
            if (effect != null)
            {
                effect.gameObject.SetActive(true);
                effect.Play();
            }

            if (_light == null)
                return;
            _lightPeak = milestone ? milestoneLightIntensity : lightIntensity;
            _lightDuration = milestone ? milestoneLightSeconds : lightSeconds;
            _lightLeft = _lightDuration;
            _light.range = milestone ? milestoneLightRange : lightRange;
            _light.intensity = _lightPeak;
            _light.enabled = _lightPeak > 0f;
        }

        private void ShowAura(byte level, bool immediate)
        {
            PooledEffect want = null;
            if (level >= auraMaxLevel && _auraMax != null)
                want = _auraMax;
            else if (level >= auraLevel)
                want = _aura;
            if (want == _shownAura)
                return;

            if (_shownAura != null)
                _shownAura.Stop(immediate);
            if (want != null)
            {
                want.gameObject.SetActive(true);
                want.Play();
            }
            _shownAura = want;
        }

        private void HideAll()
        {
            if (_levelUp != null) _levelUp.Stop(true);
            if (_milestone != null) _milestone.Stop(true);
            if (_aura != null) _aura.Stop(true);
            if (_auraMax != null) _auraMax.Stop(true);
            _shownAura = null;
            _lightLeft = 0f;
            if (_light != null)
            {
                _light.intensity = 0f;
                _light.enabled = false;
            }
        }

        private void Update()
        {
            if (_lightLeft <= 0f)
                return;
            _lightLeft -= Time.deltaTime;
            if (_lightLeft <= 0f)
            {
                _light.intensity = 0f;
                _light.enabled = false;
                return;
            }
            // Ease-out fade from the peak.
            float k = _lightLeft / _lightDuration;
            _light.intensity = _lightPeak * k * k;
        }
    }
}
