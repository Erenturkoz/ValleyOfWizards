using BuyucuArena.Common;
using BuyucuArena.Elements;
using UnityEngine;

namespace BuyucuArena.Movement
{
    public enum DashKind : byte { Dash, Slide, Blink }

    [CreateAssetMenu(menuName = "Buyucu Arena/Dash Definition", fileName = "Dash")]
    public sealed class DashDefinition : ScriptableObject
    {
        public DashKind Kind;
        public float Distance;
        public float DurationSeconds;
        public float CooldownSeconds;
        public int Charges = 1;
        public float SteerDegreesPerSecond;
        public ZoneDefinition TrailZone;
        public float TrailSpacing;
        public float SlamRadius;
        public int SlamDamage;
        public float SlamKnockback;
        public ElementKind SlamElement;

        [Header("Look (cosmetic, set by FeedbackAssetBuilder)")]
        [Tooltip("Pooled effect that starts with the dash, +Z along its heading; follows the body while the dash runs.")]
        public GameObject Visual;
        [Tooltip("Pooled one-shot where the dash lands: the arrival of a blink, the slam point of the Earth dash.")]
        public GameObject LandVisual;

        public uint DurationTicks(float delta) => Kind == DashKind.Blink ? 1u :
            (uint)Mathf.Max(1, TickMath.SecondsToTicks(DurationSeconds, delta));
        public uint CooldownTicks(float delta, byte percent = 100) =>
            (uint)Mathf.Max(1, TickMath.SecondsToTicks(CooldownSeconds * percent / 100f, delta));
    }
}
