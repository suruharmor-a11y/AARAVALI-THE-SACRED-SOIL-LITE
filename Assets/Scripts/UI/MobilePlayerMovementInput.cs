using Aaravali.Lite.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>
    /// Mobile joystick/look bridge. Feed SetMoveInput from a virtual joystick and SetCameraYaw
    /// from the local camera controller; connect jump buttons to JumpPressed.
    /// </summary>
    public sealed class MobilePlayerMovementInput : MonoBehaviour
    {
        [SerializeField] private NetworkPlayerMovement movement;
        [SerializeField] private NetworkObject playerNetworkObject;
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField, Min(0.02f)] private float sendInterval = 0.05f;

        private Vector2 moveInput;
        private float cameraYaw;
        private bool jumpQueued;
        private float nextSendTime;

        private void Awake()
        {
            if (movement == null) movement = GetComponentInParent<NetworkPlayerMovement>();
            if (playerNetworkObject == null) playerNetworkObject = GetComponentInParent<NetworkObject>();
            if (cameraRig == null) cameraRig = GetComponentInParent<ThirdPersonCameraRig>();
        }

        public void SetMoveInput(Vector2 value) => moveInput = Vector2.ClampMagnitude(value, 1f);
        public void SetCameraYaw(float value) => cameraYaw = value;
        public void SetLookInput(Vector2 delta)
        {
            if (cameraRig != null) cameraRig.AddLookInput(delta);
        }
        public void JumpPressed() => jumpQueued = true;
        public void ClearMoveInput() => moveInput = Vector2.zero;

        private void Update()
        {
            if (movement == null || playerNetworkObject == null ||
                !playerNetworkObject.IsSpawned || !playerNetworkObject.IsOwner)
                return;
            if (Time.unscaledTime < nextSendTime) return;

            nextSendTime = Time.unscaledTime + Mathf.Max(0.02f, sendInterval);
            if (cameraRig != null) cameraYaw = cameraRig.CurrentYaw;
            movement.SubmitInput(moveInput, cameraYaw, jumpQueued);
            jumpQueued = false;
        }
    }
}
