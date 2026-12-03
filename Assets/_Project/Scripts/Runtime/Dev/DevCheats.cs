#if UNITY_EDITOR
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
            if (Keyboard.current == null || !Keyboard.current.kKey.wasPressedThisFrame)
                return;

            var manager = InstanceFinder.NetworkManager;
            if (manager == null || !manager.ServerManager.Started)
                return;

            var spawned = manager.ServerManager.Objects.Spawned;
            NetworkPlayerMotor host = null;
            foreach (var obj in spawned.Values)
            {
                if (obj.Owner.IsLocalClient && obj.TryGetComponent(out NetworkPlayerMotor motor))
                {
                    host = motor;
                    break;
                }
            }

            foreach (var obj in spawned.Values)
            {
                if (obj.Owner.IsLocalClient || !obj.TryGetComponent(out NetworkPlayerMotor motor))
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
