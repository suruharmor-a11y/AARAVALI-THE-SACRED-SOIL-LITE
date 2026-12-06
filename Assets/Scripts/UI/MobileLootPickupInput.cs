using Aaravali.Lite.Gameplay;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>Mobile interaction button bridge for nearby world loot.</summary>
    public sealed class MobileLootPickupInput : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField, Min(1f)] private float interactionRayDistance = 4f;
        [SerializeField] private LayerMask lootLayerMask = ~0;

        public void PickupPressed()
        {
            Camera cameraToUse = aimCamera != null ? aimCamera : Camera.main;
            if (cameraToUse == null) return;

            Ray ray = new Ray(cameraToUse.transform.position, cameraToUse.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, interactionRayDistance,
                    lootLayerMask, QueryTriggerInteraction.Collide))
                return;

            WorldLootPickup pickup = hit.collider.GetComponentInParent<WorldLootPickup>();
            if (pickup != null && pickup.IsSpawned && !pickup.IsCollected)
                pickup.RequestPickup();
        }
    }
}
