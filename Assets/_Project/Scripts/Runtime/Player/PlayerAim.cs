using UnityEngine;

namespace BuyucuArena.Player
{
    public sealed class PlayerAim : MonoBehaviour
    {
        [SerializeField] private LayerMask aimMask = Physics.DefaultRaycastLayers;

        public Vector3 AimPoint
        {
            get
            {
                var camera = Camera.main;
                var ray = camera != null
                    ? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                    : new Ray(transform.position + Vector3.up * 1.4f, transform.forward);
                Vector3 point = ray.GetPoint(100f);
                float minimumDistance = Vector3.Dot(transform.position - ray.origin, ray.direction);
                float nearest = 100f;
                foreach (var hit in Physics.RaycastAll(ray, 100f, aimMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance < minimumDistance || hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest)
                        continue;
                    nearest = hit.distance;
                    point = hit.point;
                }
                return point;
            }
        }
    }
}
