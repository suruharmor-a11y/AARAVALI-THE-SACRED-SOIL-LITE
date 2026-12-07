using System.Collections.Generic;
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
        private readonly Dictionary<ulong, float> nextInteractionAt = new();
        private const float InteractionCooldown = 0.35f;

        private void Awake()
        {
            openAngle = Mathf.Clamp(openAngle, -180f, 180f);
            interactionRange = Mathf.Clamp(interactionRange, 0.5f, 8f);
            rotationSpeed = Mathf.Clamp(rotationSpeed, 1f, 720f);
            closedRotation = transform.localRotation;
            openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        }

        public override void OnNetworkDespawn() => nextInteractionAt.Clear();

        public void RequestToggle()
        {
            if (IsSpawned) ToggleRequestRpc();
        }

        [Rpc(SendTo.Server)]
        private void ToggleRequestRpc(RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || NetworkManager.Singleton == null) return;
            ulong senderId = rpcParams.Receive.SenderClientId;
            if (nextInteractionAt.TryGetValue(senderId, out float nextAllowed) && Time.time < nextAllowed) return;
            nextInteractionAt[senderId] = Time.time + InteractionCooldown;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(senderId, out NetworkClient client)) return;
            NetworkObject player = client.PlayerObject;
            if (player == null || !player.IsSpawned ||
                Vector3.Distance(player.transform.position, transform.position) > interactionRange) return;
            PlayerHealthArmorSystem health = player.GetComponent<PlayerHealthArmorSystem>();
            CharacterController playerController = player.GetComponent<CharacterController>();
            if (health == null || health.IsEliminated.Value || playerController == null || !playerController.enabled) return;
            Vector3 eye = player.transform.position + Vector3.up * 1.35f;
            Vector3 delta = transform.position - eye;
            if (Physics.Raycast(eye, delta.normalized, out RaycastHit obstruction,
                    delta.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider.GetComponentInParent<NetworkDoorInteractable>() != this) return;
            nextInteractionAt[senderId] = Time.time + InteractionCooldown;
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
