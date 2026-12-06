using UnityEngine;
using UIElements = UnityEngine.UIElements;

namespace BuyucuArena.UI
{
    /// <summary>
    /// References to the in-match screens (HUD, lobby/countdown, results) so the dev-only
    /// <c>MenuCapture</c> tool can render them with sample values over the menu vignette, without
    /// starting a network session. Data only; nothing reads it in a normal run.
    /// </summary>
    public sealed class MenuCaptureSamples : MonoBehaviour
    {
        public UIElements.VisualTreeAsset hud;
        public UIElements.VisualTreeAsset lobby;
        public UIElements.VisualTreeAsset results;
    }
}
