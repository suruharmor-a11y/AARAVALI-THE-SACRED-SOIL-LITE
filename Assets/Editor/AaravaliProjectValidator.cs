#if UNITY_EDITOR
using System.Collections.Generic;
using Aaravali.Lite.Gameplay;
using Aaravali.Lite.Network;
using Aaravali.Lite.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Editor
{
    /// <summary>Editor-only setup audit for the active Aaravali scene and player prefab.</summary>
    public static class AaravaliProjectValidator
    {
        [MenuItem("Aaravali/Validate Active Scene Setup")]
        public static void ValidateActiveScene()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            NetworkManager manager = Object.FindFirstObjectByType<NetworkManager>();

            if (manager == null)
            {
                errors.Add("No NetworkManager found in the active scene.");
            }
            else
            {
                if (manager.GetComponent<UnityTransport>() == null)
                    errors.Add("NetworkManager is missing UnityTransport.");

                GameObject playerPrefab = manager.NetworkConfig != null
                    ? manager.NetworkConfig.PlayerPrefab : null;

                if (playerPrefab == null)
                {
                    errors.Add("NetworkConfig.PlayerPrefab is not assigned.");
                }
                else
                {
                    if (playerPrefab.GetComponent<NetworkObject>() == null)
                        errors.Add("Player prefab is missing NetworkObject.");
                    if (playerPrefab.GetComponent<PlayerHealthArmorSystem>() == null)
                        errors.Add("Player prefab is missing PlayerHealthArmorSystem.");
                    if (playerPrefab.GetComponent<PlayerStateSync>() == null)
                        errors.Add("Player prefab is missing PlayerStateSync.");
                    if (playerPrefab.GetComponent<PlayerCombatSystem>() == null)
                        errors.Add("Player prefab is missing PlayerCombatSystem.");
                    if (playerPrefab.GetComponent<NetworkPlayerMovement>() == null)
                        errors.Add("Player prefab is missing NetworkPlayerMovement.");
                    if (playerPrefab.GetComponent<ThirdPersonCameraRig>() == null)
                        warnings.Add("Player prefab has no ThirdPersonCameraRig.");
                    if (playerPrefab.GetComponent<CharacterController>() == null)
                        errors.Add("Player prefab is missing CharacterController.");
                    if (playerPrefab.GetComponent<MobilePlayerMovementInput>() == null)
                        warnings.Add("Player prefab has no MobilePlayerMovementInput bridge.");
                    if (playerPrefab.GetComponent<MobileCombatInput>() == null)
                        warnings.Add("Player prefab has no MobileCombatInput bridge.");
                    if (playerPrefab.GetComponent<NetworkTransform>() == null)
                        warnings.Add("Player prefab has no NetworkTransform; server spawn placement may not replicate.");
                }
            }

            if (Object.FindFirstObjectByType<UnityServicesBootstrap>() == null)
                warnings.Add("UnityServicesBootstrap is not present in the active scene or a persistent bootstrap scene.");
            if (Object.FindFirstObjectByType<DedicatedServerBootstrap>() == null)
                warnings.Add("DedicatedServerBootstrap is missing; dedicated-server builds will not initialize Rocket Science hosting.");
            if (Object.FindFirstObjectByType<MatchmakerClient>() == null)
                warnings.Add("MatchmakerClient is missing; the 60-player queue button cannot create tickets.");
            if (Object.FindFirstObjectByType<MobilePerformanceBootstrap>() == null)
                warnings.Add("MobilePerformanceBootstrap is missing; low-memory Android defaults will not be applied.");

            if (Object.FindFirstObjectByType<RoomRelayManager>() == null)
                warnings.Add("RoomRelayManager is not present; online room buttons cannot work in this scene.");

            MatchStateManager match = Object.FindFirstObjectByType<MatchStateManager>();
            if (match == null)
                warnings.Add("MatchStateManager is missing from the active scene.");
            else if (match.GetComponent<NetworkObject>() == null)
                errors.Add("MatchStateManager requires a NetworkObject on the same GameObject.");

            BattleRoyaleZoneController zone = Object.FindFirstObjectByType<BattleRoyaleZoneController>();
            if (zone == null)
                warnings.Add("BattleRoyaleZoneController is missing from the active scene.");
            else if (zone.GetComponent<NetworkObject>() == null)
                errors.Add("BattleRoyaleZoneController requires a NetworkObject on the same GameObject.");

            BattleRoyaleSpawnManager spawns = Object.FindFirstObjectByType<BattleRoyaleSpawnManager>();
            if (spawns == null)
                warnings.Add("BattleRoyaleSpawnManager is missing from the active scene.");
            else if (spawns.GetComponent<NetworkObject>() == null)
                errors.Add("BattleRoyaleSpawnManager requires a NetworkObject on the same GameObject.");

            MissionObjectiveController[] objectives =
                Object.FindObjectsByType<MissionObjectiveController>(FindObjectsSortMode.None);
            if (objectives.Length < 3)
                warnings.Add("Three Jal/Zameen/Jungle MissionObjectiveController sites are missing; regenerate the greybox world.");
            foreach (MissionObjectiveController objective in objectives)
                if (objective.GetComponent<NetworkObject>() == null)
                    errors.Add("Mission objective " + objective.name + " requires a NetworkObject.");

            WildlifeHabitatAgent[] wildlife =
                Object.FindObjectsByType<WildlifeHabitatAgent>(FindObjectsSortMode.None);
            if (wildlife.Length < 4)
                warnings.Add("Four protected wildlife agents are missing; regenerate the greybox world.");
            foreach (WildlifeHabitatAgent animal in wildlife)
            {
                if (animal.GetComponent<NetworkObject>() == null)
                    errors.Add("Wildlife agent " + animal.name + " requires a NetworkObject.");
                if (animal.GetComponent<NetworkTransform>() == null)
                    errors.Add("Wildlife agent " + animal.name + " requires NetworkTransform.");
            }

            NetworkVehicleController[] vehicles =
                Object.FindObjectsByType<NetworkVehicleController>(FindObjectsSortMode.None);
            if (vehicles.Length < 1)
                warnings.Add("No generated network vehicles found; regenerate the Aravalli greybox world.");
            foreach (NetworkVehicleController vehicle in vehicles)
            {
                if (vehicle.GetComponent<NetworkObject>() == null)
                    errors.Add("Vehicle " + vehicle.name + " requires NetworkObject.");
                if (vehicle.GetComponent<NetworkTransform>() == null)
                    errors.Add("Vehicle " + vehicle.name + " requires NetworkTransform.");
                if (vehicle.GetComponent<NetworkRigidbody>() == null)
                    errors.Add("Vehicle " + vehicle.name + " requires NetworkRigidbody.");
            }

            NetworkDoorInteractable[] doors =
                Object.FindObjectsByType<NetworkDoorInteractable>(FindObjectsSortMode.None);
            if (doors.Length < 1)
                warnings.Add("No generated network doors found; regenerate the Aravalli greybox world.");
            foreach (NetworkDoorInteractable door in doors)
            {
                if (door.GetComponent<NetworkObject>() == null)
                    errors.Add("Door " + door.name + " requires NetworkObject.");
                if (door.GetComponent<NetworkTransform>() == null)
                    errors.Add("Door " + door.name + " requires NetworkTransform.");
            }

            if (SceneManager.GetActiveScene().name.Contains("BattleRoyale"))
            {
                if (Object.FindFirstObjectByType<MobileHudLayoutManager>() == null)
                    warnings.Add("MobileHudLayoutManager is missing; rebuild the gameplay HUD.");
                if (Object.FindFirstObjectByType<AimSensitivityPanel>() == null)
                    warnings.Add("AimSensitivityPanel is missing; rebuild the gameplay HUD.");
                if (Object.FindFirstObjectByType<MobileFireButtonSettings>() == null)
                    warnings.Add("Tap/hold fire settings are missing; rebuild the gameplay HUD.");
                if (Object.FindFirstObjectByType<MobileVehicleInput>() == null)
                    warnings.Add("Vehicle enter/exit controls are missing; rebuild the gameplay HUD.");
                if (Object.FindFirstObjectByType<BattleRoyaleMinimap>() == null)
                    warnings.Add("Battle Royale minimap is missing; rebuild the gameplay HUD.");
            }

            string sceneName = SceneManager.GetActiveScene().name;
            string report = $"Scene: {sceneName}\nErrors: {errors.Count}\nWarnings: {warnings.Count}";
            foreach (string error in errors) Debug.LogError("[Aaravali Validator] " + error);
            foreach (string warning in warnings) Debug.LogWarning("[Aaravali Validator] " + warning);

            if (errors.Count == 0 && warnings.Count == 0)
                EditorUtility.DisplayDialog("Aaravali Validation", report + "\nSetup checks passed.", "OK");
            else
                EditorUtility.DisplayDialog("Aaravali Validation", report +
                    (errors.Count > 0 ? "\n\nERRORS:\n• " + string.Join("\n• ", errors) : string.Empty) +
                    (warnings.Count > 0 ? "\n\nWARNINGS:\n• " + string.Join("\n• ", warnings) : string.Empty),
                    "OK");
        }
    }
}
#endif
