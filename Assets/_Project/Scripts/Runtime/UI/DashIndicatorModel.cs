using UnityEngine;

namespace BuyucuArena.UI
{
    public enum DashIndicatorState : byte
    {
        /// <summary>No dash to show (not the owner, or the kit has no dash).</summary>
        Hidden,
        /// <summary>Every charge is ready.</summary>
        Ready,
        /// <summary>At least one charge is ready, another is still recharging (Water at 1 of 2).</summary>
        Partial,
        /// <summary>No charge is ready.</summary>
        Empty
    }

    /// <summary>
    /// What the dash indicator beside the spell slots shows: one pip per charge, the recharge sweep and the
    /// seconds until the next charge. The three visible states differ by pip fill, countdown and shade, never by
    /// colour alone. Plain data so it can be tested without a player; DashIndicatorView paints it.
    /// </summary>
    public readonly struct DashIndicatorModel
    {
        public const string KeyText = "Shift";
        public const string NameText = "Atılma";
        /// <summary>Pips the view builds; Water shows two today, a later plan may give a class three.</summary>
        public const int MaxPips = 3;

        public DashIndicatorState State { get; }
        public int Charges { get; }
        public int MaxCharges { get; }
        /// <summary>Part of the wait for the next charge still to go: 0 = ready, 1 = just spent.</summary>
        public float SweepFraction { get; }
        /// <summary>Seconds until the next charge ("1,4"); empty when every charge is ready.</summary>
        public string TimeText { get; }

        public bool PipFilled(int index) => index < Charges;
        public bool PipVisible(int index) => index < MaxCharges;

        private DashIndicatorModel(DashIndicatorState state, int charges, int maxCharges, float sweep, string time)
        {
            State = state;
            Charges = charges;
            MaxCharges = maxCharges;
            SweepFraction = sweep;
            TimeText = time;
        }

        public static DashIndicatorModel Hidden => new(DashIndicatorState.Hidden, 0, 0, 0f, string.Empty);

        /// <param name="rechargeFraction">0 = the next charge was just spent, 1 = full.</param>
        /// <param name="rechargeSeconds">Seconds until the next charge.</param>
        public static DashIndicatorModel Create(int charges, int maxCharges, float rechargeFraction, float rechargeSeconds)
        {
            if (maxCharges <= 0) return Hidden;
            maxCharges = Mathf.Min(maxCharges, MaxPips);
            charges = Mathf.Clamp(charges, 0, maxCharges);
            if (charges >= maxCharges)
                return new DashIndicatorModel(DashIndicatorState.Ready, charges, maxCharges, 0f, string.Empty);
            var state = charges == 0 ? DashIndicatorState.Empty : DashIndicatorState.Partial;
            float sweep = 1f - Mathf.Clamp01(rechargeFraction);
            return new DashIndicatorModel(state, charges, maxCharges, sweep, HudSlotViewModel.CooldownLabel(rechargeSeconds));
        }
    }
}
