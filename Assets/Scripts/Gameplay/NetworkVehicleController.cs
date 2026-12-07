using System.Collections.Generic;
using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Server-authoritative single-driver vehicle. Add NetworkObject, NetworkTransform and Rigidbody.</summary>
    [RequireComponent(typeof(NetworkObject), typeof(Rigidbody))]
    public sealed class NetworkVehicleController : NetworkBehaviour
    {
        [SerializeField] private Transform driverSeat;
        [SerializeField] private Transform exitPoint;
        [SerializeField, Min(1f)] private float driveSpeed = 13f;
        [SerializeField, Min(1f)] private float reverseSpeed = 5f;
        [SerializeField, Min(1f)] private float turnSpeed = 95f;
        [SerializeField, Min(1f)] private float enterDistance = 4f;
        [SerializeField] private float acceleration = 18f;

        public readonly NetworkVariable<ulong> DriverClientId = new(
            ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> VehicleHealth = new(
            1000, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> IsDisabled = new(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Rigidbody body;
        private MatchStateManager matchState;
        private NetworkObject driverPlayer;
        private Vector2 requestedDrive;
        private float currentSpeed;
        private float lastDriveInputAt = -100f;
        private float lastDriveRpcAt = -100f;
        private const float DriveRpcInterval = 1f / 30f;
        private const float DriveInputTimeout = 0.35f;
        private const float PhysicsSpeedTolerance = 2.5f;
        private const float EnterRequestCooldown = 0.50f;
        private readonly Dictionary<ulong, float> nextEntryRequestAt = new();

        private void Awake()
        {
            driveSpeed = Mathf.Clamp(driveSpeed, 1f, 40f);
            reverseSpeed = Mathf.Clamp(reverseSpeed, 1f, 20f);
            turnSpeed = Mathf.Clamp(turnSpeed, 1f, 180f);
            enterDistance = Mathf.Clamp(enterDistance, 1f, 8f);
            acceleration = Mathf.Clamp(acceleration, 0.1f, 60f);
            body = GetComponent<Rigidbody>();
            matchState = FindFirstObjectByType<MatchStateManager>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        public bool IsOccupied => DriverClientId.Value != ulong.MaxValue;

        public void RequestEnter()
        {
            if (IsSpawned) EnterRequestRpc();
        }

        public void RequestExit()
        {
            if (IsSpawned) ExitRequestRpc();
        }

        public void SubmitDrive(Vector2 input)
        {
            if (IsSpawned) DriveRequestRpc(Vector2.ClampMagnitude(input, 1f));
        }

        [Rpc(SendTo.Server)]
        private void EnterRequestRpc(RpcParams rpcParams = default)
        {
            if (!IsServer || IsDisabled.Value || IsOccupied || NetworkManager.Singleton == null) return;
            ulong sender = rpcParams.Receive.SenderClientId;
            if (nextEntryRequestAt.TryGetValue(sender, out float nextAllowed) && Time.time < nextAllowed) return;
            nextEntryRequestAt[sender] = Time.time + EnterRequestCooldown;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(sender, out NetworkClient client)) return;
            NetworkObject player = client.PlayerObject;
            PlayerHealthArmorSystem health = player != null ? player.GetComponent<PlayerHealthArmorSystem>() : null;
            if (health == null || health.IsEliminated.Value || matchState == null || matchState.Phase.Value != MatchPhase.InProgress ||
                player == null || !player.IsSpawned ||
                Vector3.Distance(player.transform.position, transform.position) > enterDistance) return;
            CharacterController capsule = player.GetComponent<CharacterController>();
            if (capsule == null || !capsule.enabled) return;
            Vector3 eye = player.transform.position + Vector3.up * 1.35f;
            Vector3 vehicleTarget = transform.position + Vector3.up * 0.55f;
            Vector3 sight = vehicleTarget - eye;
            if (Physics.Raycast(eye, sight.normalized, out RaycastHit obstruction,
                    sight.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider.GetComponentInParent<NetworkVehicleController>() != this) return;

            driverPlayer = player;
            DriverClientId.Value = sender;
            NetworkPlayerMovement playerMovement = player.GetComponent<NetworkPlayerMovement>();
            if (playerMovement != null) playerMovement.ResetStanceForVehicle();
            capsule.enabled = false;
            Transform seat = driverSeat != null ? driverSeat : transform;
            player.transform.SetPositionAndRotation(seat.position, seat.rotation);
            requestedDrive = Vector2.zero;
            currentSpeed = 0f;
            lastDriveInputAt = Time.time;
            lastDriveRpcAt = -100f;
        }

        [Rpc(SendTo.Server)]
        private void ExitRequestRpc(RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId != DriverClientId.Value) return;
            ReleaseDriver();
        }

        [Rpc(SendTo.Server)]
        private void DriveRequestRpc(Vector2 input, RpcParams rpcParams = default)
        {
            if (!IsServer || IsDisabled.Value || rpcParams.Receive.SenderClientId != DriverClientId.Value ||
                Time.time - lastDriveRpcAt < DriveRpcInterval) return;
            lastDriveRpcAt = Time.time;
            if (float.IsNaN(input.x) || float.IsNaN(input.y) ||
                float.IsInfinity(input.x) || float.IsInfinity(input.y) || input.sqrMagnitude > 1.10f) return;
            lastDriveInputAt = Time.time;
            requestedDrive = Vector2.ClampMagnitude(input, 1f);
        }

        public void ApplyDamageServer(int rawDamage, ulong attackerClientId = ulong.MaxValue)
        {
            if (!IsServer || !IsSpawned || IsDisabled.Value || rawDamage <= 0) return;
            VehicleHealth.Value = Mathf.Max(0, VehicleHealth.Value - Mathf.Clamp(rawDamage, 1, 250));
            if (VehicleHealth.Value > 0) return;

            IsDisabled.Value = true;
            requestedDrive = Vector2.zero;
            currentSpeed = 0f;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;

            if (driverPlayer != null && driverPlayer.IsSpawned)
            {
                PlayerHealthArmorSystem occupantHealth = driverPlayer.GetComponent<PlayerHealthArmorSystem>();
                if (occupantHealth != null)
                {
                    occupantHealth.ApplyDamageServer(35);
                    if (occupantHealth.IsEliminated.Value && attackerClientId != ulong.MaxValue &&
                        NetworkManager.Singleton != null &&
                        NetworkManager.Singleton.ConnectedClients.TryGetValue(attackerClientId, out NetworkClient attacker) &&
                        attacker.PlayerObject != null)
                    {
                        PlayerStateSync attackerState = attacker.PlayerObject.GetComponent<PlayerStateSync>();
                        if (attackerState != null) attackerState.RegisterKill();
                    }
                }
                ReleaseDriver();
            }
            Debug.LogWarning($"[Vehicle] Vehicle {NetworkObjectId} destroyed by server-authoritative damage.");
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer && NetworkManager != null)
                NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            nextEntryRequestAt.Remove(clientId);
            if (IsServer && DriverClientId.Value == clientId)
                ReleaseDriver();
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (IsOccupied && (matchState == null || matchState.Phase.Value != MatchPhase.InProgress))
            {
                ReleaseDriver();
                return;
            }
            if (IsDisabled.Value)
            {
                requestedDrive = Vector2.zero;
                currentSpeed = 0f;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                return;
            }
            if (!IsOccupied) return;
            if (driverPlayer == null || !driverPlayer.IsSpawned)
            {
                driverPlayer = null;
                DriverClientId.Value = ulong.MaxValue;
                requestedDrive = Vector2.zero;
                currentSpeed = 0f;
                return;
            }
            PlayerHealthArmorSystem driverHealth = driverPlayer.GetComponent<PlayerHealthArmorSystem>();
            if (driverHealth == null || driverHealth.IsEliminated.Value)
            {
                ReleaseDriver();
                return;
            }
            if (Time.time - lastDriveInputAt > DriveInputTimeout) requestedDrive = Vector2.zero;
            float targetSpeed = requestedDrive.y >= 0f
                ? requestedDrive.y * driveSpeed
                : requestedDrive.y * reverseSpeed;
            float speedLimit = Mathf.Max(driveSpeed, reverseSpeed);
            currentSpeed = Mathf.Clamp(Mathf.MoveTowards(currentSpeed, targetSpeed, Mathf.Max(0.1f, acceleration) * Time.fixedDeltaTime), -reverseSpeed, driveSpeed);
            Vector3 actualVelocity = body.linearVelocity;
            Vector3 planarVelocity = new Vector3(actualVelocity.x, 0f, actualVelocity.z);
            float maxAllowedVelocity = speedLimit + PhysicsSpeedTolerance;
            if (planarVelocity.sqrMagnitude > maxAllowedVelocity * maxAllowedVelocity)
            {
                Vector3 clampedPlanar = Vector3.ClampMagnitude(planarVelocity, maxAllowedVelocity);
                body.linearVelocity = new Vector3(clampedPlanar.x, actualVelocity.y, clampedPlanar.z);
                Debug.LogWarning($"[AntiCheat] Clamped abnormal vehicle velocity for driver {DriverClientId.Value}.");
            }
            float turn = requestedDrive.x * turnSpeed * Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, driveSpeed));
            Quaternion rotation = body.rotation * Quaternion.Euler(0f, turn * Time.fixedDeltaTime, 0f);
            body.MoveRotation(rotation);
            body.MovePosition(body.position + transform.forward * currentSpeed * Time.fixedDeltaTime);

            Transform seat = driverSeat != null ? driverSeat : transform;
            driverPlayer.transform.SetPositionAndRotation(seat.position, seat.rotation);
        }

        private void ReleaseDriver()
        {
            if (driverPlayer != null && driverPlayer.IsSpawned)
            {
                CharacterController capsule = driverPlayer.GetComponent<CharacterController>();
                Transform exit = exitPoint != null ? exitPoint : transform;
                Vector3 position = exit.position + (exitPoint == null ? transform.right * 2f : Vector3.zero);
                driverPlayer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
                if (capsule != null) capsule.enabled = true;
                NetworkPlayerMovement playerMovement = driverPlayer.GetComponent<NetworkPlayerMovement>();
                if (playerMovement != null) playerMovement.ResetStanceForVehicle();
            }
            driverPlayer = null;
            DriverClientId.Value = ulong.MaxValue;
            requestedDrive = Vector2.zero;
            currentSpeed = 0f;
            lastDriveInputAt = -100f;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager != null)
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            if (IsServer && driverPlayer != null) ReleaseDriver();
            nextEntryRequestAt.Clear();
        }
    }
}
