using System;
using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    [Serializable]
    public sealed class WeaponSettings
    {
        public string displayName = "Assault Rifle";
        [Min(1)] public int magazineCapacity = 30;
        [Min(0)] public int startingReserveAmmo = 120;
        [Min(0.1f)] public float shotsPerSecond = 8f;
        [Min(1f)] public float maximumRange = 180f;
        [Min(0)] public int damagePerShot = 24;
        [Min(0.1f)] public float reloadDuration = 2.1f;
    }

    /// <summary>Server-authoritative weapon firing, reload, ammo and weapon switching.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCombatSystem : NetworkBehaviour
    {
        [Header("Weapon Loadout")]
        [SerializeField] private WeaponSettings[] weaponLoadout =
        {
            new WeaponSettings { displayName = "Assault Rifle", magazineCapacity = 30, startingReserveAmmo = 120, shotsPerSecond = 8f, maximumRange = 180f, damagePerShot = 24, reloadDuration = 2.1f },
            new WeaponSettings { displayName = "SMG", magazineCapacity = 40, startingReserveAmmo = 160, shotsPerSecond = 12f, maximumRange = 105f, damagePerShot = 17, reloadDuration = 1.8f },
            new WeaponSettings { displayName = "Sniper Rifle", magazineCapacity = 5, startingReserveAmmo = 30, shotsPerSecond = 1.2f, maximumRange = 350f, damagePerShot = 80, reloadDuration = 2.8f },
            new WeaponSettings { displayName = "Aravalli Dhanush", magazineCapacity = 1, startingReserveAmmo = 24, shotsPerSecond = 1.1f, maximumRange = 160f, damagePerShot = 55, reloadDuration = 1.2f }
        };

        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private Vector3 serverMuzzleOffset = new Vector3(0f, 1.45f, 0.25f);

        public readonly NetworkVariable<int> EquippedWeaponIndex = new(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> MagazineAmmo = new(
            30, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> ReserveAmmo = new(
            120, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> IsReloading = new(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private int[] magazineAmmoByWeapon;
        private int[] reserveAmmoByWeapon;
        private float[] nextAllowedShotByWeapon;
        private float reloadCompletesAt;
        private float nextWeaponSwitchTime;
        private float nextReloadRequestTime;
        private float nextFireRpcAt;
        private double ServerClock => NetworkManager != null ? NetworkManager.ServerTime.Time : Time.timeAsDouble;
        private const float MinimumAimVectorMagnitude = 0.80f;
        private const float MaximumAimVectorMagnitude = 1.20f;
        private const float FireRequestRpcInterval = 1f / 40f;

        public string CurrentWeaponName => GetWeaponSettings(EquippedWeaponIndex.Value).displayName;
        public int WeaponCount => weaponLoadout != null ? weaponLoadout.Length : 0;

        public AimScopeLevel DefaultScopeForEquippedWeapon
        {
            get
            {
                switch (EquippedWeaponIndex.Value)
                {
                    case 2: return AimScopeLevel.Scope4X;
                    case 1: return AimScopeLevel.IronRedHolo;
                    default: return AimScopeLevel.IronRedHolo;
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            EnsureLoadout();
            magazineAmmoByWeapon = new int[weaponLoadout.Length];
            reserveAmmoByWeapon = new int[weaponLoadout.Length];
            nextAllowedShotByWeapon = new float[weaponLoadout.Length];
            for (int i = 0; i < weaponLoadout.Length; i++)
            {
                magazineAmmoByWeapon[i] = Mathf.Max(0, weaponLoadout[i].magazineCapacity);
                reserveAmmoByWeapon[i] = Mathf.Max(0, weaponLoadout[i].startingReserveAmmo);
            }
            EquippedWeaponIndex.Value = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "07_Arena_Chittorgarh" ? 2 : 0;
            LoadSelectedWeaponAmmo();
            IsReloading.Value = false;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || !IsReloading.Value) return;
            PlayerHealthArmorSystem currentHealth = GetComponent<PlayerHealthArmorSystem>();
            if (currentHealth == null || currentHealth.IsEliminated.Value)
            {
                IsReloading.Value = false;
                return;
            }
            if (ServerClock < reloadCompletesAt) return;

            WeaponSettings settings = GetWeaponSettings(EquippedWeaponIndex.Value);
            int needed = Mathf.Max(0, settings.magazineCapacity - MagazineAmmo.Value);
            int loaded = Mathf.Min(needed, ReserveAmmo.Value);
            MagazineAmmo.Value += loaded;
            ReserveAmmo.Value -= loaded;
            SaveSelectedWeaponAmmo();
            IsReloading.Value = false;
        }

        public void RequestFire(Vector3 aimDirection)
        {
            if (!IsOwner || !IsSpawned || aimDirection.sqrMagnitude < 0.01f) return;
            FireRequestRpc(aimDirection.normalized);
        }

        public void RequestReload()
        {
            if (!IsOwner || !IsSpawned) return;
            ReloadRequestRpc();
        }

        public void RequestNextWeapon()
        {
            if (!IsOwner || !IsSpawned) return;
            SwitchWeaponRequestRpc();
        }

        public void RequestSelectWeapon(int index)
        {
            if (!IsOwner || !IsSpawned || index < 0 || index >= weaponLoadout.Length) return;
            SelectWeaponRequestRpc(index);
        }

        [Rpc(SendTo.Server)]
        private void FireRequestRpc(Vector3 requestedDirection, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || ServerClock < nextFireRpcAt) return;
            nextFireRpcAt = (float)(ServerClock + FireRequestRpcInterval);

            if (IsReloading.Value || MagazineAmmo.Value <= 0 ||
                float.IsNaN(requestedDirection.x) || float.IsNaN(requestedDirection.y) ||
                float.IsNaN(requestedDirection.z) || float.IsInfinity(requestedDirection.x) ||
                float.IsInfinity(requestedDirection.y) || float.IsInfinity(requestedDirection.z) ||
                requestedDirection.sqrMagnitude < 0.01f)
                return;
            float requestedMagnitude = requestedDirection.magnitude;
            if (requestedMagnitude < MinimumAimVectorMagnitude || requestedMagnitude > MaximumAimVectorMagnitude)
                return;
            PlayerHealthArmorSystem selfHealth = GetComponent<PlayerHealthArmorSystem>();
            CharacterController selfController = GetComponent<CharacterController>();
            if (selfHealth == null || selfHealth.IsEliminated.Value || selfController == null || !selfController.enabled) return;

            MatchStateManager match = FindFirstObjectByType<MatchStateManager>();
            ArenaTdmMatchController tdmMatch = FindFirstObjectByType<ArenaTdmMatchController>();
            if (match == null && tdmMatch == null) return;
            if (match != null && match.Phase.Value != MatchPhase.InProgress && match.Phase.Value != MatchPhase.Warmup) return;

            WeaponSettings settings = GetWeaponSettings(EquippedWeaponIndex.Value);
            int activeWeaponIndex = Mathf.Clamp(EquippedWeaponIndex.Value, 0, weaponLoadout.Length - 1);
            if (!ServerAntiCheatPolicy.IsFireCooldownReady(ServerClock, nextAllowedShotByWeapon[activeWeaponIndex])) return;

            Vector3 direction = requestedDirection.sqrMagnitude > 0.01f
                ? requestedDirection.normalized : transform.forward;
            Vector3 origin = transform.TransformPoint(serverMuzzleOffset);
            nextAllowedShotByWeapon[activeWeaponIndex] = (float)(ServerClock + (1f / Mathf.Max(0.05f, settings.shotsPerSecond)));
            MagazineAmmo.Value--;
            SaveSelectedWeaponAmmo();

            if (!TryGetFirstCombatHit(origin, direction, settings.maximumRange, out RaycastHit hit))
                return;
            // Warmup consumes ammunition and validates the server ray, but never damages players or vehicles.
            if ((match != null && match.Phase.Value == MatchPhase.Warmup) || (tdmMatch != null && tdmMatch.WarmupSeconds.Value > 0)) return;

            NetworkVehicleController vehicleTarget = hit.collider.GetComponentInParent<NetworkVehicleController>();
            if (vehicleTarget != null)
            {
                SquadAssignmentSystem shooterSquadForVehicle = GetComponent<SquadAssignmentSystem>();
                if (vehicleTarget.IsOccupied && NetworkManager.Singleton != null &&
                    NetworkManager.Singleton.ConnectedClients.TryGetValue(
                        vehicleTarget.DriverClientId.Value, out NetworkClient vehicleDriver))
                {
                    SquadAssignmentSystem vehicleSquad = vehicleDriver.PlayerObject != null
                        ? vehicleDriver.PlayerObject.GetComponent<SquadAssignmentSystem>() : null;
                    if (shooterSquadForVehicle != null && vehicleSquad != null &&
                        !ServerAntiCheatPolicy.CanDamageSquad(shooterSquadForVehicle.SquadId.Value,
                            vehicleSquad.SquadId.Value, SquadAssignmentSystem.Unassigned))
                        return; // Preserve the same four-player squad friendly-fire rule for occupied vehicles.
                }
                vehicleTarget.ApplyDamageServer(Mathf.Max(0, settings.damagePerShot), OwnerClientId);
                return;
            }

            PlayerHealthArmorSystem target = hit.collider.GetComponentInParent<PlayerHealthArmorSystem>();
            if (target == null || target == GetComponent<PlayerHealthArmorSystem>()) return;
            if (target.IsEliminated.Value) return;

            SquadAssignmentSystem shooterSquad = GetComponent<SquadAssignmentSystem>();
            SquadAssignmentSystem targetSquad = hit.collider.GetComponentInParent<SquadAssignmentSystem>();
            if (shooterSquad != null && targetSquad != null &&
                !ServerAntiCheatPolicy.CanDamageSquad(shooterSquad.SquadId.Value,
                    targetSquad.SquadId.Value, SquadAssignmentSystem.Unassigned))
                return; // Prevent friendly fire inside a four-player squad.

            target.ApplyDamageServer(Mathf.Max(0, settings.damagePerShot), OwnerClientId);
            if (target.IsEliminated.Value)
            {
                ArenaTdmMatchController tdm = FindFirstObjectByType<ArenaTdmMatchController>();
                SquadAssignmentSystem scoringSquad = GetComponent<SquadAssignmentSystem>();
                if (tdm != null && scoringSquad != null) tdm.RegisterKillServer(scoringSquad.SquadId.Value);
                PlayerStateSync state = GetComponent<PlayerStateSync>();
                if (state != null) state.RegisterKill();
            }
        }

        // The muzzle starts inside or immediately beside the shooter's own CharacterController.
        // A single Physics.Raycast can therefore hit the shooter and make every shot appear to miss.
        // Reuse a bounded buffer and select the nearest non-self collider without allocating per shot.
        private readonly RaycastHit[] combatHitBuffer = new RaycastHit[128];

        private bool TryGetFirstCombatHit(Vector3 origin, Vector3 direction, float range, out RaycastHit nearestHit)
        {
            nearestHit = default;
            int hitCount = Physics.RaycastNonAlloc(origin, direction, combatHitBuffer, range,
                hitMask, QueryTriggerInteraction.Ignore);
            // A full NonAlloc buffer may omit nearer hits in an unspecified order.
            // Fail closed rather than risk shooting through an unexamined blocker.
            if (hitCount >= combatHitBuffer.Length) return false;

            float nearestDistance = float.PositiveInfinity;
            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = combatHitBuffer[i];
                Collider collider = candidate.collider;
                if (collider == null) continue;

                Transform hitTransform = collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
                if (candidate.distance >= nearestDistance) continue;

                nearestDistance = candidate.distance;
                nearestHit = candidate;
                found = true;
            }

            return found;
        }

        [Rpc(SendTo.Server)]
        private void ReloadRequestRpc(, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || ServerClock < nextReloadRequestTime) return;
            nextReloadRequestTime = (float)(ServerClock + 0.20f);
            if (IsReloading.Value) return;
            PlayerHealthArmorSystem health = GetComponent<PlayerHealthArmorSystem>();
            CharacterController playerController = GetComponent<CharacterController>();
            if (health == null || health.IsEliminated.Value || playerController == null || !playerController.enabled) return;
            WeaponSettings settings = GetWeaponSettings(EquippedWeaponIndex.Value);
            if (MagazineAmmo.Value >= settings.magazineCapacity || ReserveAmmo.Value <= 0)
                return;

            IsReloading.Value = true;
            reloadCompletesAt = (float)(ServerClock + Mathf.Max(0.1f, settings.reloadDuration));
        }

        [Rpc(SendTo.Server)]
        private void SelectWeaponRequestRpc(int index, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || index < 0 || index >= weaponLoadout.Length) return;
            ArenaTdmMatchController tdm = FindFirstObjectByType<ArenaTdmMatchController>();
            if (tdm == null || tdm.WarmupSeconds.Value <= 0 || IsReloading.Value) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "07_Arena_Chittorgarh" && index < 2) return;
            SaveSelectedWeaponAmmo();
            EquippedWeaponIndex.Value = index;
            LoadSelectedWeaponAmmo();
        }

        [Rpc(SendTo.Server)]
        private void SwitchWeaponRequestRpc(, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || ServerClock < nextWeaponSwitchTime) return;
            nextWeaponSwitchTime = (float)(ServerClock + 0.25f);
            if (IsReloading.Value || weaponLoadout == null || weaponLoadout.Length < 2) return;
            CharacterController playerController = GetComponent<CharacterController>();
            PlayerHealthArmorSystem health = GetComponent<PlayerHealthArmorSystem>();
            if (health == null || health.IsEliminated.Value || playerController == null || !playerController.enabled) return;
            SaveSelectedWeaponAmmo();
            int nextIndex = (EquippedWeaponIndex.Value + 1) % weaponLoadout.Length;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "07_Arena_Chittorgarh")
                nextIndex = EquippedWeaponIndex.Value == 2 ? 3 : 2;
            EquippedWeaponIndex.Value = nextIndex;
            LoadSelectedWeaponAmmo();
        }

        public void AddReserveAmmoServer(int amount)
        {
            if (!IsServer || amount <= 0 || IsReloading.Value || !IsSpawned) return;
            ReserveAmmo.Value = Mathf.Min(999, ReserveAmmo.Value + amount);
            SaveSelectedWeaponAmmo();
        }

        private void EnsureLoadout()
        {
            if (weaponLoadout == null || weaponLoadout.Length == 0)
                weaponLoadout = new[] { new WeaponSettings() };

            // Treat serialized weapon data as configuration, not trusted runtime values.
            // This also prevents null inspector entries and invalid rates/ranges from
            // causing server-side exceptions or unbounded gameplay values.
            for (int i = 0; i < weaponLoadout.Length; i++)
            {
                if (weaponLoadout[i] == null)
                    weaponLoadout[i] = new WeaponSettings();

                WeaponSettings settings = weaponLoadout[i];
                settings.magazineCapacity = Mathf.Clamp(settings.magazineCapacity, 1, 250);
                settings.startingReserveAmmo = Mathf.Clamp(settings.startingReserveAmmo, 0, 999);
                settings.shotsPerSecond = Mathf.Clamp(settings.shotsPerSecond, 0.1f, 30f);
                settings.maximumRange = Mathf.Clamp(settings.maximumRange, 1f, 1000f);
                settings.damagePerShot = Mathf.Clamp(settings.damagePerShot, 0, 250);
                settings.reloadDuration = Mathf.Clamp(settings.reloadDuration, 0.1f, 30f);
            }
        }

        private WeaponSettings GetWeaponSettings(int index)
        {
            if (weaponLoadout == null || weaponLoadout.Length == 0) return new WeaponSettings();
            return weaponLoadout[Mathf.Clamp(index, 0, weaponLoadout.Length - 1)];
        }

        private void SaveSelectedWeaponAmmo()
        {
            if (!IsServer || magazineAmmoByWeapon == null || reserveAmmoByWeapon == null) return;
            int index = Mathf.Clamp(EquippedWeaponIndex.Value, 0, magazineAmmoByWeapon.Length - 1);
            magazineAmmoByWeapon[index] = MagazineAmmo.Value;
            reserveAmmoByWeapon[index] = ReserveAmmo.Value;
        }

        private void LoadSelectedWeaponAmmo()
        {
            if (!IsServer || magazineAmmoByWeapon == null || reserveAmmoByWeapon == null) return;
            int index = Mathf.Clamp(EquippedWeaponIndex.Value, 0, magazineAmmoByWeapon.Length - 1);
            MagazineAmmo.Value = magazineAmmoByWeapon[index];
            ReserveAmmo.Value = reserveAmmoByWeapon[index];
        }
    }
}
