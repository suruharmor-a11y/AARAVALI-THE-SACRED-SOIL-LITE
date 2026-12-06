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
        private bool sprinting;
        private bool autoSprint;
        private bool crouched;
        private bool prone;
        private sbyte peekDirection;
        private bool stanceDirty = true;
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
        public void SetSprint(bool value) { sprinting = value; SendStance(); }
        public void ToggleSprint() { autoSprint = false; sprinting = !sprinting; SendStance(); }
        public void ToggleAutoSprint() { autoSprint = !autoSprint; sprinting = autoSprint && moveInput.y > 0.8f; SendStance(); }
        public void ToggleCrouch() { crouched = !crouched; if (crouched) prone = false; SendStance(); }
        public void ToggleProne() { prone = !prone; if (prone) { crouched = false; sprinting = false; } SendStance(); }
        public void SetPeek(sbyte direction) { peekDirection = (sbyte)Mathf.Clamp(direction, -1, 1); SendStance(); }
        public void ClearMoveInput() => moveInput = Vector2.zero;

        private void SendStance() => stanceDirty = true;

        private void Update()
        {
            if (movement == null || playerNetworkObject == null ||
                !playerNetworkObject.IsSpawned || !playerNetworkObject.IsOwner)
                return;
            if (Time.unscaledTime < nextSendTime) return;

            nextSendTime = Time.unscaledTime + Mathf.Max(0.02f, sendInterval);
            if (cameraRig != null) cameraYaw = cameraRig.CurrentYaw;
            if (autoSprint)
            {
                bool shouldSprint = moveInput.y > 0.8f && !crouched && !prone;
                if (sprinting != shouldSprint)
                {
                    sprinting = shouldSprint;
                    stanceDirty = true;
                }
            }
            movement.SubmitInput(moveInput, cameraYaw, jumpQueued);
            if (stanceDirty)
            {
                movement.SubmitStance(sprinting, crouched, prone, peekDirection);
                stanceDirty = false;
            }
            jumpQueued = false;
        }
    }
}
