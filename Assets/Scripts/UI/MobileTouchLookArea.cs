using Aaravali.Lite.Gameplay;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.EventSystems;

namespace Aaravali.Lite.UI
{
    /// <summary>Touch-look surface. Place over the right side of the mobile gameplay screen.</summary>
    public sealed class MobileTouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private MobilePlayerMovementInput movementInput;
        [SerializeField, Min(0.01f)] private float sensitivity = 1f;
        private Vector2 previousPosition;
        private bool tracking;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (GetComponent<HudDraggableControl>() != null && GetComponent<HudDraggableControl>().IsDraggable) return;
            previousPosition = eventData.position;
            tracking = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!tracking || (GetComponent<HudDraggableControl>() != null && GetComponent<HudDraggableControl>().IsDraggable) || ResolveMovementInput() == null) return;
            Vector2 delta = (eventData.position - previousPosition) * sensitivity;
            previousPosition = eventData.position;
            movementInput.SetLookInput(delta);
        }

        private MobilePlayerMovementInput ResolveMovementInput()
        {
            if (movementInput != null) return movementInput;
            NetworkManager manager = NetworkManager.Singleton;
            NetworkObject player = manager != null && manager.LocalClient != null
                ? manager.LocalClient.PlayerObject : null;
            if (player != null) movementInput = player.GetComponent<MobilePlayerMovementInput>();
            return movementInput;
        }

        private void OnDisable() => tracking = false;
    }
}
