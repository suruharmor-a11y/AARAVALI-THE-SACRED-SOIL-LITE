using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Owner-local third-person camera with collision avoidance and touch-look input.</summary>
    public sealed class ThirdPersonCameraRig : NetworkBehaviour
    {
        [SerializeField, Min(1f)] private float distance = 5f;
        [SerializeField, Min(0f)] private float height = 1.5f;
        [SerializeField, Min(0.01f)] private float lookSensitivity = 0.12f;
        [SerializeField, Min(1f)] private float followSharpness = 18f;
        [SerializeField] private float minimumPitch = -35f;
        [SerializeField] private float maximumPitch = 65f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private Camera localCamera;
        private NetworkPlayerMovement movement;
        private bool ownsCamera;
        private float yaw;
        private float bodyYaw;
        private bool freeLook;
        private bool returningFromFreeLook;
        private float pitch = 12f;
        private Vector2 pendingLook;
        private AimScopeLevel activeScope = AimScopeLevel.ThirdPerson;
        private bool isAiming;
        private float sensitivityBlend = 1f;
        private bool gyroWasEnabled;
        private readonly RaycastHit[] cameraHits = new RaycastHit[16];

        public float CurrentYaw => freeLook ? bodyYaw : yaw;
        public bool IsFreeLooking => freeLook;

        public void SetFreeLook(bool enabled)
        {
            if (enabled)
            {
                bodyYaw = yaw;
                freeLook = true;
                returningFromFreeLook = false;
            }
            else
            {
                freeLook = false;
                returningFromFreeLook = true;
            }
        }
        public AimScopeLevel ActiveScopeLevel => activeScope;
        public bool IsAiming => isAiming;

        public void SetAimState(bool aiming, AimScopeLevel scope)
        {
            isAiming = aiming;
            activeScope = scope;
        }

        public void SetScopeLevel(AimScopeLevel scope) => activeScope = scope;

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            yaw = transform.eulerAngles.y;
            bodyYaw = yaw;
            movement = GetComponent<NetworkPlayerMovement>();
            AimSensitivitySettings.Load();
            localCamera = Camera.main;
            if (localCamera == null)
            {
                GameObject cameraObject = new GameObject("Aaravali_Local_Player_Camera");
                localCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
                cameraObject.tag = "MainCamera";
                ownsCamera = true;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (SystemInfo.supportsGyroscope && gyroWasEnabled)
                Input.gyro.enabled = false;
            gyroWasEnabled = false;
            if (ownsCamera && localCamera != null)
                Destroy(localCamera.gameObject);
            localCamera = null;
        }

        public void AddLookInput(Vector2 delta)
        {
            if (IsOwner) pendingLook += Vector2.ClampMagnitude(delta, 250f);
        }

        private void LateUpdate()
        {
            if (!IsOwner || !IsSpawned || localCamera == null) return;

            float targetSensitivity = isAiming
                ? AimSensitivitySettings.Ads(activeScope)
                : AimSensitivitySettings.Look(activeScope);
            float blend = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            sensitivityBlend = Mathf.Lerp(sensitivityBlend, targetSensitivity, blend);

            Vector2 lookDelta = pendingLook;
            pendingLook = Vector2.zero;
            lookDelta *= lookSensitivity * sensitivityBlend;

            bool useGyro = AimSensitivitySettings.ShouldUseGyro(isAiming);
            if (SystemInfo.supportsGyroscope)
            {
                if (useGyro && !gyroWasEnabled) Input.gyro.enabled = true;
                else if (!useGyro && gyroWasEnabled) Input.gyro.enabled = false;
                gyroWasEnabled = useGyro;
                if (useGyro && Input.gyro.enabled)
                {
                    Vector3 rate = Input.gyro.rotationRateUnbiased * Mathf.Rad2Deg * Time.unscaledDeltaTime;
                    float gyroScale = AimSensitivitySettings.Gyro(activeScope);
                    float horizontalSign = AimSensitivitySettings.InvertGyroX ? -1f : 1f;
                    float verticalSign = AimSensitivitySettings.InvertGyroY ? -1f : 1f;
                    lookDelta.x += rate.y * gyroScale * horizontalSign;
                    lookDelta.y += rate.x * gyroScale * verticalSign;
                }
            }

            yaw += lookDelta.x;
            if (!freeLook)
            {
                if (returningFromFreeLook)
                {
                    yaw = Mathf.LerpAngle(yaw, bodyYaw, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
                    if (Mathf.Abs(Mathf.DeltaAngle(yaw, bodyYaw)) < 0.25f)
                    {
                        yaw = bodyYaw;
                        returningFromFreeLook = false;
                    }
                }
                else bodyYaw = yaw;
            }
            pitch = Mathf.Clamp(pitch - lookDelta.y, minimumPitch, maximumPitch);

            Vector3 pivot = transform.position + Vector3.up * height;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredDirection = rotation * Vector3.back;
            Vector3 desiredPosition = pivot + desiredDirection * distance;

            int hitCount = Physics.SphereCastNonAlloc(pivot, 0.2f, desiredDirection,
                cameraHits, distance, collisionMask, QueryTriggerInteraction.Ignore);
            float nearestDistance = distance;
            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = cameraHits[i].collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
                nearestDistance = Mathf.Min(nearestDistance, cameraHits[i].distance);
            }
            if (nearestDistance < distance)
                desiredPosition = pivot + desiredDirection * Mathf.Max(0.5f, nearestDistance - 0.15f);

            float followBlend = 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime);
            localCamera.transform.position = Vector3.Lerp(localCamera.transform.position, desiredPosition, followBlend);
            float peekRoll = movement != null ? -movement.PeekDirectionState.Value * 7f : 0f;
            Quaternion cameraRotation = Quaternion.LookRotation(
                pivot - localCamera.transform.position, Vector3.up) * Quaternion.Euler(0f, 0f, peekRoll);
            localCamera.transform.rotation = Quaternion.Slerp(localCamera.transform.rotation,
                cameraRotation, followBlend);
        }
    }
}
