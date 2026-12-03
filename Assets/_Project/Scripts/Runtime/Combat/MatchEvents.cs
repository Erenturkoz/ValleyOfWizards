using System;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Combat
{
    /// <summary>Scene-owned notifications which survive a player's despawn.</summary>
    public sealed class MatchEvents : NetworkBehaviour
    {
        public static event Action<float, int> OnLocalDied;
        public static event Action OnLocalEliminated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnLocalDied = null;
            OnLocalEliminated = null;
        }

        [TargetRpc]
        public void RpcLocalDied(NetworkConnection conn, float respawnSeconds, bool eliminated, int remainingStocks)
        {
            OnLocalDied?.Invoke(respawnSeconds, remainingStocks);
            if (eliminated)
            {
                Debug.Log("Elendin");
                OnLocalEliminated?.Invoke();
            }
        }
    }
}
