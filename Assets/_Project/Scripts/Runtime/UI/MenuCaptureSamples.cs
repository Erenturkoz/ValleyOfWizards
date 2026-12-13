using BuyucuArena.Spells;
using UnityEngine;
using UIElements = UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// References to the in-match screens (HUD, skill tree, lobby/countdown, results) and the sample
    /// spell data so the dev-only <c>MenuCapture</c> tool can render them with sample values over the
    /// menu vignette, without starting a network session. Data only; nothing reads it in a normal run.
    /// </summary>
    public sealed class MenuCaptureSamples : MonoBehaviour
    {
        /// <summary>One look of the dash box: which class, how many of its charges are ready, how far the next one is.</summary>
        [System.Serializable]
        public struct DashSample
        {
            public byte kit;
            public int charges;
            public int maxCharges;
            [Range(0f, 1f)] public float recharge;
            public float seconds;

            public DashSample(byte kit, int charges, int maxCharges, float recharge, float seconds)
            {
                this.kit = kit;
                this.charges = charges;
                this.maxCharges = maxCharges;
                this.recharge = recharge;
                this.seconds = seconds;
            }
        }

        /// <summary>
        /// 0: Ateş ready, 1: Ateş empty, then one shot each: Su at 1 of 2 charges, Su ready (2 of 2), Buz empty.
        /// The first two are used for the three Ateş HUD shots; the rest get their own picture.
        /// </summary>
        public DashSample[] dashSamples =
        {
            new DashSample(0, 1, 1, 1f, 0f),
            new DashSample(0, 0, 1, 0.35f, 1.3f),
            new DashSample(3, 1, 2, 0.45f, 1.3f),
            new DashSample(3, 2, 2, 1f, 0f),
            new DashSample(1, 0, 1, 0.7f, 0.7f),
        };

        public UIElements.VisualTreeAsset hud;
        public UIElements.VisualTreeAsset skillTree;
        public UIElements.VisualTreeAsset lobby;
        public UIElements.VisualTreeAsset results;
        public SpellCatalog spells;
        /// <summary>Kit whose tree and spells the samples show (Ateş).</summary>
        public SpellKit sampleKit;
        /// <summary>Ateş, Buz, Fırtına, Su, Toprak kits for the lobby class panel sample.</summary>
        public SpellKit[] kits = new SpellKit[ClassPalette.KitCount];
    }
}
