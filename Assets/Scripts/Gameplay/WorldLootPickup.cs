using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum LootPickupType : byte { Ammunition, Armor, Health }

    /// <summary>
    /// Server-authoritative one-use world pickup. Place on a spawned NetworkObject.
    /// A trigger collider may be used for visuals, but collection is explicitly requested
    /// and distance-checked by the server.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class WorldLootPickup : NetworkBehaviour
    {
        [SerializeField] private LootPickupType pickupType = LootPickupType.Ammunition;
        [SerializeField, Min(1)] private int amount = 30;
        [SerializeField, Min(0.5f)] private float pickupRange = 3f;

        private readonly Dictionary<ulong, float> nextRequestAt = new();
        private const float PickupRequestCooldown = 0.12f;

        private readonly NetworkVariable<bool> collected = new(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public bool IsCollected => collected.Value;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            amount = Mathf.Clamp(amount, 1, 500);
            pickupRange = Mathf.Clamp(pickupRange, 0.5f, 8f);
            if ((byte)pickupType > (byte)LootPickupType.Health)
            {
                Debug.LogWarning($"[Loot] Invalid pickup type on {name}; falling back to ammunition.");
                pickupType = LootPickupType.Ammunition;
            }
        }

        public override void OnNetworkDespawn() => nextRequestAt.Clear();

        public void RequestPickup()
        {
            if (!IsSpawned || IsCollected) return;
            CollectRequestRpc();
        }

        [Rpc(SendTo.Server)]
        private void CollectRequestRpc(RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || collected.Value || NetworkManager.Singleton == null)
                return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (nextRequestAt.TryGetValue(senderId, out float nextAllowed) && Time.time < nextAllowed) return;
            nextRequestAt[senderId] = Time.time + PickupRequestCooldown;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(senderId, out NetworkClient client))
                return;

            NetworkObject player = client.PlayerObject;
            if (player == null || !player.IsSpawned ||
                Vector3.Distance(player.transform.position, transform.position) > pickupRange)
                return;

            PlayerHealthArmorSystem playerHealth = player.GetComponent<PlayerHealthArmorSystem>();
            CharacterController playerController = player.GetComponent<CharacterController>();
            if (playerHealth == null || playerHealth.IsEliminated.Value || playerController == null || !playerController.enabled) return;
            PlayerCombatSystem combatState = player.GetComponent<PlayerCombatSystem>();
            if (pickupType == LootPickupType.Ammunition && combatState == null) return;

            Vector3 sightOrigin = player.transform.position + Vector3.up * 1.35f;
            Vector3 sightDelta = transform.position - sightOrigin;
            if (Physics.Raycast(sightOrigin, sightDelta.normalized, out RaycastHit obstruction,
                    sightDelta.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider.GetComponentInParent<WorldLootPickup>() != this)
                return;

            bool applied = false;
            switch (pickupType)
            {
                case LootPickupType.Ammunition:
                    PlayerCombatSystem combat = player.GetComponent<PlayerCombatSystem>();
                    if (combat != null && combat.ReserveAmmo.Value < 999)
                    {
                        combat.AddReserveAmmoServer(amount);
                        applied = true;
                    }
                    break;

                case LootPickupType.Armor:
                    PlayerHealthArmorSystem armorTarget = playerHealth;
                    if (armorTarget.Armor.Value < armorTarget.MaximumArmor)
                    {
                        armorTarget.AddArmorServer(amount);
                        applied = true;
                    }
                    break;

                case LootPickupType.Health:
                    PlayerHealthArmorSystem healthTarget = playerHealth;
                    if (healthTarget.Health.Value < healthTarget.MaximumHealth)
                    {
                        healthTarget.AddHealthServer(amount);
                        applied = true;
                    }
                    break;
            }

            if (!applied) return;
            collected.Value = true;
            NetworkObject.Despawn(true);
        }
    }
}
