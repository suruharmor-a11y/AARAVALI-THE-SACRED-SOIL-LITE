using Aaravali.Lite.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>
    /// Owner-only bridge for on-screen mobile fire/reload buttons.
    /// Connect Unity UI Button OnClick events to FirePressed and ReloadPressed.
    /// Aim direction comes from the assigned gameplay camera.
    /// </summary>
    public sealed class MobileCombatInput : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField] private PlayerCombatSystem combat;
        [SerializeField] private NetworkObject playerNetworkObject;

        private void Awake()
        {
            if (playerNetworkObject == null) playerNetworkObject = GetComponentInParent<NetworkObject>();
            if (combat == null) combat = GetComponentInParent<PlayerCombatSystem>();
        }

        public void FirePressed()
        {
            if (!CanControl()) return;
            Camera cameraToUse = aimCamera != null ? aimCamera : Camera.main;
            if (cameraToUse == null) return;
            combat.RequestFire(cameraToUse.transform.forward);
        }

        public void ReloadPressed()
        {
            if (!CanControl()) return;
            combat.RequestReload();
        }

        private bool CanControl()
        {
            return playerNetworkObject != null && playerNetworkObject.IsSpawned &&
                   playerNetworkObject.IsOwner && combat != null && combat.IsSpawned;
        }
    }
}
