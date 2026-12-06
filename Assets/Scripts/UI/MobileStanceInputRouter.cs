using Aaravali.Lite.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>Canvas-level router for stance and free-look controls; always resolves the current local player.</summary>
    public sealed class MobileStanceInputRouter : MonoBehaviour
    {
        private MobilePlayerMovementInput movementInput;
        private ThirdPersonCameraRig cameraRig;
        private sbyte activePeek;

        public void SprintToggle() { Resolve(); if (movementInput != null) movementInput.ToggleSprint(); }
        public void AutoSprintToggle() { Resolve(); if (movementInput != null) movementInput.ToggleAutoSprint(); }
        public void CrouchToggle() { Resolve(); if (movementInput != null) movementInput.ToggleCrouch(); }
        public void ProneToggle() { Resolve(); if (movementInput != null) movementInput.ToggleProne(); }
        public void PeekLeft() { activePeek = activePeek == -1 ? (sbyte)0 : (sbyte)-1; ApplyPeek(); }
        public void PeekRight() { activePeek = activePeek == 1 ? (sbyte)0 : (sbyte)1; ApplyPeek(); }
        public void PeekRelease() { activePeek = 0; ApplyPeek(); }
        private void ApplyPeek() { Resolve(); if (movementInput != null) movementInput.SetPeek(activePeek); }
        public void FreeLookToggle() { Resolve(); if (cameraRig != null) cameraRig.SetFreeLook(!cameraRig.IsFreeLooking); }

        private void Resolve()
        {
            if (movementInput != null && cameraRig != null) return;
            NetworkManager manager = NetworkManager.Singleton;
            NetworkObject player = manager != null && manager.LocalClient != null
                ? manager.LocalClient.PlayerObject : null;
            if (player == null) return;
            movementInput = player.GetComponent<MobilePlayerMovementInput>();
            cameraRig = player.GetComponent<ThirdPersonCameraRig>();
        }
    }
}
