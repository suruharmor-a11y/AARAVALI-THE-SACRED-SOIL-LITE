using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Server-authoritative network door with range validation and replicated open state.</summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkDoorInteractable : NetworkBehaviour
    {
        [SerializeField] private float openAngle = 95f;
        [SerializeField, Min(1f)] private float interactionRange = 3.5f;
        [SerializeField, Min(1f)] private float rotationSpeed = 240f;
        public readonly NetworkVariable<bool> IsOpen = new(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private Quaternion closedRotation;
        private Quaternion openRotation;

        private void Awake()
        {
            closedRotation = transform.localRotation;
            openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        }

        public void RequestToggle()
        {
            if (IsSpawned) ToggleRequestRpc();
        }

        [Rpc(SendTo.Server)]
        private void ToggleRequestRpc(RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || NetworkManager.Singleton == null) return;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(
                    rpcParams.Receive.SenderClientId, out NetworkClient client)) return;
            NetworkObject player = client.PlayerObject;
            if (player == null || !player.IsSpawned ||
                Vector3.Distance(player.transform.position, transform.position) > interactionRange) return;
            IsOpen.Value = !IsOpen.Value;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;
            Quaternion target = IsOpen.Value ? openRotation : closedRotation;
            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation, target, rotationSpeed * Time.deltaTime);
        }
    }
}
