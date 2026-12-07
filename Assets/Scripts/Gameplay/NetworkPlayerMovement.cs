using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Server-authoritative CharacterController movement driven by owner-submitted mobile input.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class NetworkPlayerMovement : NetworkBehaviour
    {
        [SerializeField, Min(0.1f)] private float moveSpeed = 5.5f;
        [SerializeField, Min(1f)] private float rotationSpeed = 720f;
        [SerializeField, Min(0.1f)] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -22f;

        private CharacterController controller;
        private Vector2 serverMoveInput;
        private float serverYaw;
        private bool jumpRequested;
        private float verticalVelocity;
        private bool sprinting;
        private bool crouched;
        private bool prone;
        private sbyte peekDirection;
        public readonly NetworkVariable<sbyte> PeekDirectionState = new(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float standingHeight;
        private Vector3 standingCenter;
        private float lastInputReceivedAt = -100f;
        private float lastInputRpcAt = -100f;
        private float lastStanceReceivedAt = -100f;
        private const float InputRpcInterval = 1f / 30f;
        private const float StanceRpcInterval = 1f / 20f;
        private const float InputTimeout = 0.30f;
        private const float MovementTolerance = 0.45f;

        public bool IsSprinting => sprinting;
        public bool IsCrouched => crouched;
        public bool IsProne => prone;
        public sbyte PeekDirection => peekDirection;

        private void Awake()
        {
            moveSpeed = Mathf.Clamp(moveSpeed, 0.1f, 20f);
            rotationSpeed = Mathf.Clamp(rotationSpeed, 30f, 1440f);
            jumpHeight = Mathf.Clamp(jumpHeight, 0.1f, 5f);
            gravity = Mathf.Clamp(gravity, -50f, -1f);
            controller = GetComponent<CharacterController>();
            if (controller != null)
            {
                standingHeight = controller.height;
                standingCenter = controller.center;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                serverMoveInput = Vector2.zero;
                serverYaw = transform.eulerAngles.y;
                verticalVelocity = 0f;
                sprinting = false;
                crouched = false;
                prone = false;
                peekDirection = 0;
                lastInputReceivedAt = Time.time;
                lastInputRpcAt = Time.time;
                lastStanceReceivedAt = Time.time;
            }
        }

        public void SubmitStance(bool run, bool isCrouched, bool isProne, sbyte peek)
        {
            if (!IsOwner || !IsSpawned) return;
            SubmitStanceRpc(run, isCrouched, isProne, (sbyte)Mathf.Clamp(peek, -1, 1));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SubmitStanceRpc(bool run, bool isCrouched, bool isProne, sbyte peek)
        {
            if (!IsServer || !IsSpawned || Time.time - lastStanceReceivedAt < StanceRpcInterval) return;
            lastStanceReceivedAt = Time.time;
            PlayerHealthArmorSystem health = GetComponent<PlayerHealthArmorSystem>();
            if (controller == null || !controller.enabled || health == null || health.IsEliminated.Value) return;
            prone = isProne;
            crouched = !prone && isCrouched;
            sprinting = run && !crouched && !prone;
            peekDirection = (sbyte)Mathf.Clamp(peek, -1, 1);
            PeekDirectionState.Value = peekDirection;
            if (controller != null)
            {
                float targetHeight = prone ? 0.85f : crouched ? 1.25f : standingHeight;
                controller.height = targetHeight;
                controller.center = new Vector3(standingCenter.x, targetHeight * 0.5f, standingCenter.z);
            }
        }

        public void ResetStanceForVehicle()
        {
            if (!IsServer) return;
            serverMoveInput = Vector2.zero;
            jumpRequested = false;
            sprinting = false;
            crouched = false;
            prone = false;
            peekDirection = 0;
            PeekDirectionState.Value = 0;
            if (controller != null)
            {
                controller.height = standingHeight;
                controller.center = standingCenter;
            }
        }

        public void SubmitInput(Vector2 move, float yaw, bool jump)
        {
            if (!IsOwner || !IsSpawned) return;
            SubmitInputRpc(Vector2.ClampMagnitude(move, 1f), yaw, jump);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SubmitInputRpc(Vector2 move, float yaw, bool jump)
        {
            if (!IsServer || !IsSpawned || Time.time - lastInputRpcAt < InputRpcInterval) return;
            lastInputRpcAt = Time.time;
            PlayerHealthArmorSystem health = GetComponent<PlayerHealthArmorSystem>();
            if (controller == null || !controller.enabled || health == null || health.IsEliminated.Value ||
                float.IsNaN(move.x) || float.IsNaN(move.y) ||
                float.IsInfinity(move.x) || float.IsInfinity(move.y) ||
                float.IsNaN(yaw) || float.IsInfinity(yaw) || move.sqrMagnitude > 1.10f)
                return;
            lastInputReceivedAt = Time.time;
            serverMoveInput = Vector2.ClampMagnitude(move, 1f);
            serverYaw = Mathf.Repeat(yaw, 360f);
            jumpRequested |= jump;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || controller == null) return;
            if (!controller.enabled)
            {
                serverMoveInput = Vector2.zero;
                jumpRequested = false;
                return;
            }
            PlayerHealthArmorSystem health = GetComponent<PlayerHealthArmorSystem>();
            if (health == null || health.IsEliminated.Value)
            {
                serverMoveInput = Vector2.zero;
                jumpRequested = false;
                sprinting = false;
                return;
            }

            if (Time.time - lastInputReceivedAt > InputTimeout)
            {
                serverMoveInput = Vector2.zero;
                jumpRequested = false;
            }

            Quaternion targetRotation = Quaternion.Euler(0f, serverYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                rotationSpeed * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (jumpRequested && controller.isGrounded && !prone)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpRequested = false;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 planar = transform.forward * serverMoveInput.y + transform.right * serverMoveInput.x;
            float stanceSpeed = prone ? moveSpeed * 0.22f : crouched ? moveSpeed * 0.48f : sprinting ? moveSpeed * 1.45f : moveSpeed;
            Vector3 beforeMove = transform.position;
            float frameDelta = Mathf.Clamp(Time.deltaTime, 0f, 0.1f);
            controller.Move((planar * stanceSpeed + Vector3.up * verticalVelocity) * frameDelta);
            Vector3 displacement = transform.position - beforeMove;
            Vector3 planarDisplacement = new Vector3(displacement.x, 0f, displacement.z);
            float allowedPlanarDistance = Mathf.Min(moveSpeed * 1.5f, stanceSpeed) * frameDelta + MovementTolerance;
            if (!ServerAntiCheatPolicy.IsMovementWithinBudget(beforeMove, transform.position,
                Mathf.Min(moveSpeed * 1.5f, stanceSpeed), MovementTolerance, frameDelta))
            {
                // Never trust a client-reported position. Revert only impossible server-side displacement;
                // normal slopes and CharacterController step offsets remain handled by Unity physics.
                controller.enabled = false;
                transform.position = beforeMove;
                controller.enabled = true;
                serverMoveInput = Vector2.zero;
                Debug.LogWarning($"[AntiCheat] Reverted abnormal server movement displacement for client {OwnerClientId}.");
            }
        }
    }
}
