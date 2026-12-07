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
        private bool firstPersonMode;
        private float cameraDistance;
        private float cameraHeight;
        private float pitch = 12f;
        private Vector2 pendingLook;
        private AimScopeLevel activeScope = AimScopeLevel.ThirdPerson;
        private bool isAiming;
        private float sensitivityBlend = 1f;
        private bool gyroWasEnabled;
        private readonly RaycastHit[] cameraHits = new RaycastHit[16];

        public float CurrentYaw => freeLook || returningFromFreeLook ? bodyYaw : yaw;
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
            firstPersonMode = scope == AimScopeLevel.FirstPerson;
        }

        public void SetScopeLevel(AimScopeLevel scope)
        {
            activeScope = scope;
            firstPersonMode = scope == AimScopeLevel.FirstPerson;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            yaw = transform.eulerAngles.y;
            bodyYaw = yaw;
            movement = GetComponent<NetworkPlayerMovement>();
            AimSensitivitySettings.Load();
            localCamera = Camera.main;
            cameraDistance = distance;
            cameraHeight = height;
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

        private static float ScopeFieldOfView(AimScopeLevel scope, bool aiming)
        {
            if (!aiming) return 60f;
            switch (scope)
            {
                case AimScopeLevel.Scope2X: return 40f;
                case AimScopeLevel.Scope3X: return 32f;
                case AimScopeLevel.Scope4X: return 26f;
                case AimScopeLevel.Scope6X: return 18f;
                case AimScopeLevel.Scope8X: return 13f;
                case AimScopeLevel.IronRedHolo: return 50f;
                default: return 60f;
            }
        }

        public void AddLookInput(Vector2 delta)
        {
            if (IsOwner) pendingLook += Vector2.ClampMagnitude(delta, 250f);
        }

        private void LateUpdate()
        {
            if (!IsOwner || !IsSpawned || localCamera == null) return;

            float targetSensitivity = freeLook
                ? AimSensitivitySettings.FreeLookSensitivity
                : isAiming ? AimSensitivitySettings.Ads(activeScope)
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

            float cameraBlend = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            float targetDistance = firstPersonMode ? 0.12f : distance;
            float targetHeight = firstPersonMode ? 1.62f : height;
            cameraDistance = Mathf.Lerp(cameraDistance, targetDistance, cameraBlend);
            cameraHeight = Mathf.Lerp(cameraHeight, targetHeight, cameraBlend);
            localCamera.fieldOfView = Mathf.Lerp(localCamera.fieldOfView,
                ScopeFieldOfView(activeScope, isAiming), cameraBlend);

            Vector3 pivot = transform.position + Vector3.up * cameraHeight;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredDirection = rotation * Vector3.back;
            Vector3 desiredPosition = pivot + desiredDirection * cameraDistance;

            int hitCount = firstPersonMode ? 0 : Physics.SphereCastNonAlloc(pivot, 0.2f, desiredDirection,
                cameraHits, cameraDistance, collisionMask, QueryTriggerInteraction.Ignore);
            float nearestDistance = cameraDistance;
            // A full NonAlloc buffer may omit a closer obstacle. Fail closed by
            // pulling the camera close rather than risking clipping through geometry.
            if (!firstPersonMode && hitCount >= cameraHits.Length)
                nearestDistance = 0.5f;
            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = cameraHits[i].collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
                nearestDistance = Mathf.Min(nearestDistance, cameraHits[i].distance);
            }
            if (!firstPersonMode && nearestDistance < cameraDistance)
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
