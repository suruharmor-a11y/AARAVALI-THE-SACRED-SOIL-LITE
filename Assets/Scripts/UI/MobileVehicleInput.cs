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
        private bool forwardHeld;
        private bool reverseHeld;
        private bool leftHeld;
        private bool rightHeld;
        private bool pendingEntry;
        private float pendingEntryDeadline;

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
                forwardHeld = reverseHeld = leftHeld = rightHeld = false;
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
            pendingEntry = true;
            pendingEntryDeadline = Time.unscaledTime + 3f;
            activeVehicle.RequestEnter();
        }

        public void SetDriveButton(VehicleHoldAxis axis, bool pressed)
        {
            switch (axis)
            {
                case VehicleHoldAxis.Forward: forwardHeld = pressed; break;
                case VehicleHoldAxis.Reverse: reverseHeld = pressed; break;
                case VehicleHoldAxis.Left: leftHeld = pressed; break;
                case VehicleHoldAxis.Right: rightHeld = pressed; break;
            }
            driveInput = Vector2.ClampMagnitude(new Vector2(
                (rightHeld ? 1f : 0f) - (leftHeld ? 1f : 0f),
                (forwardHeld ? 1f : 0f) - (reverseHeld ? 1f : 0f)), 1f);
            if (activeVehicle != null && activeVehicle.IsSpawned)
                activeVehicle.SubmitDrive(driveInput);
        }

        private void Update()
        {
            Unity.Netcode.NetworkManager manager = Unity.Netcode.NetworkManager.Singleton;
            if (activeVehicle == null) return;
            if (!activeVehicle.IsSpawned || manager == null)
            {
                ClearVehicleReference();
                return;
            }

            ulong driver = activeVehicle.DriverClientId.Value;
            if (driver == manager.LocalClientId)
            {
                pendingEntry = false;
                return;
            }

            if (pendingEntry && Time.unscaledTime < pendingEntryDeadline && !activeVehicle.IsOccupied)
                return;

            ClearVehicleReference();
        }

        private void ClearVehicleReference()
        {
            activeVehicle = null;
            pendingEntry = false;
            driveInput = Vector2.zero;
            forwardHeld = reverseHeld = leftHeld = rightHeld = false;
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
            HudDraggableControl layoutControl = GetComponent<HudDraggableControl>();
            if ((layoutControl != null && layoutControl.IsDraggable) || input == null) return;
            switch (axis)
            {
                case VehicleHoldAxis.Forward: input.SetDriveButton(axis, true); break;
                case VehicleHoldAxis.Reverse: input.SetDriveButton(axis, true); break;
                case VehicleHoldAxis.Left: input.SetDriveButton(axis, true); break;
                case VehicleHoldAxis.Right: input.SetDriveButton(axis, true); break;
            }
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData) => Release();
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => Release();

        private void Release()
        {
            if (input != null) input.SetDriveButton(axis, false);
        }
    }
}
