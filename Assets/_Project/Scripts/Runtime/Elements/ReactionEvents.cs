using System;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Elements
{
    /// <summary>Scene-owned reaction notifications, independent of player lifetimes.</summary>
    public sealed class ReactionEvents : NetworkBehaviour
    {
        public static event Action<byte, Vector3, int, int> OnReaction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => OnReaction = null;

        [ObserversRpc]
        public void RpcReaction(byte reactionId, Vector3 point, int triggerer, int target)
        {
            OnReaction?.Invoke(reactionId, point, triggerer, target);
        }
    }
}
