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

        private void Awake() => controller = GetComponent<CharacterController>();

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                serverMoveInput = Vector2.zero;
                serverYaw = transform.eulerAngles.y;
                verticalVelocity = 0f;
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
            if (!IsServer || !IsSpawned || float.IsNaN(move.x) || float.IsNaN(move.y) ||
                float.IsInfinity(move.x) || float.IsInfinity(move.y) ||
                float.IsNaN(yaw) || float.IsInfinity(yaw))
                return;
            serverMoveInput = Vector2.ClampMagnitude(move, 1f);
            serverYaw = Mathf.Repeat(yaw, 360f);
            jumpRequested |= jump;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || controller == null || !controller.enabled) return;

            Quaternion targetRotation = Quaternion.Euler(0f, serverYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                rotationSpeed * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (jumpRequested && controller.isGrounded)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpRequested = false;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 planar = transform.forward * serverMoveInput.y + transform.right * serverMoveInput.x;
            controller.Move((planar * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
    }
}
