using BuyucuArena.UI;
using Steamworks;

namespace BuyucuArena.Networking
{
    public static class PlayerIdentity
    {
        public static string LocalName => ConnectionService.Instance != null && ConnectionService.Instance.IsSteam
            ? SteamFriends.GetPersonaName() : GameSettings.PlayerName;
    }
}
