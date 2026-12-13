namespace BuyucuArena.UI
{
    /// <summary>Text and visibility rules for the HUD badges and slot highlights.</summary>
    public static class HudBadgeRules
    {
        public static bool ShowPointsBadge(int unspentPoints, bool playerPanelVisible, bool dead, bool treeOpen) =>
            unspentPoints > 0 && (playerPanelVisible || dead) && !treeOpen;

        public static string PointsText(int points) => points == 1 ? "1 yetenek puanı" : points + " yetenek puanı";

        /// <summary>A slot flashes when it leaves cooldown for ready; first sight of a slot never flashes.</summary>
        public static bool ShouldFlashReady(string previousState, string state) =>
            previousState == "cooling" && state == "ready";
    }
}
