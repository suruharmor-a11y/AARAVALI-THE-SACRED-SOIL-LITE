using Aaravali.Lite.Gameplay;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>Ray-based mobile interaction for network doors and world objects.</summary>
    public sealed class MobileInteractInput : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float interactDistance = 4f;
        [SerializeField] private LayerMask interactMask = ~0;

        public void InteractPressed()
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward,
                    out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Ignore))
                return;
            NetworkDoorInteractable door = hit.collider.GetComponentInParent<NetworkDoorInteractable>();
            if (door != null && door.IsSpawned)
                door.RequestToggle();
        }
    }
}
