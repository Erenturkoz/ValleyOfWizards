// TODO(R1): delete after the post-Task-7 play-test.
#if UNITY_EDITOR
using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Player;
using FishNet;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Dev
{
    public sealed class DevCheats : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var go = new GameObject("DevCheats") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<DevCheats>();
        }

        private void Update()
        {
            if (Keyboard.current == null)
                return;

            bool knockbackPressed = Keyboard.current.kKey.wasPressedThisFrame;
            bool damagePressed = Keyboard.current.lKey.wasPressedThisFrame;
            if (!knockbackPressed && !damagePressed)
                return;

            var manager = InstanceFinder.NetworkManager;
            if (manager == null || !manager.ServerManager.Started)
                return;

            // Hits can despawn objects, so iterate a snapshot of the spawned collection.
            var spawned = new List<FishNet.Object.NetworkObject>(manager.ServerManager.Objects.Spawned.Values);
            NetworkPlayerMotor host = null;
            foreach (var obj in spawned)
            {
                if (obj.Owner.IsLocalClient && obj.TryGetComponent(out NetworkPlayerMotor motor))
                {
                    host = motor;
                    break;
                }
            }

            int hostClientId = manager.ClientManager.Started
                ? manager.ClientManager.Connection.ClientId
                : HitInfo.NoAttacker;
            foreach (var obj in spawned)
            {
                if (obj == null || obj.Owner.IsLocalClient)
                    continue;

                if (damagePressed && hostClientId != HitInfo.NoAttacker && obj.TryGetComponent(out PlayerCombat combat))
                    combat.ServerApplyHit(new HitInfo(hostClientId, 40, Vector3.zero, 0));

                if (!knockbackPressed || obj == null || !obj.IsSpawned || !obj.TryGetComponent(out NetworkPlayerMotor motor))
                    continue;

                Vector3 direction = host != null ? motor.transform.position - host.transform.position : Vector3.zero;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f)
                {
                    direction = -motor.transform.forward;
                    direction.y = 0f;
                }
                motor.ServerApplyKnockback(direction.normalized * 9f);
            }
        }
    }
}
#endif
