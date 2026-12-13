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

        public uint DurationTicks(float delta) => Kind == DashKind.Blink ? 1u :
            (uint)Mathf.Max(1, TickMath.SecondsToTicks(DurationSeconds, delta));
        public uint CooldownTicks(float delta) =>
            (uint)Mathf.Max(1, TickMath.SecondsToTicks(CooldownSeconds, delta));
    }
}
