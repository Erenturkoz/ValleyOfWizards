using System;
using System.Collections.Generic;
using System.Globalization;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Slot order, key labels and unlock levels shared by the HUD and the skill tree screen.</summary>
    public static class SpellSlots
    {
        public const int Count = 6;
        public const int Ultimate = 5;

        /// <summary>Short key chips on the HUD.</summary>
        public static readonly string[] ShortKeys = { "Sol", "Sağ", "Q", "E", "F", "R" };

        /// <summary>Full key names (tree column headers, tooltips).</summary>
        public static readonly string[] Keys = { "Sol tık", "Sağ tık", "Q", "E", "F", "R" };

        public static int UnlockLevel(int slot) => slot == Ultimate
            ? ProgressionRules.UltimateLevel
            : slot >= 0 && slot < ProgressionRules.SlotUnlockLevels.Count ? ProgressionRules.SlotUnlockLevels[slot] : int.MaxValue;

        /// <summary>"Q — Level 3": shown where a whole slot is still locked.</summary>
        public static string LockText(int slot) => Keys[slot] + " — Level " + UnlockLevel(slot);
    }

    /// <summary>
    /// What one HUD slot shows: key chip, icon or lock, cooldown sweep and seconds. Plain data so
    /// it can be tested without a player; HudSlotView paints it.
    /// </summary>
    public readonly struct HudSlotViewModel
    {
        private static readonly string[] LockLabels = BuildLockLabels();
        private static readonly string[] TenthsLabels = BuildTenthsLabels();
        private static readonly Dictionary<int, string> WholeLabels = BuildWholeLabels();

        private static string[] BuildLockLabels()
        {
            var labels = new string[SpellSlots.Count];
            for (int slot = 0; slot < labels.Length; slot++) labels[slot] = "Lv " + SpellSlots.UnlockLevel(slot);
            return labels;
        }

        private static string[] BuildTenthsLabels()
        {
            var labels = new string[101];
            labels[0] = string.Empty;
            for (int tenths = 1; tenths < labels.Length; tenths++)
                labels[tenths] = (tenths / 10) + "," + (tenths % 10);
            return labels;
        }

        private static Dictionary<int, string> BuildWholeLabels()
        {
            // Warm the gameplay range once; longer custom cooldowns are memoized on first use.
            var labels = new Dictionary<int, string>();
            for (int seconds = 10; seconds <= 120; seconds++)
                labels.Add(seconds * 10, seconds.ToString(CultureInfo.InvariantCulture));
            return labels;
        }

        public int Slot { get; }
        public string Key { get; }
        public bool Locked { get; }
        /// <summary>"Lv 7" on a locked slot, otherwise empty.</summary>
        public string LockLabel { get; }
        /// <summary>Unlocked but no spell yet (Q/E/F before a spell is chosen in the tree).</summary>
        public bool Empty { get; }
        public string Name { get; }
        public Sprite Icon { get; }
        /// <summary>0 = ready, 1 = just cast (fraction of the cooldown still to go).</summary>
        public float CooldownFraction { get; }
        /// <summary>Seconds left: "12", "3,4"; empty when ready.</summary>
        public string CooldownText { get; }
        public bool OnCooldown => CooldownText.Length > 0;
        /// <summary>Ready by cooldown but not enough energy: shown pale blue.</summary>
        public bool Unaffordable { get; }

        public const string StateLocked = "locked", StateEmpty = "empty", StateCooling = "cooling",
            StateNoPower = "nopower", StateReady = "ready";

        public string State => Locked ? StateLocked : Empty ? StateEmpty : OnCooldown ? StateCooling
            : Unaffordable ? StateNoPower : StateReady;

        private HudSlotViewModel(int slot, bool locked, bool empty, string name, Sprite icon, float fraction, string text,
            bool unaffordable = false)
        {
            Slot = slot;
            Key = SpellSlots.ShortKeys[slot];
            Locked = locked;
            LockLabel = locked ? LockLabels[slot] : string.Empty;
            Empty = empty;
            Name = name;
            Icon = icon;
            CooldownFraction = fraction;
            CooldownText = text;
            Unaffordable = unaffordable && !locked && !empty && text.Length == 0;
        }

        /// <param name="remaining">Seconds of cooldown left.</param>
        /// <param name="total">Length of the cooldown currently running (largest remaining seen since it started).</param>
        public static HudSlotViewModel Create(int slot, int level, SpellDefinition spell, float remaining, float total,
            bool affordable = true)
        {
            if (slot < 0 || slot >= SpellSlots.Count) throw new ArgumentOutOfRangeException(nameof(slot));
            bool locked = !SkillTreeRules.SlotUnlocked(slot, level);
            if (locked) return new HudSlotViewModel(slot, true, false, string.Empty, null, 0f, string.Empty);
            if (spell == null) return new HudSlotViewModel(slot, false, true, string.Empty, null, 0f, string.Empty);
            string text = CooldownLabel(remaining);
            float fraction = text.Length == 0 ? 0f : Mathf.Clamp01(remaining / Mathf.Max(total, remaining, 0.01f));
            return new HudSlotViewModel(slot, false, false, spell.DisplayName ?? string.Empty, spell.Icon, fraction, text, !affordable);
        }

        /// <summary>Whole seconds from 10 up, one decimal (Turkish comma) below.</summary>
        public static string CooldownLabel(float remaining)
        {
            if (remaining <= 0.05f) return string.Empty;
            if (remaining < 10f) return TenthsLabels[Mathf.CeilToInt(remaining * 10f)];
            int seconds = Mathf.CeilToInt(remaining);
            int tenths = seconds * 10;
            if (!WholeLabels.TryGetValue(tenths, out string label))
            {
                label = seconds.ToString(CultureInfo.InvariantCulture);
                WholeLabels.Add(tenths, label);
            }
            return label;
        }
    }
}
