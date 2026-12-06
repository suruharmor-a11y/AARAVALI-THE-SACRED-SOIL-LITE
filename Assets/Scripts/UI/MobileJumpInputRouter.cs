using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>Scene-Canvas jump button router that resolves the local player at click time.</summary>
    public sealed class MobileJumpInputRouter : MonoBehaviour
    {
        public void JumpPressed()
        {
            NetworkManager manager = NetworkManager.Singleton;
            NetworkObject player = manager != null && manager.LocalClient != null
                ? manager.LocalClient.PlayerObject : null;
            if (player == null) return;

            MobilePlayerMovementInput input = player.GetComponent<MobilePlayerMovementInput>();
            if (input != null) input.JumpPressed();
        }
    }
}
