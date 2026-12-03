using System;
using Steamworks;
using UnityEngine;

namespace BuyucuArena.Steam
{
    /// <summary>
    /// Starts the Steam API if Steam is running. Never throws: when Steam is closed or
    /// missing, IsReady stays false and the game falls back to local networking.
    /// </summary>
    public sealed class SteamBootstrap : MonoBehaviour
    {
        public static bool IsReady { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsReady = false;

        public bool TryInitialize()
        {
            if (IsReady)
                return true;

            try
            {
                if (!Packsize.Test() || !DllCheck.Test())
                {
                    Debug.LogWarning("[Steam] Steamworks binaries are invalid for this platform.");
                    return false;
                }
                IsReady = SteamAPI.Init();
            }
            catch (DllNotFoundException e)
            {
                Debug.LogWarning($"[Steam] steam_api64.dll could not be loaded: {e.Message}");
                IsReady = false;
            }

            if (!IsReady)
                Debug.LogWarning("[Steam] Steam is not running; using local networking.");
            return IsReady;
        }

        private void Update()
        {
            if (IsReady)
                SteamAPI.RunCallbacks();
        }

        private void OnDestroy()
        {
            if (!IsReady)
                return;
            SteamAPI.Shutdown();
            IsReady = false;
        }
    }
}
