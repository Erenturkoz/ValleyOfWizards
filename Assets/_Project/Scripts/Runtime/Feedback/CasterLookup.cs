using System.Collections.Generic;
using BuyucuArena.Player;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Finds the player object of a client id on this client without any network data: remote
    /// ground casts only carry the target point, so the caster is looked up by owner id.
    /// Cached; a miss rescans the scene once.
    /// </summary>
    public static class CasterLookup
    {
        private static readonly Dictionary<int, PlayerCaster> Cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Cache.Clear();

        public static bool TryFind(int clientId, out PlayerCaster caster)
        {
            if (Cache.TryGetValue(clientId, out caster) && caster != null) return true;
            Cache.Remove(clientId);
            foreach (var candidate in Object.FindObjectsByType<PlayerCaster>(FindObjectsSortMode.None))
            {
                if (candidate == null || !candidate.Owner.IsValid) continue;
                Cache[candidate.Owner.ClientId] = candidate;
            }
            return Cache.TryGetValue(clientId, out caster) && caster != null;
        }
    }
}
