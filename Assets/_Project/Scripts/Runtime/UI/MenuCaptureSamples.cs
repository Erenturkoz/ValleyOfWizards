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
