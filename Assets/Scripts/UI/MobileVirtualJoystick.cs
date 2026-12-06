using Aaravali.Lite.Gameplay;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.EventSystems;

namespace Aaravali.Lite.UI
{
    /// <summary>UGUI virtual joystick. Assign its background and handle RectTransforms.</summary>
    public sealed class MobileVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private MobilePlayerMovementInput movementInput;
        [SerializeField, Min(1f)] private float movementRadius = 65f;

        public Vector2 Value { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            HudDraggableControl hudControl = GetComponent<HudDraggableControl>();
            if ((hudControl != null && hudControl.IsDraggable) || background == null || handle == null || ResolveMovementInput() == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                return;

            Vector2 centered = localPoint - background.rect.center;
            Value = Vector2.ClampMagnitude(centered / Mathf.Max(1f, movementRadius), 1f);
            handle.anchoredPosition = Value * movementRadius;
            movementInput.SetMoveInput(Value);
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

        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            MobilePlayerMovementInput input = ResolveMovementInput();
            if (input != null) input.ClearMoveInput();
        }
    }
}
