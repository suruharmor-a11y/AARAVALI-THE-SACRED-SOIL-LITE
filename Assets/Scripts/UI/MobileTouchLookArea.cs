using Aaravali.Lite.Gameplay;
using UnityEngine;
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
            previousPosition = eventData.position;
            tracking = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!tracking || movementInput == null) return;
            Vector2 delta = (eventData.position - previousPosition) * sensitivity;
            previousPosition = eventData.position;
            movementInput.SetLookInput(delta);
        }

        private void OnDisable() => tracking = false;
    }
}
