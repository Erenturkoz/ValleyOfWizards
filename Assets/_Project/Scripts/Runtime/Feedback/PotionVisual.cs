using BuyucuArena.Pickups;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// One potion on the ground: a slowly turning, bobbing bottle with a coloured ground glow and light.
    /// Both bottle models exist in the prefab; <see cref="SetKind"/> only toggles children.
    /// </summary>
    public sealed class PotionVisual : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform spin;
        [SerializeField] private GameObject healthModel, energyModel, healthGlow, energyGlow, healthMotes, energyMotes;
        [SerializeField] private Light glowLight;
        [SerializeField] private Color healthLight = new(1f, 0.25f, 0.2f);
        [SerializeField] private Color energyLight = new(0.3f, 0.55f, 1f);
        [SerializeField] private float lightIntensity = 3f;
        [SerializeField] private float baseHeight = 0.55f;
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobSpeed = 2.2f;
        [SerializeField] private float spinDegrees = 70f;

        public const float SmallScale = 0.6f;
        private float _phase;
        private float _age;
        private bool _small;

        private void Awake() => _phase = Random.value * Mathf.PI * 2f;

        private void OnEnable()
        {
            _age = 0f;
            Pose();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Pose();
            spin.Rotate(0f, spinDegrees * Time.deltaTime, 0f, Space.Self);
        }

        private void Pose()
        {
            if (pivot == null) return;
            pivot.localPosition = new Vector3(0f, baseHeight + PickupMotion.Bob(Time.time, _phase, bobAmplitude, bobSpeed), 0f);
            pivot.localScale = Vector3.one * PickupMotion.Pop(_age, PickupMotion.PopSeconds, PickupMotion.PopFrom);
        }

        public void SetKind(PotionKind kind)
        {
            bool health = kind == PotionKind.Health;
            healthModel.SetActive(health);
            energyModel.SetActive(!health);
            healthGlow.SetActive(health);
            energyGlow.SetActive(!health);
            healthMotes.SetActive(health);
            energyMotes.SetActive(!health);
            glowLight.color = health ? healthLight : energyLight;
        }

        public void SetSmall(bool small)
        {
            _small = small;
            transform.localScale = Vector3.one * (small ? SmallScale : 1f);
            glowLight.intensity = lightIntensity * (_small ? 0.5f : 1f);
        }
    }
}
