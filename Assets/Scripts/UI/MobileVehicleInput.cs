using Aaravali.Lite.Gameplay;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>Finds a nearby network vehicle, enters/exits it and forwards held drive controls.</summary>
    public sealed class MobileVehicleInput : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float searchRadius = 5f;
        [SerializeField] private LayerMask vehicleMask = ~0;
        private NetworkVehicleController activeVehicle;
        private Vector2 driveInput;

        private Unity.Netcode.NetworkObject LocalPlayer
        {
            get
            {
                Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
                return manager != null && manager.LocalClient != null ? manager.LocalClient.PlayerObject : null;
            }
        }

        public void EnterExitPressed()
        {
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (manager == null || LocalPlayer == null) return;
            if (activeVehicle != null && activeVehicle.IsSpawned && activeVehicle.DriverClientId.Value == manager.LocalClientId)
            {
                activeVehicle.RequestExit();
                activeVehicle = null;
                driveInput = Vector2.zero;
                return;
            }

            Vector3 playerPosition = LocalPlayer.transform.position;
            Collider[] nearby = Physics.OverlapSphere(playerPosition, searchRadius, vehicleMask, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            NetworkVehicleController candidate = null;
            foreach (Collider collider in nearby)
            {
                NetworkVehicleController vehicle = collider.GetComponentInParent<NetworkVehicleController>();
                if (vehicle == null || !vehicle.IsSpawned || vehicle.IsOccupied) continue;
                float distance = (vehicle.transform.position - playerPosition).sqrMagnitude;
                if (distance < nearest) { nearest = distance; candidate = vehicle; }
            }
            if (candidate == null)
            {
                Camera camera = Camera.main;
                if (camera != null && Physics.Raycast(camera.transform.position, camera.transform.forward,
                        out RaycastHit hit, searchRadius, vehicleMask, QueryTriggerInteraction.Ignore))
                    candidate = hit.collider.GetComponentInParent<NetworkVehicleController>();
            }
            if (candidate == null || candidate.IsOccupied) return;
            activeVehicle = candidate;
            activeVehicle.RequestEnter();
        }

        public void SetDriveAxis(float horizontal, float vertical)
        {
            driveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
            if (activeVehicle != null && activeVehicle.IsSpawned)
                activeVehicle.SubmitDrive(driveInput);
        }

        public void StopDriveAxis(float horizontal, float vertical)
        {
            if (Mathf.Abs(horizontal) > 0f) driveInput.x = 0f;
            if (Mathf.Abs(vertical) > 0f) driveInput.y = 0f;
            if (activeVehicle != null && activeVehicle.IsSpawned)
                activeVehicle.SubmitDrive(driveInput);
        }

        private void Update()
        {
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (activeVehicle != null && (!activeVehicle.IsSpawned || manager == null ||
                activeVehicle.DriverClientId.Value != manager.LocalClientId))
            {
                activeVehicle = null;
                driveInput = Vector2.zero;
            }
        }
    }

    public enum VehicleHoldAxis : byte { Forward, Reverse, Left, Right }

    public sealed class MobileVehicleHoldButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        [SerializeField] private VehicleHoldAxis axis;
        [SerializeField] private MobileVehicleInput input;

        public void Configure(MobileVehicleInput owner, VehicleHoldAxis value)
        {
            input = owner;
            axis = value;
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (input == null) return;
            switch (axis)
            {
                case VehicleHoldAxis.Forward: input.SetDriveAxis(0f, 1f); break;
                case VehicleHoldAxis.Reverse: input.SetDriveAxis(0f, -1f); break;
                case VehicleHoldAxis.Left: input.SetDriveAxis(-1f, 0f); break;
                case VehicleHoldAxis.Right: input.SetDriveAxis(1f, 0f); break;
            }
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData) => Release();
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => Release();

        private void Release()
        {
            if (input == null) return;
            switch (axis)
            {
                case VehicleHoldAxis.Forward: input.StopDriveAxis(0f, 1f); break;
                case VehicleHoldAxis.Reverse: input.StopDriveAxis(0f, -1f); break;
                case VehicleHoldAxis.Left: input.StopDriveAxis(-1f, 0f); break;
                case VehicleHoldAxis.Right: input.StopDriveAxis(1f, 0f); break;
            }
        }
    }
}
