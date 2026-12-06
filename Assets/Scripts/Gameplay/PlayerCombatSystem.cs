using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>
    /// Server-authoritative hitscan combat foundation. Attach to the player NetworkObject.
    /// Configure the camera/weapon presentation separately; clients only request a shot.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCombatSystem : NetworkBehaviour
    {
        [Header("Weapon")]
        [SerializeField, Min(1)] private int magazineCapacity = 30;
        [SerializeField, Min(0)] private int startingReserveAmmo = 120;
        [SerializeField, Min(0.05f)] private float shotsPerSecond = 8f;
        [SerializeField, Min(1f)] private float maximumRange = 180f;
        [SerializeField, Min(0)] private int damagePerShot = 24;
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private Vector3 serverMuzzleOffset = new Vector3(0f, 1.45f, 0.25f);

        public readonly NetworkVariable<int> MagazineAmmo = new(
            30, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> ReserveAmmo = new(
            120, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> IsReloading = new(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private float nextAllowedShot;
        private float reloadCompletesAt;
        private const float ReloadDuration = 2.1f;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                MagazineAmmo.Value = Mathf.Max(1, magazineCapacity);
                ReserveAmmo.Value = Mathf.Max(0, startingReserveAmmo);
                IsReloading.Value = false;
                nextAllowedShot = 0f;
            }
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || !IsReloading.Value || Time.time < reloadCompletesAt)
                return;

            int needed = Mathf.Max(0, magazineCapacity - MagazineAmmo.Value);
            int loaded = Mathf.Min(needed, ReserveAmmo.Value);
            MagazineAmmo.Value += loaded;
            ReserveAmmo.Value -= loaded;
            IsReloading.Value = false;
        }

        /// <summary>Call from the owning client's fire input with its aim direction.</summary>
        public void RequestFire(Vector3 aimDirection)
        {
            if (!IsOwner || !IsSpawned) return;
            if (aimDirection.sqrMagnitude < 0.01f) return;
            FireRequestRpc(aimDirection.normalized);
        }

        /// <summary>Call from the owning client's reload input.</summary>
        public void RequestReload()
        {
            if (!IsOwner || !IsSpawned) return;
            ReloadRequestRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FireRequestRpc(Vector3 requestedDirection)
        {
            if (!IsServer || !IsSpawned || IsReloading.Value || MagazineAmmo.Value <= 0)
                return;
            if (Time.time < nextAllowedShot) return;

            Vector3 direction = requestedDirection.sqrMagnitude > 0.01f
                ? requestedDirection.normalized : transform.forward;
            Vector3 origin = transform.TransformPoint(serverMuzzleOffset);
            nextAllowedShot = Time.time + (1f / Mathf.Max(0.05f, shotsPerSecond));
            MagazineAmmo.Value--;

            if (!Physics.Raycast(origin, direction, out RaycastHit hit, maximumRange,
                    hitMask, QueryTriggerInteraction.Ignore))
                return;

            PlayerHealthArmorSystem target = hit.collider.GetComponentInParent<PlayerHealthArmorSystem>();
            if (target == null || target == GetComponent<PlayerHealthArmorSystem>()) return;
            if (target.IsEliminated.Value) return;

            target.ApplyDamageServer(Mathf.Max(0, damagePerShot));

            if (target.IsEliminated.Value)
            {
                PlayerStateSync state = GetComponent<PlayerStateSync>();
                if (state != null) state.RegisterKill();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ReloadRequestRpc()
        {
            if (!IsServer || !IsSpawned || IsReloading.Value ||
                MagazineAmmo.Value >= magazineCapacity || ReserveAmmo.Value <= 0)
                return;

            IsReloading.Value = true;
            reloadCompletesAt = Time.time + ReloadDuration;
        }

        /// <summary>Server-only pickup hook for ammunition loot.</summary>
        public void AddReserveAmmoServer(int amount)
        {
            if (IsServer && amount > 0)
                ReserveAmmo.Value = Mathf.Min(999, ReserveAmmo.Value + amount);
        }
    }
}
